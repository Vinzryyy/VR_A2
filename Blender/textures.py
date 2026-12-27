"""Tileable stone, relief, ceiling, gold, bone and wood textures, computed with numpy.

    <blender python> Blender/textures.py [name ...]

Each set is written as name_albedo.png, name_normal.png and name_mask.png (R metal, G occlusion, A smoothness).
"""
import os
import struct
import sys
import zlib

import numpy as np

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'Game', 'Assets', 'Pharaoh', 'Art', 'Textures')
N = 2048


def save(path, image):
    data = (np.clip(image, 0, 1) * 255 + .5).astype(np.uint8)
    h, w, c = data.shape
    raw = np.concatenate([np.zeros((h, 1), np.uint8), data.reshape(h, -1)], 1).tobytes()
    chunk = lambda t, d: struct.pack('>I', len(d)) + t + d + struct.pack('>I', zlib.crc32(t + d))
    with open(path, 'wb') as f:
        f.write(b'\x89PNG\r\n\x1a\n' + chunk(b'IHDR', struct.pack('>IIBBBBB', w, h, 8, {3: 2, 4: 6}[c], 0, 0, 0)) + chunk(b'IDAT', zlib.compress(raw, 4)) + chunk(b'IEND', b''))


def noise(seed, power=2.0, low=1, high=400, stretch=(1, 1)):
    """Seamless noise: random phases with a falling spectrum. Range is about -1..1."""
    rng = np.random.default_rng(seed)
    fy, fx = np.fft.fftfreq(N)[:, None] * N * stretch[1], np.fft.rfftfreq(N)[None] * N * stretch[0]
    f = np.hypot(fx, fy)
    amp = np.where((f >= low) & (f <= high), 1 / np.maximum(f, 1) ** (power / 2 + .5), 0)
    z = np.fft.irfft2(amp * np.exp(2j * np.pi * rng.random(f.shape)), s=(N, N))
    return (z / (z.std() * 2.2)).astype(np.float32)


def blur(a, r):
    fy, fx = np.fft.fftfreq(N)[:, None], np.fft.rfftfreq(N)[None]
    return np.fft.irfft2(np.fft.rfft2(a) * np.exp(-2 * (np.pi * r) ** 2 * (fx ** 2 + fy ** 2)), s=(N, N)).astype(np.float32)


def smooth(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def color(code):
    return np.array([int(code[i:i + 2], 16) / 255 for i in (1, 3, 5)], np.float32)


def mix(a, b, t):
    return a + (b - a) * t[..., None]


def write(name, albedo, height, smoothness, metal=0.0, depth=.02, size=4.0):
    """depth is the relief in metres for height 0..1, size the width of the tile in metres."""
    k = depth * N / size / 2
    dx = (np.roll(height, -1, 1) - np.roll(height, 1, 1)) * k
    dy = (np.roll(height, -1, 0) - np.roll(height, 1, 0)) * k
    n = np.stack([-dx, dy, np.ones_like(dx)], -1)  # image rows run down, so green is flipped
    n /= np.linalg.norm(n, axis=-1, keepdims=True)
    hollow = np.clip(blur(height, 14) - height, 0, 1) * 2.4 + np.clip(blur(height, 4) - height, 0, 1) * 1.6
    ao = 1 - np.clip(hollow, 0, .8)
    full = lambda v: np.broadcast_to(np.asarray(v, np.float32), (N, N))
    save(f'{OUT}/{name}_albedo.png', albedo * (.55 + .45 * ao[..., None]))
    save(f'{OUT}/{name}_normal.png', n * .5 + .5)
    save(f'{OUT}/{name}_mask.png', np.stack([full(metal), ao, full(0), full(smoothness)], -1))


V, U = np.meshgrid((np.arange(N) + .5) / N, (np.arange(N) + .5) / N, indexing='ij')
U, V = U.astype(np.float32), V.astype(np.float32)


def blocks(rows, counts, seed, joint=.006, wobble=.0025):
    """Courses of cut stone. Returns distance to the nearest joint (in tile units) and a random value per block."""
    rng = np.random.default_rng(seed)
    wu, wv = U + noise(seed + 1, 2.4, 2, 60) * wobble, V + noise(seed + 2, 2.4, 2, 60) * wobble
    row = np.floor(wv * rows).astype(int) % rows
    dist, value = np.ones((N, N), np.float32), np.zeros((N, N), np.float32)
    dv = np.minimum(wv * rows % 1, 1 - wv * rows % 1) / rows
    for r in range(rows):
        c = counts[r % len(counts)]
        cuts = (np.arange(c) + rng.uniform(-.16, .16, c)) / c + rng.random()
        here = row == r
        u = wu[here]
        rel = (u[:, None] - cuts[None]) % 1
        index = rel.argmin(1)
        left = rel.min(1)
        right = ((cuts[None] - u[:, None]) % 1).min(1)
        dist[here] = np.minimum(left, right)
        value[here] = rng.random(c)[index]
    return np.minimum(dist, dv) - joint, value


def cracks(seed, width=.02):
    a = np.abs(noise(seed, 2.6, 2, 160))
    return smooth(width, 0, a) * smooth(.15, .6, noise(seed + 9, 3, 1, 6))


def sandstone(value, seed, base='#b98d5c', light='#d9b483', dark='#7c5836'):
    tone = noise(seed, 2.2, 1, 40) * .5 + .5
    grain = noise(seed + 1, .9, 60, 900)
    bands = noise(seed + 2, 2.2, 2, 120, (.15, 1))
    c = mix(color(base), color(light), np.clip(tone * .6 + value * .45, 0, 1))
    c = mix(c, color(dark), np.clip(bands * .30 + (.5 - value) * .35, 0, .6))
    return c * (1 + grain[..., None] * .10)


def wall():
    d, value = blocks(5, (3, 2, 3, 2, 3), 11, .0025)
    face = smooth(0, .010, d + noise(20, 2, 8, 200) * .0022)
    pits = smooth(.55, 1.1, noise(21, 1.4, 20, 300))
    crack = cracks(22)
    h = face * (.62 + value * .22) + noise(23, 2.2, 3, 200) * .11 + noise(24, 1, 60, 700) * .03 - pits * .16 * face - crack * .30
    c = sandstone(value, 25)
    c = mix(c, color('#3a281a'), np.clip(1 - face + crack * .7, 0, 1) * .85)
    c = mix(c, color('#e2c08a'), smooth(.80, 1, V) * .0 + pits * .15)
    write('wall', c, h, .16 + value * .10, depth=.075)


def floor():
    d, value = blocks(3, (3, 2, 3), 31, .005)
    face = smooth(0, .009, d + noise(32, 2, 8, 200) * .002)
    wear, crack = noise(33, 2.4, 2, 60), cracks(34, .016)
    sand = smooth(-.10, .55, noise(35, 2.8, 1, 24) + (1 - face) * .55)
    h = face * (.6 + value * .14) + wear * .07 + noise(36, 1, 60, 700) * .025 - crack * .28
    h = h * (1 - sand * .75) + sand * (.52 + noise(37, 1.8, 10, 90, (.35, 1)) * .06)
    c = mix(sandstone(value, 38, '#a07a50', '#c39c6c', '#68482c'), color('#36261a'), np.clip(1 - face + crack * .7, 0, 1) * .8)
    c = mix(c, color('#cda671') * (1 + noise(39, .8, 100, 900)[..., None] * .10), sand * .85)
    polish = np.clip(.42 + wear * .16, .2, .6) * face * (1 - sand) + .06
    write('floor', c, h, polish, depth=.05)


# ------------------------------------------------------------------ hieroglyphs
def seg(x, y, ax, ay, bx, by, w):
    ex, ey = bx - ax, by - ay
    t = np.clip(((x - ax) * ex + (y - ay) * ey) / (ex * ex + ey * ey), 0, 1)
    return np.hypot(x - ax - t * ex, y - ay - t * ey) - w


def path(x, y, points, w):
    return np.minimum.reduce([seg(x, y, *a, *b, w) for a, b in zip(points[:-1], points[1:])])


def oval(x, y, cx, cy, rx, ry):
    return (np.hypot((x - cx) / rx, (y - cy) / ry) - 1) * min(rx, ry)


def arc(x, y, cx, cy, r, a, b, w):
    t = np.linspace(a, b, 14)
    return path(x, y, list(zip(cx + r * np.cos(t), cy + r * np.sin(t))), w)


def glyph(kind, x, y):
    """Signs drawn in a -1..1 cell, y up. Negative inside."""
    m = np.minimum
    if kind == 0:  # ankh
        return m(m(np.abs(oval(x, y, 0, .48, .27, .38)) - .07, seg(x, y, 0, .1, 0, -.85, .09)), seg(x, y, -.42, .04, .42, .04, .08))
    if kind == 1:  # eye
        lid = m(arc(x, y, 0, -.42, .85, .75, 2.4, .06), arc(x, y, 0, .62, .85, 3.95, 5.5, .05))
        return m(m(lid, oval(x, y, 0, .12, .2, .2)), m(arc(x, y, 0, -.22, .95, .85, 2.3, .055), m(seg(x, y, -.1, -.2, -.18, -.7, .05), path(x, y, [(.15, -.2), (.35, -.55), (.62, -.6), (.66, -.42)], .05))))
    if kind == 2:  # water
        z = [(-.85 + i * .17, .12 * (-1) ** i) for i in range(11)]
        return m(m(path(x, y - .4, z, .055), path(x, y, z, .055)), path(x, y + .4, z, .055))
    if kind == 3:  # reed
        return m(oval(x, y, .06, .3, .17, .58), seg(x, y, -.04, .6, -.04, -.85, .06))
    if kind == 4:  # sun over horizon
        return m(m(oval(x, y, 0, .28, .30, .30), path(x, y, [(-.85, -.2), (-.45, .15), (0, -.25), (.45, .15), (.85, -.2)], .07)), seg(x, y, -.85, -.55, .85, -.55, .07))
    if kind == 5:  # ibis
        body = m(oval(x + .1, y, 0, -.05, .48, .26), oval(x, y, .36, .55, .15, .13))
        return m(m(body, path(x, y, [(.25, .05), (.42, .3), (.34, .55)], .07)), m(path(x, y, [(.45, .55), (.72, .42), (.78, .18)], .045), m(path(x, y, [(-.1, -.25), (-.05, -.85), (.15, -.87)], .045), path(x, y, [(-.5, .0), (-.85, -.25)], .09))))
    if kind == 6:  # cobra
        return m(path(x, y, [(-.8, -.65), (-.3, -.75), (.25, -.6), (.3, -.2), (.05, .15), (.12, .5), (.45, .62)], .08), oval(x, y, .10, .28, .19, .32))
    if kind == 7:  # scarab
        b = m(m(oval(x, y, 0, -.18, .34, .45), oval(x, y, 0, .36, .26, .17)), oval(x, y, 0, .62, .15, .11))
        for s in (-1, 1):
            b = m(b, m(path(x * s, y, [(.25, .35), (.58, .52), (.55, .82)], .045), m(path(x * s, y, [(.3, .0), (.65, .05)], .045), path(x * s, y, [(.3, -.3), (.6, -.5), (.52, -.82)], .045))))
        return np.maximum(b, -seg(x, y, 0, .15, 0, -.6, .02))
    if kind == 8:  # feather
        return m(oval(x, y, .05, .2, .24, .66), path(x, y, [(0, -.9), (0, -.4), (.05, .4)], .05))
    if kind == 9:  # crook
        return m(path(x, y, [(-.1, -.88), (-.1, .45), (.05, .75), (.33, .7), (.38, .42)], .075), seg(x, y, -.45, -.88, -.45, -.1, .06))
    if kind == 10:  # mouth over loaf
        return m(oval(x, y, 0, .4, .72, .17), np.maximum(oval(x, y, 0, -.62, .42, .55), -.6 - y))
    # seated figure
    f = m(oval(x, y, .02, .62, .16, .18), path(x, y, [(0, .4), (-.05, -.1), (-.1, -.6)], .16))
    return m(m(f, path(x, y, [(-.1, -.6), (.42, -.18), (.45, -.8)], .10)), m(path(x, y, [(.0, .25), (.42, .12), (.6, .35)], .06), seg(x, y, -.35, -.84, .62, -.84, .07)))


PAINT = [color(c) for c in ('#1f6f8f', '#b5532c', '#d9a43a', '#2f7d62', '#7c2f26', '#e7d7b0')]


def relief():
    """Painted wall: columns of carved signs between borders."""
    rng = np.random.default_rng(5)
    _, value = blocks(4, (2,), 41)
    d, value = blocks(4, (2, 1), 41, .002, .001)
    joint = smooth(0, .003, d)
    height, paint = np.full((N, N), .7, np.float32), np.zeros((N, N, 3), np.float32)
    amount = np.zeros((N, N), np.float32)
    top, bottom, columns, rows = .10, .82, 10, 9
    cw, ch = 1 / columns, (bottom - top) / rows
    for c in range(columns):
        for r in range(rows):
            y0, y1, x0, x1 = (int(v * N) for v in (top + r * ch, top + (r + 1) * ch, c * cw, (c + 1) * cw))
            gx = (U[y0:y1, x0:x1] / cw - c - .5) * 2 / .80
            gy = -((V[y0:y1, x0:x1] - top) / ch - r - .5) * 2 / .84
            s = glyph(int(rng.integers(0, 12)), gx * (1 if rng.random() < .5 else -1), gy)
            inside = smooth(.035, -.035, s)
            height[y0:y1, x0:x1] -= inside * .34 * (1 - .45 * smooth(0, -.16, s))
            amount[y0:y1, x0:x1] = inside
            paint[y0:y1, x0:x1] = PAINT[int(rng.integers(0, 6))]
    lines = np.minimum(U * columns % 1, 1 - U * columns % 1) / columns
    column = smooth(.0035, .0018, lines) * (V > top) * (V < bottom)
    height -= column * .22
    amount, paint = np.maximum(amount, column), np.where(column[..., None] > .5, color('#7c2f26'), paint)
    # Borders: a painted chequer above, a papyrus dado below.
    for edge, tall in ((.045, .030), (.865, .028)):
        band = np.abs(V - edge) < tall
        tile = np.floor(U * 40).astype(int) % 4
        gap = np.minimum(U * 40 % 1, 1 - U * 40 % 1) < .06
        paint = np.where(band[..., None], np.array(PAINT)[np.array([0, 5, 1, 2])[tile]], paint)
        amount = np.where(band & ~gap, 1, amount)
        height -= (band & gap) * .15
    low = V > .905
    stem = np.abs((U * 24 % 1) - .5)
    paint = np.where(low[..., None], np.where((stem < .13)[..., None], PAINT[3], color('#c89a5e')), paint)
    amount = np.where(low, .85, amount)
    fade = smooth(-.35, .75, noise(42, 2, 2, 120) + .55) * smooth(1.2, .2, noise(43, 1.2, 20, 500))
    crack = cracks(44)
    h = height * joint + noise(45, 2, 4, 300) * .055 - crack * .3
    c = mix(sandstone(value * .3 + .5, 46, '#c69c67', '#e3c390', '#8d6842'), paint, 0 * U)
    c = c + (paint - c) * (amount * fade * .82)[..., None]
    c = mix(c, color('#36251a'), np.clip((1 - joint) * .7 + crack * .7, 0, 1))
    write('relief', c, h, .20, depth=.055)


def ceiling():
    """Night-blue ceiling with yellow five-pointed stars, as in royal tombs."""
    n = 12
    gx, gy = (U * n) % 1 - .5, (V * n + (np.floor(U * n) % 2) * .5) % 1 - .5
    a = (np.arctan2(gx, -gy) / (2 * np.pi / 5) + .5) % 1 - .5
    r = np.hypot(gx, gy)
    star = smooth(.02, -.01, r * np.cos(a * 2 * np.pi / 5) * .42 + r * np.abs(np.sin(a * 2 * np.pi / 5)) * 1.1 - .125)
    fade, crack = smooth(-.5, .6, noise(52, 2, 2, 200) + .35), cracks(53)
    c = mix(color('#1a3550'), color('#d8a63c'), star) * (1 + noise(51, 1, 20, 600)[..., None] * .13)
    c = mix(sandstone(U * 0 + .4, 54), c, fade * .9)
    c = mix(c, color('#241a12'), crack)
    write('ceiling', c, .6 + star * .12 - (1 - fade) * .12 + noise(55, 1.8, 5, 400) * .06 - crack * .3, .15, depth=.03)


def stone():
    v = noise(61, 2.4, 1, 30) * .5 + .5
    crack, pits = cracks(62, .012), smooth(.6, 1.2, noise(63, 1.2, 30, 400))
    c = mix(sandstone(v, 64, '#a98055', '#cda878', '#6d4c30'), color('#36251a'), np.clip(crack * .8 + pits * .5, 0, 1))
    write('stone', c, .6 + noise(65, 2, 3, 300) * .14 - crack * .35 - pits * .2 + noise(66, 1, 60, 800) * .03, .2 + v * .1, depth=.02, size=2)


def basalt():
    v = noise(71, 2.2, 1, 60) * .5 + .5
    fleck = smooth(.9, 1.5, noise(72, .4, 200, 900))
    c = mix(color('#38363f'), color('#5f5b66'), v)
    c = mix(c, color('#c79a4a'), fleck * .35)
    scratch = np.abs(noise(73, 1.2, 4, 500, (6, .2)))
    write('basalt', c, .6 + noise(74, 1.6, 6, 500) * .05, np.clip(.62 - scratch * .10 - v * .1, 0, 1), depth=.012, size=2)


def gold():
    v, dirt = noise(81, 2, 2, 200) * .5 + .5, smooth(.35, 1.1, noise(82, 1.8, 3, 300))
    scratch = smooth(.03, 0, np.abs(noise(83, 1.4, 3, 700, (5, .25)))) * .5
    c = mix(mix(color('#d79a2b'), color('#ffd676'), v), color('#4a2f14'), dirt * .75)
    hammer = noise(84, 1.6, 14, 60)
    write('gold', c, .6 + hammer * .10 - scratch * .06 + noise(85, 1, 60, 700) * .015, np.clip(.78 - dirt * .45 - scratch * .15, 0, 1), 1 - dirt * .6, depth=.012, size=1)


def bone():
    v, stain = noise(91, 2, 2, 100) * .5 + .5, smooth(.1, 1.0, noise(92, 2, 3, 200))
    c = mix(mix(color('#cdbb95'), color('#ece0c2'), v), color('#5c4023'), stain * .7)
    crack = cracks(93, .010)
    write('bone', mix(c, color('#2e2013'), crack), .6 + noise(94, 1.4, 10, 400) * .08 - crack * .3, .3 - stain * .12, depth=.006, size=1)


def wood():
    ring = noise(101, 2, 2, 300, (.05, 1.6))
    fine = noise(102, 1, 30, 900, (.04, 1))
    c = mix(color('#6e4627'), color('#b98553'), np.clip(ring * .5 + .5, 0, 1)) * (1 + fine[..., None] * .18)
    write('wood', c, .6 + ring * .12 + fine * .08, .25, depth=.012, size=1)


def cloth():
    weave = np.sin(U * np.pi * 2 * 160) * np.sin(V * np.pi * 2 * 160)
    dirt = smooth(-.1, .9, noise(111, 2, 2, 150))
    c = mix(color('#b9a27a'), color('#5a4128'), dirt * .7) * (1 + weave[..., None] * .10)
    write('cloth', c, .5 + weave * .2 + noise(112, 2, 4, 60) * .2, .08, depth=.006, size=1)


def signs():
    """White signs on black, four columns by three rows, in the order of the Sign enum."""
    sheet = np.zeros((768, 1024), np.float32)
    y, x = np.mgrid[0:256, 0:256]
    for i in range(12):
        s = glyph(i, (x - 127.5) / 112, (127.5 - y) / 112)
        sheet[i // 4 * 256:i // 4 * 256 + 256, i % 4 * 256:i % 4 * 256 + 256] = smooth(.015, -.015, s)
    save(f'{OUT}/signs.png', np.repeat(sheet[..., None], 3, -1))


def seal():
    """The picture on the round seal: a winged scarab lifts the sun over the river. It crosses all five cuts."""
    x, y = (U * 2 - 1) * 1.0, 1 - V * 2
    r, a = np.hypot(x, y), np.arctan2(x, y)
    height, paint, amount = np.full((N, N), .7, np.float32), np.zeros((N, N, 3), np.float32), np.zeros((N, N), np.float32)

    def draw(d, code, depth=.25):
        nonlocal height, paint, amount
        inside = smooth(.006, -.006, d)
        height = height - inside * depth * smooth(.0, -.03, d)
        paint = np.where(inside[..., None] > .5, color(code), paint)
        amount = np.maximum(amount * (1 - inside), inside)

    draw(r - .93, '#17405c', .05)
    for i in range(40):  # sun rays reach from the disc to the rim
        t = i * np.pi / 20
        if np.cos(t) > -.35:
            draw(seg(x, y, np.sin(t) * .33, .36 + np.cos(t) * .33, np.sin(t) * 1.3, .36 + np.cos(t) * 1.3, .008), '#d9a43a', .1)
    draw(r * 0 + np.maximum(y + .42, r - .93), '#1f6f8f', .1)
    for k in range(5):
        z = [(-1 + i * .1, -.50 - k * .095 + .030 * (-1) ** i) for i in range(21)]
        draw(np.maximum(path(x, y, z, .013), r - .92), '#e7d7b0', .1)
    for s in (-1, 1):
        for row, (tone, low) in enumerate((('#b5532c', .0), ('#d9a43a', .10), ('#2f7d62', .20))):
            for i in range(9):
                t = (i + .5) / 9
                ax, ay = .20 + t * .50, .10 + t * .20 - low * (.5 + t * .4)
                draw(seg(s * x, y, ax, ay, ax + .05 + t * .10, ay - .13 - t * .05, .024), tone, .15)
        draw(path(s * x, y, [(.16, .12), (.45, .27), (.80, .33)], .030), '#d9a43a', .15)
    draw(glyph(7, x / .30, (y - .02) / .36) * .30, '#143b34', .3)
    draw(np.hypot(x, y - .42) - .20, '#e9b53f', .3)
    draw(np.abs(np.hypot(x, y - .42) - .20) - .012, '#7c2f26', .1)
    draw(np.abs(r - .955) - .040, '#d9a43a', .2)
    draw(np.maximum(np.abs(r - .955) - .026, .10 - np.abs(((a / (np.pi / 30)) % 1) - .5) * 1.0 + 0 * r) * .5, '#7c2f26', .1)
    fade = smooth(-.5, .5, noise(122, 2, 2, 150) + .55)
    crack = cracks(123, .012)
    base = sandstone(U * 0 + .5, 124, '#c69c67', '#e3c390', '#8d6842')
    c = base + (paint - base) * (amount * (.45 + .5 * fade))[..., None]
    write('seal', mix(c, color('#2e2013'), crack * .8), height + noise(125, 2, 4, 300) * .03 - crack * .15, .30, depth=.03, size=2.8)


ALL = dict(signs=signs, seal=seal, wall=wall, floor=floor, relief=relief, ceiling=ceiling, stone=stone, basalt=basalt, gold=gold, bone=bone, wood=wood, cloth=cloth)
if __name__ == '__main__':
    os.makedirs(OUT, exist_ok=True)
    for name in sys.argv[1:] or ALL:
        ALL[name]()
        print(name, flush=True)
