"""Synthesizes every sound of the game as mono 44.1 kHz WAV files."""
import os
import wave

import numpy as np

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'Game', 'Assets', 'Pharaoh', 'Art', 'Sounds')
R = 44100
rng = np.random.default_rng(3)


def times(seconds):
    return np.arange(int(R * seconds)) / R


def band(seconds, low, high, slope=1.0):
    n = int(R * seconds)
    f = np.fft.rfftfreq(n, 1 / R)
    s = np.exp(2j * np.pi * rng.random(len(f))) * ((f > low) & (f < high)) / np.maximum(f, 20) ** (slope / 2)
    x = np.fft.irfft(s, n)
    return x / np.abs(x).max()


def save(name, x, peak=.85):
    x = x / np.abs(x).max() * peak
    with wave.open(os.path.join(OUT, name + '.wav'), 'wb') as f:
        f.setnchannels(1)
        f.setsampwidth(2)
        f.setframerate(R)
        f.writeframes((x * 32767).astype('<i2').tobytes())


def bell(seconds, notes, decay):
    t = times(seconds)
    x = np.zeros_like(t)
    for start, f, a in notes:
        s = np.maximum(t - start, 0)
        for k, g in ((1, 1), (2.76, .45), (5.4, .2), (8.9, .08)):
            x += (t >= start) * a * g * np.sin(2 * np.pi * f * k * s) * np.exp(-s * decay * (.6 + k * .4))
    return x * np.minimum(1, (seconds - t) * 8)


os.makedirs(OUT, exist_ok=True)
for i in range(5):
    t = times(.32)
    grit = band(.32, 1500, 7500) * np.exp(-t * 26) * (.5 + .5 * np.abs(band(.32, 20, 90)))
    save(f'step{i + 1}', band(.32, 50, 260 + i * 25) * np.exp(-t * 34) + grit * .34, .8)
for i in range(4):
    t = times(.09)
    f = (310, 390, 265, 455)[i]
    save(f'rattle{i + 1}', (np.sin(2 * np.pi * f * t) + .6 * np.sin(2 * np.pi * f * 2.7 * t) + band(.09, 800, 5000) * .5) * np.exp(-t * 62), .7)
save('take', bell(1.2, [(0, 660, .7), (.08, 990, .5)], 5))
save('place', bell(3.0, [(0, 220, 1), (.10, 330, .8), (.22, 440, .7), (.36, 660, .5)], 1.6) + np.pad(band(.4, 40, 200) * np.exp(-times(.4) * 12), (0, int(R * 3) - int(R * .4))) * 1.3)
save('reveal', bell(4.0, [(i * .13, f, .7) for i, f in enumerate((293.7, 349.2, 440, 554.4, 698.5))], 1.3))
t = times(.9)
save('wrong', np.sin(2 * np.pi * 62 * t * (1 - t * .15)) * np.exp(-t * 5) + band(.9, 40, 300) * np.exp(-t * 9))
t = times(1.0)
knock = sum((t >= s) * a * np.exp(-np.maximum(t - s, 0) * 30) for s, a in ((0, .5), (.42, 1), (.55, .5), (.64, .3)))
save('wood', (band(1, 90, 900) + .4 * np.sin(2 * np.pi * 140 * t)) * knock + band(1, 500, 3000) * .10 * np.exp(-((t - .2) / .12) ** 2))
t = times(5.6)
save('door', (band(5.6, 28, 170) * (.7 + .3 * band(5.6, 1, 8)) + band(5.6, 300, 2600) * .16 * np.abs(band(5.6, 4, 30))) * np.minimum(1, t * 3) * np.minimum(1, (5.6 - t) * 2.5) + np.exp(-np.maximum(t - 5.0, 0) * 14) * (t > 5.0) * band(5.6, 30, 160) * 1.4)
# Loops: band() builds them from whole periods, so they repeat without a click.
t = times(16)
drone = sum(a * np.sin(2 * np.pi * round(f * 16) / 16 * t + p) * (.7 + .3 * np.sin(2 * np.pi * k * t / 16 + p)) for f, a, p, k in ((55, 1, 0, 1), (82.4, .5, 1, 2), (87.3, .28, 2, 3), (110, .22, 3, 1), (164.8, .09, 1, 2)))
save('ambience', drone * .35 + band(16, 120, 900) * .30 * (.6 + .4 * np.sin(2 * np.pi * 2 * t / 16)), .6)
crackle = np.zeros(int(R * 6))
for _ in range(150):
    at, n = rng.integers(0, len(crackle) - 900), int(rng.integers(60, 700))
    crackle[at:at + n] += rng.normal(size=n) * np.exp(-np.arange(n) / n * 7) * rng.random() ** 2.5
save('fire', band(6, 60, 700) * .28 + crackle * .5, .7)
t = times(8)
save('portal', sum(np.sin(2 * np.pi * f * t + np.sin(2 * np.pi * t * k / 8) * 2) * a for f, a, k in ((110, 1, 3), (165, .7, 5), (220, .5, 2), (330, .3, 7))) * .3 + band(8, 400, 3000) * .22, .6)
