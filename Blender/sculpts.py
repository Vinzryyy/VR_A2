"""Shapes for the tomb as signed distance fields. Axes follow Unity: x right, y up, z forward, in metres."""
from collections import namedtuple

import numpy as np

from shapes import *

Piece = namedtuple('Piece', 'material field low high triangles voxel', defaults=(.012,))
PI = np.pi


def rod(p, a, b, r):
    """Cylinder with flat ends."""
    a, b = v(*a), v(*b)
    axis = b - a
    size = float(np.sqrt(axis @ axis))
    axis = axis / size
    q = p - a
    along = q @ axis
    round_ = length(q - along[..., None] * axis) - r
    return np.maximum(round_, np.maximum(-along, along - size))


def turned(p, table, c=(0, 0), k=1.0):
    return loft(p - v(c[0], 0, c[1]), [(y, r, r, 0) for y, r in table], k, k)


def mirror(p, f):
    q = p.copy()
    q[..., 0] = np.abs(q[..., 0])
    return f(q)


def groove(d, wave, depth):
    return d + np.clip(wave, 0, 1) * depth


# ------------------------------------------------------------------ Anubis, three metres with its plinth
def anubis(p):
    y = p[..., 1]
    plinth = box(p, (0, .16, .12), (.52, .16, .78), .02)
    back = box(p, (0, 1.20, -.27), (.20, 1.06, .09), .015)
    leg_r = union(cone(p, (.13, 1.28, 0), (.14, .84, .10), .135, .095), cone(p, (.14, .84, .10), (.14, .42, .12), .10, .062), .05)
    leg_r = union(leg_r, ellipsoid(p, (.14, .66, .07), (.088, .16, .095)), .05)
    leg_r = union(leg_r, cone(p, (.14, .385, .10), (.145, .36, .36), .070, .048), .05)
    leg_l = union(cone(p, (-.13, 1.28, .02), (-.14, .86, .30), .135, .095), cone(p, (-.14, .86, .30), (-.14, .42, .40), .10, .062), .05)
    leg_l = union(leg_l, ellipsoid(p, (-.14, .67, .31), (.088, .16, .095)), .05)
    leg_l = union(leg_l, cone(p, (-.14, .385, .38), (-.145, .36, .64), .070, .048), .05)
    d = union(leg_r, leg_l, .02)
    torso = loft(p, [(1.18, .21, .15, .02), (1.34, .20, .145, .0), (1.52, .175, .125, .0), (1.72, .225, .155, .0), (1.92, .29, .165, -.005), (2.04, .27, .14, -.01), (2.12, .14, .11, -.01), (2.18, .09, .09, -.01)])
    for s in (-1, 1):
        torso = union(torso, ellipsoid(p, (s * .12, 1.90, .11), (.13, .09, .06)), .05)
        torso = union(torso, ellipsoid(p, (s * .32, 2.00, -.01), (.115, .12, .115)), .06)
        torso = union(torso, cone(p, (s * .345, 1.98, -.01), (s * .37, 1.58, -.02), .085, .068), .04)
        torso = union(torso, cone(p, (s * .37, 1.58, -.02), (s * .365, 1.22, .04), .072, .046), .04)
        torso = union(torso, box(p, (s * .365, 1.13, .05), (.040, .075, .060), .03), .03)
    torso = cut(torso, cone(p, (0, 1.42, .15), (0, 1.86, .185), .012, .014), .04)
    d = union(d, torso, .04)
    pleat = .010 * np.cos(np.arctan2(p[..., 0], p[..., 2] - .1) * 44)
    kilt = loft(p, [(.92, .285, .30, .15), (1.12, .255, .225, .07), (1.32, .215, .165, .01), (1.40, .20, .15, 0)]) - pleat * smoothstep(1.38, 1.2, y)
    d = union(d, kilt, .008)
    d = union(d, box(p, (0, 1.13, .325), (.075, .20, .025), .012, turn(-.18)), .006)
    belt = both(torso - .030, np.abs(y - 1.375) - .036)
    d = union(d, belt, .004)
    collar_zone = np.hypot(p[..., 0], (y - 2.16) * 1.05)
    rings = .5 + .5 * np.cos(collar_zone * 2 * PI / .042)
    d = union(d, both(both(torso - .020 - rings * .007, collar_zone - .275), 1.80 - y), .003)
    # Jackal head with a striped headcloth.
    head = ellipsoid(p, (0, 2.42, .03), (.125, .125, .155))
    head = union(head, cone(p, (0, 2.39, .12), (0, 2.335, .40), .085, .040), .06)
    head = union(head, cone(p, (0, 2.355, .14), (0, 2.305, .34), .060, .028), .03)
    head = cut(head, box(p, (0, 2.318, .32), (.08, .0035, .12), .002, turn(.17)), .010)
    head = union(head, ellipsoid(p, (0, 2.352, .428), (.026, .020, .018)), .012)
    for s in (-1, 1):
        ear = ellipsoid(p, (s * .085, 2.66, -.02), (.050, .185, .040), turn(-.05, 0, s * -.10))
        ear = cut(ear, ellipsoid(p, (s * .090, 2.66, .022), (.028, .140, .026), turn(-.05, 0, s * -.10)), .012)
        head = union(head, ear, .035)
        head = cut(head, ellipsoid(p, (s * .098, 2.435, .125), (.018, .015, .040), turn(0, s * -.35, 0)), .008)
        head = union(head, cone(p, (s * .080, 2.455, .160), (s * .118, 2.462, .06), .008, .009), .008)
    stripe = .0065 * np.cos(y * 2 * PI / .040)
    cloth = loft(p, [(2.02, .19, .115, -.03), (2.16, .185, .14, -.04), (2.34, .165, .15, -.055), (2.50, .135, .13, -.045), (2.57, .07, .07, -.03)]) - stripe
    cloth = cut(cloth, ellipsoid(p, (0, 2.38, .16), (.112, .17, .13)), .02)
    for s in (-1, 1):
        lappet = box(p, (s * .115, 2.08, .105), (.050, .20, .030), .018, turn(-.10, 0, s * -.05)) - stripe * .7
        cloth = union(cloth, lappet, .02)
    return union(union(union(d, union(head, cloth, .012), .01), back, .02), plinth, .015)


def ankh(p, c, s=1.0):
    q = (p - v(*c)) / s
    loop = np.abs(np.hypot(q[..., 0] / .75, q[..., 1] - .085) - .052) * .8 - .013
    d = union(loop, union(box(q, (0, -.06, 0), (.013, .10, .012), .004), box(q, (0, .020, 0), (.068, .013, .012), .004), .006), .006)
    return np.maximum(d, np.abs(q[..., 2]) - .013) * s


# ------------------------------------------------------------------ the five treasures
def osiris(p):
    """Gold figure of a wrapped king with crook, flail and tall crown."""
    y = p[..., 1]
    d = loft(p, [(.03, .060, .075, .02), (.07, .058, .060, .005), (.20, .064, .055, 0), (.32, .078, .060, 0), (.40, .070, .054, 0), (.50, .098, .064, 0), (.555, .092, .055, 0), (.585, .040, .036, 0), (.62, .032, .032, 0)])
    d = groove(d, .5 + .5 * np.cos((y + np.abs(p[..., 0]) * .5) * 2 * PI / .030) * (y < .36), .0022)
    for s in (-1, 1):
        d = union(d, chain(p, [(s * .098, .535, 0), (s * .100, .435, .030), (s * -.018, .470, .078)], [.024, .021, .017], .02), .014)
        d = union(d, chain(p, [(s * -.018, .470, .082), (s * -.075, .560, .072)], [.0065, .0065]), .003)
    d = union(d, chain(p, [(.072, .560, .072), (.088, .590, .070), (.074, .606, .068), (.060, .592, .068)], [.0065] * 4), .003)
    for i in (-1, 0, 1):
        d = union(d, cone(p, (-.075, .560, .072), (-.100 + i * .012, .500, .082 + i * .004), .0045, .0055), .002)
    head = ellipsoid(p, (0, .655, .006), (.043, .052, .047))
    head = union(head, cone(p, (0, .655, .050), (0, .645, .054), .005, .008), .008)
    head = union(head, cone(p, (0, .605, .038), (0, .555, .050), .010, .013), .006)
    for s in (-1, 1):
        head = cut(head, ellipsoid(p, (s * .018, .664, .048), (.010, .0045, .010)), .003)
        plume = ellipsoid(p, (s * .062, .775, .0), (.020, .080, .009), turn(0, 0, s * -.16))
        head = union(head, groove(plume, .5 + .5 * np.cos((y - np.abs(p[..., 0]) * 1.5) * 2 * PI / .012), .0015), .006)
    crown = loft(p, [(.675, .046, .049, 0), (.72, .046, .046, -.004), (.79, .036, .036, -.008), (.845, .018, .018, -.010), (.875, .020, .020, -.010), (.892, .008, .008, -.010)])
    d = union(d, union(head, crown, .004), .012)
    return union(union(d, box(p, (0, .019, .015), (.095, .019, .115), .006), .006), ankh(p, (0, .28, .062), .55), .003)


def vase(p):
    q = turned(p, [(.0, .070), (.015, .075), (.035, .050), (.06, .060), (.16, .125), (.25, .140), (.33, .110), (.40, .058), (.46, .050), (.495, .072), (.51, .080)])
    y, a = p[..., 1], np.arctan2(p[..., 0], p[..., 2])
    q = groove(q, (.5 + .5 * np.cos(a * 18)) * smoothstep(.06, .10, y) * smoothstep(.22, .18, y), .006)
    for h in (.235, .262, .350):
        q = union(q, both(q - .005, np.abs(y - h) - .006), .002)
    for s in (-1, 1):
        q = union(q, chain(p, [(s * .055, .435, 0), (s * .115, .455, 0), (s * .150, .395, 0), (s * .125, .310, 0)], [.010, .011, .011, .009], .02), .012)
    return cut(q, turned(p, [(.28, .05), (.42, .042), (.52, .066), (.54, .07)]), .006)


def rose_head(p):
    c = v(.006, .735, .01)
    q = p - c
    d = ellipsoid(q, (0, 0, 0), (.022, .030, .022))
    for ring_, (count, r, tall, lean) in enumerate(((3, .020, .032, .12), (5, .034, .034, .35), (6, .050, .032, .70), (7, .064, .026, 1.05))):
        for i in range(count):
            a = 2 * PI * i / count + ring_ * .7
            t = turn(0, a, 0) @ turn(lean, 0, 0)
            petal = ellipsoid(q, (np.sin(a) * r * .62, -.006 - ring_ * .005, np.cos(a) * r * .62), (.020 + ring_ * .006, tall, .0052), t)
            d = np.minimum(d, petal)
    return d


def rose_stem(p):
    d = chain(p, [(0, .30, 0), (-.008, .50, .004), (.006, .715, .01)], [.0055, .005, .006], .01)
    d = union(d, ellipsoid(p, (.006, .708, .01), (.016, .013, .016)), .006)
    for s, y, a in ((1, .60, .7), (-1, .55, 2.6), (1, .645, 4.2)):
        t = turn(0, a, 0) @ turn(.9, 0, 0)
        d = union(d, ellipsoid(p, (np.sin(a) * .038, y + .012, np.cos(a) * .038), (.018, .040, .0035), t), .004)
    return d


def hand_mirror_gold(p):
    q = p - v(0, .52, 0)
    disc = np.hypot(q[..., 0] / 1.06, q[..., 1])
    rim = np.sqrt((disc - .158) ** 2 + q[..., 2] ** 2) - .015
    back = np.maximum(disc - .158, np.abs(q[..., 2] + .008) - .006)
    d = union(rim, back, .005)
    y = p[..., 1]
    handle = loft(p, [(.045, .020, .020, 0), (.16, .015, .015, 0), (.28, .020, .020, 0), (.315, .046, .022, 0), (.35, .078, .020, 0), (.375, .050, .016, 0)])
    handle = groove(handle, .5 + .5 * np.cos(np.arctan2(p[..., 0], p[..., 2]) * 8), .0028)
    d = union(d, handle, .010)
    for h in (.08, .285):
        d = union(d, turned(p, [(h - .010, .026), (h + .010, .026)]), .004)
    for s in (-1, 1):
        d = union(d, chain(p, [(s * .07, .345, 0), (s * .115, .345, .004), (s * .125, .385, .012), (s * .105, .400, .020)], [.012, .010, .009, .010], .01), .008)
    return union(d, turned(p, [(0, .075), (.018, .078), (.032, .060), (.050, .026)]), .008)


def hand_mirror_glass(p):
    q = p - v(0, .52, .004)
    return np.maximum(np.hypot(q[..., 0] / 1.06, q[..., 1]) - .150, np.abs(q[..., 2]) - .005)


def web(p):
    """Spun-gold web in an ebony frame."""
    q = p - v(0, .42, 0)
    x, y = q[..., 0], q[..., 1]
    r, a = np.hypot(x, y), np.arctan2(y, x)
    spokes, d = 12, None
    seg_ = 2 * PI / spokes
    k = np.round(a / seg_) * seg_
    spoke = np.hypot(np.where(np.cos(a - k) > 0, r * np.sin(a - k), r), q[..., 2]) - .0032
    d = np.maximum(spoke, r - .262)
    for i in range(7):
        base = .045 + i * .034
        sag = base * (1 - .10 * (1 - (np.abs(((a / seg_) % 1) - .5) * 2) ** 2))
        d = np.minimum(d, np.hypot(r - sag, q[..., 2]) - .0028)
    return union(d, ellipsoid(q, (0, 0, .004), (.017, .022, .010)), .006)


def web_frame(p):
    q = p - v(0, .42, 0)
    r = np.hypot(q[..., 0], q[..., 1])
    d = np.maximum(np.abs(r - .272) - .017, np.abs(q[..., 2]) - .020) - .003
    d = union(d, box(p, (0, .100, 0), (.022, .055, .018), .006), .015)
    return union(d, box(p, (0, .022, 0), (.13, .022, .075), .008), .012)


def spider(p):
    """Gold spider sitting on the web."""
    q = p - v(.055, .47, .018)
    d = union(ellipsoid(q, (0, .020, .006), (.021, .027, .016)), ellipsoid(q, (0, -.016, .004), (.013, .014, .011)), .008)
    for s in (-1, 1):
        for i, lift in enumerate((.050, .020, -.022, -.050)):
            d = union(d, chain(q, [(s * .008, -.012 + i * -.002, .004), (s * .036, lift * .75, .022), (s * .058, lift * 1.35, -.012)], [.0032, .0028, .0018]), .003)
    return d


def brazier(p):
    d = turned(p, [(0, .13), (.02, .135), (.045, .070), (.09, .035), (.17, .032), (.22, .060), (.27, .135), (.32, .165), (.345, .172)])
    d = cut(d, turned(p, [(.265, .09), (.31, .145), (.36, .158)]), .006)
    a = np.arctan2(p[..., 0], p[..., 2])
    d = groove(d, (.5 + .5 * np.cos(a * 16)) * smoothstep(.21, .25, p[..., 1]) * smoothstep(.325, .31, p[..., 1]), .005)
    return union(d, both(d - .006, np.abs(p[..., 1] - .335) - .008), .002)


# ------------------------------------------------------------------ furniture of the tomb
def pillar(p):
    """Bundled papyrus column, five metres."""
    y, a = p[..., 1], np.arctan2(p[..., 0], p[..., 2])
    shaft = loft(p, [(.25, .36, .36, 0), (.55, .44, .44, 0), (1.2, .45, .45, 0), (3.4, .37, .37, 0), (3.75, .35, .35, 0), (4.05, .47, .47, 0), (4.45, .60, .60, 0), (4.62, .56, .56, 0)])
    lobes = np.abs(np.cos(a * 4)) ** .5
    shaft = shaft + (1 - lobes) * .075 * smoothstep(.3, .6, y) * smoothstep(4.6, 4.3, y)
    for h in (3.50, 3.60, 3.70):
        shaft = union(shaft, loft(p, [(h - .035, .39, .39, 0), (h + .035, .39, .39, 0)]), .012)
    d = union(shaft, loft(p, [(0, .66, .66, 0), (.20, .66, .66, 0), (.28, .60, .60, 0)]), .02)
    d = union(d, box(p, (0, 4.81, 0), (.52, .19, .52), .02), .02)
    return d


def pedestal(p):
    y = p[..., 1]
    d = box(p, (0, .06, 0), (.34, .06, .34), .012)
    w = np.interp(y, [.12, .90], [.255, .215])
    body = np.maximum(np.maximum(np.abs(p[..., 0]), np.abs(p[..., 2])) - w, np.maximum(.1 - y, y - .90)) - .008
    panel = np.maximum(np.maximum(np.abs(p[..., 0]) - .15, np.abs(y - .49) - .27), .20 - p[..., 2])
    body = cut(body, both(panel, p[..., 2] - 1 + 0 * y) if False else np.maximum(panel, (w - .022) - p[..., 2]), .006)
    d = union(d, body, .010)
    flare = np.interp(y, [.88, .93, .99, 1.0], [.215, .235, .31, .31])
    d = union(d, np.maximum(np.maximum(np.abs(p[..., 0]), np.abs(p[..., 2])) - flare, np.maximum(.88 - y, y - 1.03)) - .006, .008)
    return cut(d, rod(p, (0, 1.012, 0), (0, 1.2, 0), .19), .006)


def torch(p):
    """Wall torch. The wall is at z = 0, the fire at (0, .42, .30)."""
    d = box(p, (0, 0, .015), (.065, .16, .018), .008)
    d = union(d, chain(p, [(0, -.06, .02), (0, -.09, .16), (0, .02, .27)], [.020, .019, .021], .02), .012)
    d = union(d, cone(p, (0, -.10, .262), (0, .22, .30), .020, .030), .008)
    cup = turned(p, [(.17, .032), (.21, .060), (.28, .085), (.33, .090)], (0, .30))
    cup = cut(cup, turned(p, [(.24, .05), (.31, .076), (.35, .080)], (0, .30)), .005)
    for i in range(6):
        a = i * PI / 3
        cup = union(cup, cone(p, (np.sin(a) * .082, .30, .30 + np.cos(a) * .082), (np.sin(a) * .100, .385, .30 + np.cos(a) * .100), .010, .006), .006)
    return union(d, cup, .010)


def coffin(p, lid):
    """Sarcophagus lying along z, head at -z."""
    x, y, z = p[..., 0], p[..., 1], p[..., 2]
    w = np.interp(z, [-1.12, -.95, -.72, -.45, .55, .85, 1.12], [.20, .30, .30, .46, .33, .30, .33])
    outline = np.maximum(np.abs(x) - w, np.abs(z) - 1.12) * .92
    if not lid:
        d = np.maximum(outline, np.maximum(-y, y - .52)) - .015
        d = groove(d, .5 + .5 * np.cos(z * 2 * PI / .16) * (np.abs(y - .28) < .13), .008)
        return cut(d, np.maximum(outline + .09, .14 - y), .02)
    dome = .56 + .16 * np.sqrt(np.clip(1 - (x / (w + .05)) ** 2, 0, 1)) * np.interp(z, [-1.12, -.8, 0, .9, 1.12], [.8, 1, .95, .7, 1.1])
    d = np.maximum(outline, np.maximum(.535 - y, (y - dome) * .8)) - .015
    bands = np.where(z > -.12, .5 + .5 * np.cos(z * 2 * PI / .19), 0)
    d = groove(d, bands, .010)
    face = ellipsoid(p, (0, .74, -.80), (.115, .085, .150))
    face = union(face, cone(p, (0, .80, -.83), (0, .825, -.775), .012, .020), .02)
    for s in (-1, 1):
        face = cut(face, ellipsoid(p, (s * .048, .815, -.835), (.026, .016, .011)), .008)
        face = union(face, ellipsoid(p, (s * .125, .725, -.80), (.018, .030, .038)), .01)
        d = union(d, chain(p, [(s * .36, .66, -.42), (s * .24, .73, -.12), (s * -.08, .765, -.26)], [.052, .045, .040], .03), .025)
        d = union(d, cone(p, (s * -.08, .80, -.30), (s * -.17, .775, -.52), .016, .016), .006)
    face = union(face, cone(p, (0, .755, -.64), (0, .765, -.46), .022, .028), .012)
    hood = np.maximum(ellipsoid(p, (0, .60, -.80), (.235, .165, .285)), .56 - y)
    hood = groove(hood, .5 + .5 * np.cos(z * 2 * PI / .045), .008)
    hood = cut(hood, ellipsoid(p, (0, .80, -.79), (.120, .12, .160)), .015)
    return union(union(d, hood, .02), face, .008)


def jar(p):
    d = turned(p, [(0, .15), (.03, .17), (.25, .25), (.50, .265), (.66, .20), (.73, .13), (.80, .125), (.84, .155), (.86, .16)])
    d = groove(d, .5 + .5 * np.cos(p[..., 1] * 2 * PI / .03), .0025)
    for h in (.30, .54):
        d = union(d, both(d - .012, np.abs(p[..., 1] - h) - .012), .004)
    return cut(d, turned(p, [(.60, .12), (.75, .10), (.88, .135)]), .01)


def barrel(p):
    d = turned(p, [(0, .27), (.10, .30), (.45, .345), (.80, .30), (.90, .27)])
    a = np.arctan2(p[..., 0], p[..., 2])
    d = groove(d, smoothstep(.93, 1.0, np.cos(a * 16)), .012)
    return cut(d, rod(p, (0, .86, 0), (0, 1, 0), .235), .006)


def hoops(p):
    d = None
    for h in (.10, .30, .60, .80):
        r = np.interp(h, [0, .10, .45, .80, .90], [.27, .30, .345, .30, .27])
        q = np.hypot(p[..., 0], p[..., 2]) - r
        d = union(d, np.maximum(np.abs(q) - .012, np.abs(p[..., 1] - h) - .024) - .002)
    return d


def crate(p):
    d = box(p, (0, .38, 0), (.36, .36, .36), .01)
    d = groove(d, smoothstep(.94, 1, np.cos((p[..., 1] - .02) * 2 * PI / .18)), .012)
    for sx in (-1, 1):
        for sz in (-1, 1):
            d = union(d, box(p, (sx * .35, .38, sz * .35), (.045, .38, .045), .008))
    for y in (.045, .715):
        for s in (-1, 1):
            d = union(d, box(p, (0, y, s * .365), (.39, .045, .022), .006))
            d = union(d, box(p, (s * .365, y, 0), (.022, .045, .39), .006))
    return d


def mug(p):
    d = turned(p, [(0, .040), (.01, .044), (.05, .046), (.10, .050), (.115, .052)])
    d = cut(d, turned(p, [(.018, .034), (.06, .038), (.125, .046)]), .003)
    return union(d, chain(p, [(.044, .090, 0), (.078, .085, 0), (.078, .045, 0), (.044, .032, 0)], [.007] * 4, .01), .004)


def door(p):
    """Main door slab, 3.6 x 4.4 m, with a winged sun and the five signs it waits for."""
    x, y, z = p[..., 0], p[..., 1], p[..., 2]
    slab = box(p, (0, 2.2, 0), (1.8, 2.2, .20), .02)
    frame = np.maximum(np.abs(x) - 1.62, np.abs(y - 2.2) - 2.02)
    slab = cut(slab, np.maximum(frame, .165 - z), .02)
    d = slab
    sun = rod(p, (0, 3.35, .1), (0, 3.35, .245), .24)
    d = union(d, sun, .01)
    for s in (-1, 1):
        for row, (inner, outer, drop) in enumerate(((.24, .72, .10), (.30, 1.10, .20), (.36, 1.45, .30))):
            q = np.abs(x) if True else x
            t = (s * x - inner) / (outer - inner)
            top = 3.52 - .10 * t ** 2 - row * .085
            feather = np.maximum(np.maximum(inner - s * x, s * x - outer), np.maximum(y - top, top - .20 - drop * .2 * (1 - t) - y))
            comb = .5 + .5 * np.cos(s * x * 2 * PI / .085)
            d = union(d, np.maximum(feather, z - .200 - (2 - row) * .012 - comb * .010) * .8, .004)
        d = union(d, chain(p, [(s * .16, 3.18, .20), (s * .30, 3.05, .21), (s * .22, 2.93, .215), (s * .30, 2.86, .22)], [.035, .035, .030, .034], .02), .01)
    for i in range(5):
        a = (i - 2) * .60
        c = (a, 1.95 - abs(i - 2) * -.0, .20)
        q = np.hypot(x - c[0], y - c[1])
        d = union(d, np.maximum(np.abs(q - .235) - .020, np.abs(z - .19) - .025), .006)
        d = cut(d, np.maximum(q - .20, .135 - z), .01)
    return cut(d, np.maximum(np.maximum(np.abs(np.abs(x) - .0) - .004, y - 2.9), .1 - z), .004)


def scarab(p):
    d = union(ellipsoid(p, (0, .045, -.03), (.085, .055, .115)), ellipsoid(p, (0, .038, .085), (.066, .038, .040)), .012)
    d = union(d, ellipsoid(p, (0, .032, .130), (.040, .026, .026)), .010)
    d = cut(d, cone(p, (0, .105, .04), (0, .085, -.15), .004, .004), .006)
    d = cut(d, ring(p, (0, .06, .052), .075, .003, (1, .3)), .005)
    for s in (-1, 1):
        for a, b, c in (((.05, .03, .09), (.115, .035, .125), (.105, .01, .185)), ((.07, .025, .0), (.14, .035, .005), (.165, .005, -.03)), ((.06, .025, -.08), (.13, .035, -.12), (.125, .005, -.19))):
            d = union(d, chain(p, [(s * a[0], *a[1:]), (s * b[0], *b[1:]), (s * c[0], *c[1:])], [.012, .010, .006]), .006)
    return both(d, -p[..., 1])


# ------------------------------------------------------------------ skeleton guards, one piece per joint
def skull(p):
    """Origin at the top of the neck."""
    d = ellipsoid(p, (0, .125, -.012), (.077, .083, .096))
    d = union(d, ellipsoid(p, (0, .072, .045), (.054, .058, .045)), .03)
    d = union(d, box(p, (0, .030, .066), (.031, .022, .024), .014), .018)
    for s in (-1, 1):
        d = union(d, chain(p, [(s * .035, .062, .078), (s * .064, .066, .048), (s * .072, .072, .0)], [.0105, .010, .008], .01), .010)
        d = union(d, cone(p, (s * .012, .112, .084), (s * .056, .108, .062), .009, .010), .010)
        d = cut(d, ellipsoid(p, (s * .032, .086, .088), (.0205, .0195, .036), turn(0, s * .12, s * -.12)), .006)
        d = cut(d, ellipsoid(p, (s * .080, .085, .030), (.016, .034, .030)), .014)
    d = cut(d, union(ellipsoid(p, (-.0065, .050, .096), (.0068, .014, .022), turn(0, 0, -.25)), ellipsoid(p, (.0065, .050, .096), (.0068, .014, .022), turn(0, 0, .25)), .003), .003)
    arch = np.hypot(p[..., 0] / .030, (p[..., 2] - .052) / .036)
    teeth = np.maximum(np.abs(arch - 1) * .032 - .0055, np.abs(p[..., 1] - .008) - .010)
    gaps = .5 + .5 * np.cos(np.arctan2(p[..., 0], p[..., 2] - .045) * 13)
    d = union(d, groove(teeth, smoothstep(.75, 1, gaps), .004), .004)
    return cut(d, ellipsoid(p, (0, .0, -.0), (.040, .035, .055)), .01)


def jaw(p):
    """Origin at the jaw hinge."""
    d = None
    for s in (-1, 1):
        d = union(d, chain(p, [(s * .058, 0, 0), (s * .052, -.050, .012), (s * .030, -.076, .072), (0, -.080, .090)], [.009, .010, .010, .011], .01), .008)
    d = union(d, ellipsoid(p, (0, -.080, .086), (.024, .014, .013)), .010)
    arch = np.hypot(p[..., 0] / .029, (p[..., 2] - .050) / .035)
    teeth = np.maximum(np.maximum(np.abs(arch - 1) * .031 - .005, np.abs(p[..., 1] + .058) - .011), .045 - p[..., 2])
    gaps = .5 + .5 * np.cos(np.arctan2(p[..., 0], p[..., 2] - .043) * 13)
    return union(d, groove(teeth, smoothstep(.75, 1, gaps), .004), .004)


def ribs(p):
    """Spine, ribs, breastbone, collar bones and shoulder blades. Origin at the waist, neck at .50."""
    y = p[..., 1]
    curve = -.055 - .020 * np.sin((y - .05) * 6)
    spine = np.maximum(np.hypot(p[..., 0], p[..., 2] - curve) - .017 - .008 * np.cos(y * 2 * PI / .034), np.maximum(-.02 - y, y - .52))
    d = spine
    for i in range(9):
        t = i / 8
        h, w, z = .455 - i * .036, np.interp(t, [0, .3, .7, 1], [.075, .128, .138, .122]), np.interp(t, [0, .3, .7, 1], [.055, .088, .095, .085])
        a = np.arctan2(np.abs(p[..., 0]) / w, (p[..., 2] + .005) / z)
        drop = h - .060 * np.cos(a) * (1 - .15 * t) - .012
        r = np.hypot(p[..., 0] / w, (p[..., 2] + .005) / z)
        rib = np.hypot((r - 1) * min(w, z) * .95, y - drop) - .0078
        if i > 6:
            rib = np.maximum(rib, (p[..., 2] - (.05 - (i - 6) * .04)))
        d = union(d, rib, .006)
    d = union(d, chain(p, [(0, .405, .056), (0, .32, .088), (0, .225, .096)], [.014, .013, .010], .01), .010)
    for s in (-1, 1):
        d = union(d, chain(p, [(s * .012, .425, .058), (s * .085, .455, .050), (s * .170, .450, -.010)], [.010, .009, .011], .01), .008)
        d = union(d, ellipsoid(p, (s * .100, .375, -.098), (.045, .070, .0065), turn(.12, s * -.35, s * .15)), .008)
        d = union(d, cone(p, (s * .060, .425, -.105), (s * .168, .445, -.030), .008, .012), .010)
    return d


def pelvis(p):
    d = union(cone(p, (0, .06, -.055), (0, -.045, -.070), .030, .014), cone(p, (0, .10, -.05), (0, .06, -.055), .022, .028), .02)
    for s in (-1, 1):
        wing = cut(ellipsoid(p, (s * .075, .045, -.010), (.060, .070, .062), turn(0, s * .4, s * -.35)), ellipsoid(p, (s * .058, .075, .030), (.058, .072, .062)), .010)
        d = union(d, wing, .015)
        d = union(d, ellipsoid(p, (s * .092, -.015, 0), (.028, .028, .028)), .015)
        d = union(d, chain(p, [(s * .085, -.03, .015), (s * .030, -.060, .040), (0, -.055, .046)], [.013, .010, .011], .01), .010)
        d = union(d, chain(p, [(s * .085, -.03, -.01), (s * .058, -.100, -.010), (s * .030, -.065, .035)], [.013, .013, .010], .01), .010)
    return d


def long_bone(p, size, top=.022, mid=.0125, end=.024):
    d = chain(p, [(0, 0, 0), (0, -size * .5, .004), (0, -size, 0)], [mid * 1.1, mid, mid * 1.1])
    d = union(d, ellipsoid(p, (0, -.004, 0), (top, top * .95, top)), .020)
    for s in (-1, 1):
        d = union(d, ellipsoid(p, (s * end * .55, -size, 0), (end * .62, end * .72, end * .80)), .016)
    return d


def two_bones(p, size, r, spread):
    d = None
    for s, k in ((1, 1.0), (-1, .8)):
        d = union(d, chain(p, [(s * spread, -.01, 0), (s * spread * 1.25, -size * .5, .003), (s * spread * .9, -size, 0)], [r * 1.35 * k, r * k, r * 1.35 * k]), .006)
    return d


def hand(p, s, y0, grip):
    d = union(ellipsoid(p, (0, y0 - .012, 0), (.019, .013, .012)), ellipsoid(p, (0, y0 - .026, .002), (.021, .011, .012)), .006)
    for i in range(4):
        z = .030 - i * .020
        reach = (.036, .038, .035, .028)[i]
        a = (0, y0 - .035, z * .45)
        b = (0, y0 - .092, z)
        curl = grip * 1.35
        c = (-s * np.sin(curl * .55) * reach, b[1] - np.cos(curl * .55) * reach, z * 1.05)
        e = (c[0] - s * np.sin(curl * 1.5) * reach * .7, c[1] - np.cos(curl * 1.5) * reach * .7, z * 1.05)
        f = (e[0] - s * np.sin(curl * 2.2) * reach * .5, e[1] - np.cos(curl * 2.2) * reach * .5, z * 1.05)
        for m, n, r in ((a, b, .0052), (b, c, .0050), (c, e, .0044), (e, f, .0038)):
            d = union(d, cone(p, m, n, r, r * .92), .003)
        for joint in (b, c, e):
            d = union(d, ellipsoid(p, joint, (.0072, .0072, .0072)), .003)
    d = union(d, chain(p, [(-s * .004, y0 - .024, .014), (-s * .016, y0 - .058, .040), (-s * .030, y0 - .088, .036), (-s * .038, y0 - .106, .026)], [.006, .0055, .005, .004]), .004)
    return d


def forearm(p, s, grip):
    return union(two_bones(p, .235, .0082, .013), hand(p, s, -.24, grip), .006)


def shin(p):
    d = union(two_bones(p, .38, .0112, .015), ellipsoid(p, (0, .012, .026), (.019, .022, .011)), .006)
    d = union(d, ellipsoid(p, (0, -.415, -.030), (.022, .022, .032)), .014)
    d = union(d, ellipsoid(p, (0, -.405, .025), (.024, .016, .032)), .014)
    for i in range(5):
        x = (i - 2) * .016
        size = .150 - abs(i - 1) * .010
        d = union(d, chain(p, [(x * .6, -.408, .040), (x, -.428, .095), (x * 1.25, -.436, size)], [.0085, .0068, .0060]), .005)
    return d


# Bronze and cloth worn by the guards.
def helmet(p):
    y = p[..., 1]
    d = np.maximum(ellipsoid(p, (0, .128, -.014), (.092, .098, .112)), .118 - y + smoothstep(.0, -.08, p[..., 2]) * -.085)
    d = cut(d, ellipsoid(p, (0, .122, -.012), (.083, .089, .102)), .003)
    d = union(d, both(np.abs(ellipsoid(p, (0, .128, -.014), (.092, .098, .112))) - .006, np.abs(y - .122 + smoothstep(0, -.08, p[..., 2]) * .085) - .008), .003)
    d = union(d, chain(p, [(0, .150, .098), (0, .185, .112), (0, .205, .098), (0, .220, .106)], [.010, .011, .009, .010], .01), .008)
    return d


def collar(p):
    y = p[..., 1]
    r = np.hypot(p[..., 0] / 1.18, p[..., 2] + .012)
    h = .470 - smoothstep(.055, .175, r) * .085 - .018 * smoothstep(0, .15, p[..., 2])
    d = np.maximum(np.abs(y - h) * .75 - .006, np.maximum(.066 - r, r - .172))
    return groove(d, .5 + .5 * np.cos(r * 2 * PI / .024), .003)


def kilt(p):
    y = p[..., 1]
    a = np.arctan2(p[..., 0], p[..., 2])
    # The rings go on past the hem and the waist; the cuts below open both ends.
    shell = loft(p, [(-.50, .205, .185, 0), (-.18, .165, .140, 0), (0, .140, .112, -.005), (.16, .126, .099, -.010)])
    pleat = .008 * np.cos(a * 22) * smoothstep(.04, -.25, y) + .009 * np.sin(a * 5 + 1)
    hem = -.29 + .030 * np.sin(a * 9) + .018 * np.sin(a * 23 + 2)
    return np.maximum(np.abs(shell - pleat) * .9 - .0055, np.maximum(hem - y, y - .075))


def belt(p):
    y = p[..., 1]
    base = loft(p, [(-.1, .150, .122, -.006), (.11, .134, .107, -.008)])
    d = np.maximum(np.maximum(base - .012, -(base + .004)), np.abs(y - .045) - .024)
    d = groove(d, smoothstep(.6, 1, np.cos(np.arctan2(p[..., 0], p[..., 2]) * 26)), .004)
    apron = box(p, (0, -.11, .150), (.048, .150, .006), .004, turn(-.14))
    apron = groove(apron, .5 + .5 * np.cos(y * 2 * PI / .045), .003)
    return union(d, apron, .004)


def spear_shaft(p):
    return rod(p, (0, -.95, 0), (0, 1.0, 0), .0135)


def spear_head(p):
    y = p[..., 1] - 1.0
    w = np.interp(y, [-.10, 0, .06, .12, .34], [.018, .020, .020, .052, .0])
    blade = np.maximum(np.maximum(np.abs(p[..., 0]) - w, np.abs(p[..., 2]) - .012 + np.abs(p[..., 0]) * .16), np.maximum(-.10 - y, y - .34)) * .8
    return union(blade, rod(p, (0, .88, 0), (0, 1.05, 0), .019), .006)


# ------------------------------------------------------------------ the puzzles of version 2
def scale_stand(p):
    d = union(box(p, (0, .06, 0), (.46, .06, .34), .015), box(p, (0, .16, 0), (.34, .05, .25), .015), .01)
    d = union(d, turned(p, [(.18, .16), (.26, .10), (.34, .055), (1.0, .045), (1.65, .055), (1.72, .085), (1.80, .06)]), .015)
    a = np.arctan2(p[..., 0], p[..., 2])
    d = groove(d, (.5 + .5 * np.cos(a * 8)) * smoothstep(.34, .42, p[..., 1]) * smoothstep(1.62, 1.55, p[..., 1]), .007)
    plume = ellipsoid(p, (0, 2.03, 0), (.085, .27, .022))
    plume = groove(plume, .5 + .5 * np.cos((p[..., 1] - np.abs(p[..., 0]) * 1.4) * 2 * PI / .035), .004)
    return union(d, plume, .02)


def scale_arm(p):
    """Origin at the pivot, arms along x."""
    x = np.abs(p[..., 0])
    q = p.copy()
    q[..., 0] = x
    d = chain(q, [(0, 0, .075), (.45, .05, .075), (.92, 0, .075)], [.045, .032, .024], .04)
    d = union(d, ellipsoid(q, (.94, -.01, .075), (.035, .045, .035)), .015)
    return union(d, rod(p, (0, 0, .02), (0, 0, .13), .085), .012)


def scale_pan(p):
    """Origin at the hook. The dish is .75 lower."""
    d = turned(p, [(-.80, .05), (-.785, .20), (-.74, .285), (-.72, .295)])
    d = cut(d, turned(p, [(-.765, .15), (-.73, .262), (-.70, .28)]), .004)
    for i in range(3):
        a = i * 2 * PI / 3 + PI / 6
        d = union(d, cone(p, (0, 0, 0), (np.sin(a) * .28, -.725, np.cos(a) * .28), .0075, .0075), .004)
    return union(d, ellipsoid(p, (0, -.005, 0), (.022, .03, .022)), .008)


def heart(p):
    """Heart amulet in the shape of a small jar, as the Egyptians carved it."""
    d = turned(p, [(0, .06), (.03, .10), (.12, .150), (.20, .145), (.25, .085), (.275, .070), (.315, .090), (.325, .085)])
    for s in (-1, 1):
        d = union(d, ellipsoid(p, (s * .150, .175, 0), (.030, .045, .035)), .02)
    return groove(d, (np.abs(p[..., 1] - .215) < .008) * 1.0, .006)


def weight(p):
    """Stone weight shaped like a resting duck, a real Egyptian weight."""
    d = ellipsoid(p, (0, .085, 0), (.105, .090, .155))
    d = both(d, .012 - p[..., 1])
    d = union(d, chain(p, [(0, .12, .125), (0, .205, .115), (0, .215, .03)], [.034, .032, .034], .02), .025)
    return union(d, cone(p, (0, .175, .0), (0, .165, -.055), .020, .010), .015)


def crystal(p):
    q = np.abs(p - v(0, .26, 0))
    a = np.arctan2(p[..., 0], p[..., 2])
    r = np.hypot(p[..., 0], p[..., 2]) * np.cos((a / (PI / 3) + .5) % 1 * (PI / 3) - PI / 6)
    return np.maximum((r * 1.0 + q[..., 1] * .52 - .135) * .86, r - .10)


def seal_table(p):
    y, a = p[..., 1], np.arctan2(p[..., 0], p[..., 2])
    d = turned(p, [(0, 1.10), (.10, 1.10), (.14, .82), (.60, .72), (.72, 1.30), (.76, 1.62), (.90, 1.64)])
    d = groove(d, (.5 + .5 * np.cos(a * 20)) * smoothstep(.13, .20, y) * smoothstep(.72, .62, y), .03)
    return cut(d, rod(p, (0, .815, 0), (0, 1.2, 0), 1.43), .008)


# ------------------------------------------------------------------ the great halls
KING = 3.9


def king_body(p):
    """Seated pharaoh, sculpted at human size and scaled up to ten metres."""
    q = p / KING
    y = q[..., 1]
    d = union(box(q, (0, .10, .10), (.55, .10, .72), .015), box(q, (0, .56, -.26), (.46, .40, .36), .02), .01)
    d = union(d, box(q, (0, 1.32, -.55), (.33, 1.02, .08), .015), .02)
    # Throne side panels.
    d = cut(d, box(q, (.47, .56, -.26), (.02, .30, .26), .005), .008)
    d = cut(d, box(q, (-.47, .56, -.26), (.02, .30, .26), .005), .008)
    for s in (-1, 1):
        leg = union(cone(q, (s * .17, .92, .30), (s * .17, .62, .29), .125, .115), cone(q, (s * .17, .62, .29), (s * .17, .28, .31), .115, .078), .05)
        leg = union(leg, ellipsoid(q, (s * .17, .97, .335), (.095, .085, .085)), .04)
        foot = union(cone(q, (s * .17, .255, .30), (s * .175, .235, .62), .075, .048), box(q, (s * .175, .222, .50), (.075, .022, .19), .02), .03)
        for i in range(5):
            foot = union(foot, ellipsoid(q, (s * .175 + (i - 2) * .028, .232, .675 - abs(i - 2 + s * .8) * .010), (.0155, .020, .034)), .008)
        d = union(d, union(leg, foot, .03), .015)
    # Kilt over the lap, pleated towards the knees.
    lap = box(q, (0, .955, .07), (.325, .125, .315), .10) + .006 * np.cos(q[..., 0] * 2 * PI / .042)
    d = union(d, lap, .015)
    d = union(d, box(q, (0, .80, .375), (.070, .24, .022), .010) + .003 * np.cos(y * 2 * PI / .05), .01)
    torso = loft(q, [(.90, .25, .17, -.18), (1.08, .215, .15, -.18), (1.28, .245, .16, -.18), (1.48, .305, .17, -.185), (1.62, .30, .14, -.19), (1.72, .15, .11, -.19), (1.82, .10, .10, -.17)])
    for s in (-1, 1):
        torso = union(torso, ellipsoid(q, (s * .135, 1.47, -.055), (.135, .09, .055)), .05)
        torso = union(torso, ellipsoid(q, (s * .335, 1.57, -.19), (.115, .115, .115)), .06)
        arm = union(cone(q, (s * .365, 1.55, -.19), (s * .385, 1.17, -.15), .088, .072), cone(q, (s * .385, 1.17, -.15), (s * .225, 1.095, .21), .076, .048), .04)
        arm = union(arm, box(q, (s * .205, 1.090, .29), (.058, .026, .088), .024), .03)
        arm = cut(arm, box(q, (s * .176, 1.117, .33), (.0025, .012, .05), .001), .006)
        arm = cut(arm, box(q, (s * .205, 1.117, .33), (.0025, .012, .05), .001), .006)
        arm = cut(arm, box(q, (s * .234, 1.117, .33), (.0025, .012, .05), .001), .006)
        torso = union(torso, arm, .025)
    d = union(d, torso, .03)
    # Face.
    head = union(ellipsoid(q, (0, 1.985, -.10), (.130, .165, .145)), ellipsoid(q, (0, 1.895, -.035), (.092, .075, .085)), .06)
    head = union(head, cone(q, (0, 1.70, -.16), (0, 1.88, -.13), .095, .085), .03)
    head = union(head, cone(q, (0, 2.025, .038), (0, 1.952, .068), .014, .024), .020)
    for s in (-1, 1):
        head = union(head, ellipsoid(q, (s * .017, 1.947, .055), (.014, .011, .014)), .010)
        head = cut(head, ellipsoid(q, (s * .050, 2.013, .050), (.040, .021, .022)), .022)
        head = union(head, ellipsoid(q, (s * .050, 2.010, .026), (.030, .0135, .016)), .003)
        head = union(head, chain(q, [(s * .018, 2.048, .044), (s * .055, 2.058, .034), (s * .098, 2.045, -.005)], [.006, .007, .005], .006), .006)
        head = union(head, chain(q, [(s * .020, 1.998, .037), (s * .055, 1.993, .032), (s * .108, 2.000, -.015)], [.003, .0035, .003], .004), .003)
        head = union(head, ellipsoid(q, (s * .066, 1.945, .012), (.034, .030, .030)), .03)
        head = union(head, ellipsoid(q, (s * .142, 1.990, -.075), (.016, .046, .028), turn(0, s * .5, 0)), .012)
    head = union(head, ellipsoid(q, (0, 1.905, .047), (.036, .0085, .015)), .006)
    head = union(head, ellipsoid(q, (0, 1.889, .044), (.030, .0090, .015)), .003)
    # Striped headcloth.
    stripe = .0050 * np.cos(y * 2 * PI / .034)
    cloth = loft(q, [(1.63, .235, .115, -.22), (1.74, .265, .135, -.21), (1.88, .245, .155, -.185), (2.02, .205, .170, -.155), (2.12, .165, .165, -.13), (2.19, .11, .12, -.13)]) - stripe
    cloth = cut(cloth, ellipsoid(q, (0, 1.945, .055), (.128, .150, .165)), .015)
    cloth = cut(cloth, box(q, (0, 1.72, .04), (.085, .14, .16), .04), .015)
    for s in (-1, 1):
        cloth = union(cloth, box(q, (s * .155, 1.585, -.028), (.056, .185, .030), .014, turn(-.10, 0, s * -.04)) - stripe * .8, .015)
    return union(d, union(head, cloth, .006), .012) * KING


def king_gold(p):
    q = p / KING
    y = q[..., 1]
    crown = loft(q, [(2.115, .168, .168, -.13), (2.20, .172, .170, -.135), (2.34, .150, .150, -.145), (2.50, .095, .095, -.155), (2.60, .062, .062, -.158), (2.655, .070, .070, -.158), (2.685, .040, .040, -.158)])
    band_ = loft(q, [(2.085, .172, .172, -.128), (2.128, .176, .176, -.128)])
    d = union(crown, band_, .006)
    snake = chain(q, [(0, 2.10, .050), (0, 2.150, .078), (0, 2.205, .068), (0, 2.235, .092)], [.016, .024, .018, .012], .015)
    d = union(d, union(snake, ellipsoid(q, (0, 2.165, .076), (.036, .042, .012)), .012), .01)
    beard = loft(q, [(1.625, .030, .026, .018), (1.70, .036, .030, .010), (1.80, .028, .026, .0), (1.852, .022, .022, -.002)]) + .003 * np.cos(y * 2 * PI / .026)
    d = union(d, beard)
    torso = loft(q, [(1.28, .245, .16, -.18), (1.48, .305, .17, -.185), (1.62, .30, .14, -.19), (1.72, .15, .11, -.19), (1.82, .10, .10, -.17)])
    zone = np.hypot(q[..., 0], (y - 1.74) * 1.05)
    rings = .5 + .5 * np.cos(zone * 2 * PI / .040)
    d = union(d, both(both(torso - .034 - rings * .006, zone - .285), .02 - q[..., 2] - .20))
    for s in (-1, 1):
        d = union(d, ring(q, (s * .372, 1.40, -.178), .086, .014))
        d = union(d, ring(q, (s * .272, 1.117, .105), .057, .012, (1, 1), turn(1.45, s * .35, 0)))
    return d * KING


def great_column(p):
    """Papyrus column, 13.8 metres, with carved rings and an open flower for a capital."""
    y, a = p[..., 1], np.arctan2(p[..., 0], p[..., 2])
    d = loft(p, [(0, 1.40, 1.40, 0), (.42, 1.40, 1.40, 0), (.55, 1.28, 1.28, 0)])
    shaft = loft(p, [(.45, .86, .86, 0), (1.1, 1.06, 1.06, 0), (3.0, 1.08, 1.08, 0), (9.6, .92, .92, 0), (10.2, .90, .90, 0)])
    leaf = np.abs(((a * 8 / (2 * PI)) % 1) - .5) * 2
    shaft = shaft - .05 * smoothstep(0, .25, (2.5 - leaf * 1.6) - y) * smoothstep(.5, .7, y)
    flute = np.abs(np.cos(a * 8)) ** .6
    shaft = shaft + (1 - flute) * .07 * smoothstep(6.3, 6.5, y) * smoothstep(9.5, 9.3, y)
    for h, w in ((3.0, .10), (3.3, .05), (6.05, .05), (6.3, .10), (9.55, .06), (9.75, .06), (9.95, .06), (10.15, .06)):
        shaft = union(shaft, loft(p, [(h - w, 1.16 - h * .017, 1.16 - h * .017, 0), (h + w, 1.16 - h * .017, 1.16 - h * .017, 0)]), .03)
    # Shallow panels with signs in the middle zone.
    panel = np.abs(((a * 6 / (2 * PI)) % 1) - .5) * 2
    shaft = shaft + .045 * smoothstep(.80, .74, panel) * smoothstep(3.5, 3.56, y) * smoothstep(5.86, 5.80, y)
    u, w = (((a * 6 / (2 * PI)) % 1) - .5) * 1.05, y - 4.66
    sign = np.minimum(np.abs(np.hypot(u / .75, w - .52) - .24) - .055, np.minimum(np.maximum(np.abs(u) - .06, np.abs(w + .30) - .56), np.maximum(np.abs(u) - .27, np.abs(w - .16) - .055)))
    shaft = shaft - .055 * smoothstep(.02, -.02, sign)
    d = union(d, shaft, .03)
    petal = np.abs(np.cos(a * 8)) ** .5
    bell = loft(p, [(10.2, .92, .92, 0), (10.8, .98, .98, 0), (11.6, 1.20, 1.20, 0), (12.3, 1.62, 1.62, 0), (12.62, 1.74, 1.74, 0), (12.70, 1.55, 1.55, 0)])
    bell = bell + (1 - petal) * .09 * smoothstep(10.3, 10.8, y) * smoothstep(12.6, 12.2, y)
    d = union(d, bell, .02)
    return union(d, box(p, (0, 13.25, 0), (1.05, .60, 1.05), .03), .03)


def winged_sun(p):
    """Sun disc with two cobras and spread wings, seven metres wide."""
    x, y, z = np.abs(p[..., 0]), p[..., 1], p[..., 2]
    t = np.clip((x - .45) / 3.05, 0, 1)
    top, low = .46 + .20 * np.sin(PI * t) - .10 * t, -.62 + .92 * t ** 1.7
    flat = np.maximum(np.maximum(y - top, low - y), np.maximum(x - 3.5, .3 - x)) * .75
    down = np.clip((top - y) / np.maximum(top - low, .05), 0, 1)
    count = np.where(down < .30, 26, np.where(down < .58, 19, 13))
    edge = np.abs(((t * count + down * 1.4) % 1) - .5) * 2
    relief = .115 - .040 * (down > .30) - .035 * (down > .58) + .030 * np.sqrt(np.maximum(1 - edge ** 2, 0))
    wings = np.maximum(flat, np.maximum(z - relief, -.10 - z) * .6)
    d = union(wings, ellipsoid(p, (0, .02, .06), (.70, .70, .30)), .02)
    d = union(d, ring(p, (0, .02, .10), .74, .055, (1, 1), turn(PI / 2)), .02)
    q = np.stack([x, y, z], -1)
    snake = chain(q, [(.30, -.62, .10), (.66, -.70, .14), (.92, -.42, .18), (.88, -.10, .24), (.98, .10, .36)], [.05, .07, .10, .085, .055], .06)
    snake = union(snake, ellipsoid(q, (.89, -.20, .22), (.16, .24, .05)), .05)
    return union(d, snake, .02)


def piece(material, field, box_, triangles, voxel):
    return Piece(material, field, box_[0], box_[1], triangles, voxel)


def cube(x, y0, y1, z=None):
    z = x if z is None else z
    return (-x, y0, -z), (x, y1, z)


BONE = 'bone'
MODELS = {
    'Anubis': [piece('basalt', anubis, ((-.58, -.02, -.70), (.58, 2.92, .94)), 26000, .0095)],
    'Osiris': [piece('gold', osiris, cube(.13, -.01, .91, .15), 14000, .0028)],
    'Vase': [piece('gold', vase, cube(.18, -.01, .53), 9000, .0032), piece('rose', rose_head, ((-.10, .66, -.09), (.11, .80, .11)), 5000, .0022), piece('leaf', rose_stem, cube(.09, .28, .74), 1800, .0026)],
    'Mirror': [piece('gold', hand_mirror_gold, cube(.19, -.01, .71, .10), 9000, .0028), piece('glass', hand_mirror_glass, ((-.17, .35, -.01), (.17, .69, .02)), 900, .0025)],
    'Web': [piece('gold', web, ((-.28, .14, -.02), (.28, .70, .035)), 12000, .0021), piece('gold', spider, ((-.03, .36, -.01), (.14, .57, .06)), 3000, .0018), piece('ebony', web_frame, cube(.31, -.01, .72, .09), 3500, .004)],
    'Brazier': [piece('gold', brazier, cube(.19, -.01, .36), 8000, .0036)],
    'Pillar': [piece('stone', pillar, cube(.72, -.02, 5.03), 9000, .022)],
    'Pedestal': [piece('stone', pedestal, cube(.37, -.01, 1.06), 3000, .008)],
    'Torch': [piece('bronze', torch, ((-.13, -.19, -.01), (.13, .41, .42)), 3500, .0042)],
    'Coffin': [piece('stone', lambda p: coffin(p, False), cube(.52, -.02, .56, 1.18), 5000, .012)],
    'CoffinLid': [piece('gold', lambda p: coffin(p, True), ((-.52, .48, -1.18), (.52, .90, 1.18)), 14000, .0085)],
    'Jar': [piece('clay', jar, cube(.29, -.01, .88), 4000, .008)],
    'Barrel': [piece('wood', barrel, cube(.37, -.01, .92), 4000, .009), piece('bronze', hoops, cube(.38, .05, .85), 2200, .007)],
    'Crate': [piece('wood', crate, cube(.41, -.01, .78), 3500, .009)],
    'Mug': [piece('clay', mug, ((-.06, -.005, -.06), (.095, .125, .06)), 1600, .0024)],
    'Door': [piece('stone', door, ((-1.84, -.02, -.24), (1.84, 4.44, .30)), 26000, .016)],
    'Scarab': [piece('gold', scarab, ((-.18, -.005, -.21), (.18, .115, .20)), 5000, .0034)],
    'ScaleStand': [piece('gold', scale_stand, ((-.48, -.01, -.36), (.48, 2.39, .36)), 7000, .0085)],
    'ScaleArm': [piece('gold', scale_arm, ((-1.0, -.10, .0), (1.0, .11, .15)), 2600, .0055)],
    'ScalePan': [piece('bronze', scale_pan, cube(.31, -.82, .04), 3600, .0052)],
    'Heart': [piece('basalt', heart, ((-.19, -.005, -.17), (.19, .34, .17)), 2600, .0042)],
    'Weight': [piece('basalt', weight, ((-.12, .0, -.17), (.12, .26, .17)), 1800, .0040)],
    'Crystal': [piece('crystal', crystal, cube(.12, -.01, .53), 500, .006)],
    'SealTable': [piece('stone', seal_table, cube(1.68, -.02, .93), 9000, .016)],
    'Colossus': [piece('stone', king_body, ((-2.2, -.05, -2.5), (2.2, 9.3, 3.3)), 60000, .036), piece('gold', king_gold, ((-1.9, 4.2, -1.5), (1.9, 10.55, 1.3)), 24000, .026)],
    'GreatColumn': [piece('stone', great_column, cube(1.80, -.04, 13.9), 30000, .042)],
    'WingedSun': [piece('gold', winged_sun, ((-3.6, -.95, -.14), (3.6, .85, .50)), 26000, .017)],
    'Skull': [piece(BONE, skull, ((-.10, -.02, -.12), (.10, .23, .12)), 5200, .0026)],
    'Jaw': [piece(BONE, jaw, ((-.08, -.11, -.02), (.08, .02, .11)), 1800, .0025)],
    'Ribs': [piece(BONE, ribs, ((-.20, -.04, -.14), (.20, .54, .12)), 9000, .0036)],
    'Pelvis': [piece(BONE, pelvis, ((-.16, -.13, -.11), (.16, .14, .08)), 2600, .0036)],
    'UpperArm': [piece(BONE, lambda p: long_bone(p, .28, .020, .0110, .021), cube(.035, -.31, .03), 900, .0032)],
    'ForearmA': [piece(BONE, lambda p: forearm(p, 1, .9), ((-.09, -.43, -.05), (.05, .02, .06)), 3200, .0024)],
    'ForearmB': [piece(BONE, lambda p: forearm(p, -1, .35), ((-.05, -.43, -.05), (.10, .02, .06)), 3200, .0024)],
    'Thigh': [piece(BONE, lambda p: long_bone(p, .42, .026, .0145, .029), cube(.045, -.46, .04), 1100, .0038)],
    'Shin': [piece(BONE, shin, ((-.06, -.46, -.08), (.06, .05, .18)), 2600, .0032)],
    'Helmet': [piece('bronze', helmet, ((-.11, .0, -.14), (.11, .24, .13)), 3000, .0030)],
    'Collar': [piece('gold', collar, ((-.21, .35, -.19), (.21, .49, .17)), 4000, .0034)],
    'Kilt': [piece('cloth', kilt, cube(.23, -.36, .10, .21), 4200, .0042), piece('bronze', belt, cube(.18, -.28, .08, .18), 2600, .0040)],
    'Spear': [piece('wood', spear_shaft, cube(.022, -.97, 1.02), 300, .0052), piece('bronze', spear_head, cube(.065, .86, 1.36, .03), 1000, .0032)],
}
