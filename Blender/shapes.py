"""Bentuk dasar sebagai jarak ke permukaan (SDF). Negatif di dalam, positif di luar.

Semua koordinat memakai sumbu Unity: x kanan tokoh, y atas, z depan. Satuannya meter.
"""
import numpy as np


def v(*p):
    return np.array(p, dtype=np.float32)


def length(p):
    return np.sqrt((p * p).sum(-1))


def smoothstep(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def cone(p, a, b, ra, rb):
    """Batang membulat dengan dua jari-jari."""
    a, b = v(*a), v(*b)
    ab = b - a
    t = np.clip(((p - a) @ ab) / (ab @ ab), 0, 1)
    return length(p - a - t[..., None] * ab) - (ra + (rb - ra) * t)


def chain(p, points, radii, k=0.02):
    d = None
    for i in range(len(points) - 1):
        d = union(d, cone(p, points[i], points[i + 1], radii[i], radii[i + 1]), k)
    return d


def turn(rx=0.0, ry=0.0, rz=0.0):
    cx, sx, cy, sy, cz, sz = np.cos(rx), np.sin(rx), np.cos(ry), np.sin(ry), np.cos(rz), np.sin(rz)
    x = np.array([[1, 0, 0], [0, cx, -sx], [0, sx, cx]])
    y = np.array([[cy, 0, sy], [0, 1, 0], [-sy, 0, cy]])
    z = np.array([[cz, -sz, 0], [sz, cz, 0], [0, 0, 1]])
    return (x @ y @ z).astype(np.float32)


def ellipsoid(p, c, r, rot=None):
    q, r = p - v(*c), v(*r)
    if rot is not None:
        q = q @ rot
    k0, k1 = length(q / r), length(q / (r * r))
    return k0 * (k0 - 1) / np.maximum(k1, 1e-6)


def box(p, c, half, radius=0.01, rot=None):
    q = p - v(*c)
    if rot is not None:
        q = q @ rot
    q = np.abs(q) - (v(*half) - radius)
    return length(np.maximum(q, 0)) + np.minimum(q.max(-1), 0) - radius


def ring(p, c, radius, thick, flat=(1, 1), rot=None):
    q = p - v(*c)
    if rot is not None:
        q = q @ rot
    around = np.sqrt((q[..., 0] / flat[0]) ** 2 + (q[..., 2] / flat[1]) ** 2) - radius
    return np.sqrt(around ** 2 + q[..., 1] ** 2) - thick


def loft(p, table, sx=1.0, sz=1.0):
    """Badan dari irisan lonjong. Isi tabel: (tinggi, lebar, tebal, geser depan)."""
    t = np.array(table, dtype=np.float32)
    fine = np.linspace(t[0, 0], t[-1, 0], 160)
    kernel = np.hanning(25)
    kernel /= kernel.sum()
    soft = [np.convolve(np.pad(np.interp(fine, t[:, 0], t[:, i]), 12, mode='edge'), kernel, 'valid') for i in (1, 2, 3)]
    y = p[..., 1]
    rx, rz, cz = (np.interp(y, fine, s) for s in soft)
    rx, rz = rx * sx, rz * sz
    side = (np.sqrt((p[..., 0] / rx) ** 2 + ((p[..., 2] - cz) / rz) ** 2) - 1) * np.minimum(rx, rz)
    return np.maximum(side, np.maximum(t[0, 0] - y, y - t[-1, 0])).astype(np.float32)


def union(a, b, k=0.0):
    if a is None:
        return b
    if k <= 0:
        return np.minimum(a, b)
    h = np.maximum(k - np.abs(a - b), 0) / k
    return np.minimum(a, b) - h * h * k * 0.25


def cut(a, b, k=0.0):
    """Membuang b dari a."""
    return -union(-a, b, k)


def both(a, b):
    return np.maximum(a, b)


def polyline(x, y, points, width):
    """Jarak ke pita dua dimensi, dipakai untuk kerah, tali, dan strip."""
    best = None
    for (ax, ay), (bx, by) in zip(points[:-1], points[1:]):
        ex, ey = bx - ax, by - ay
        t = np.clip(((x - ax) * ex + (y - ay) * ey) / (ex * ex + ey * ey), 0, 1)
        d = np.hypot(x - ax - t * ex, y - ay - t * ey)
        best = d if best is None else np.minimum(best, d)
    return best - width


def layer(base, thickness, region, depth=0.016):
    """Lapisan pakaian: mengikuti permukaan base, hanya di dalam region."""
    return both(both(base - thickness, region), -(base + depth))
