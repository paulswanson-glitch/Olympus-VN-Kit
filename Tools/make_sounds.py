"""Makes the demo's stand-in sounds. Put real ones over the files of the same name.   python Tools/make_sounds.py"""
import os, wave
import numpy as np
OUT = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "Assets", "Audio")
R = 44100
rnd = np.random.default_rng(11)
def band(seconds, low, high):  # noise between two pitches; made in the spectrum, so its end runs into its start
    n = int(R * seconds); f = np.fft.rfftfreq(n, 1 / R)
    s = np.fft.rfft(rnd.standard_normal(n)) / (1 + (f / high) ** 4) * (f / low) ** 2 / (1 + (f / low) ** 2)
    x = np.fft.irfft(s, n); return x / np.abs(x).max()
def t(seconds): return np.arange(int(R * seconds)) / R
def save(name, x, level):
    x = x / np.abs(x).max() * level
    os.makedirs(OUT, exist_ok=True)
    with wave.open(os.path.join(OUT, name + ".wav"), "wb") as w: w.setnchannels(1); w.setsampwidth(2); w.setframerate(R); w.writeframes((x * 32767).astype("<i2").tobytes())
    print(name)
def ends(x, fade=.02):
    n = int(R * fade); x = x.copy(); x[:n] *= np.linspace(0, 1, n); x[-n:] *= np.linspace(1, 0, n); return x
rain = band(16, 500, 6000) * .5 + band(16, 90, 260) * .35
for _ in range(1500):  # drops on tin
    at = rnd.integers(0, len(rain)); d = t(.03); drop = np.sin(2 * np.pi * rnd.uniform(1400, 3800) * d) * np.exp(-d * 190) * rnd.uniform(.05, .4)
    rain[(at + np.arange(len(d))) % len(rain)] += drop
save("rain", rain, .5)
d = t(2.2); chime = sum(np.where(d >= s, np.sin(2 * np.pi * f * (d - s)) * np.exp(-np.maximum(d - s, 0) * 3.2), 0) for s, f in ((0, 784), (.32, 659), (.64, 523)))
save("chime", ends(chime + band(2.2, 900, 3000) * .05), .5)
d = t(2.6); save("wind", ends(band(2.6, 180, 900) * np.sin(np.pi * d / 2.6) ** 2 + np.sign(np.sin(2 * np.pi * 9 * d)) * band(2.6, 1800, 5000) * .22 * np.sin(np.pi * d / 2.6) ** 4), .6)
d = t(2.4); horn = sum(np.sin(2 * np.pi * f * d + .4 * np.sin(2 * np.pi * 5 * d)) for f in (277, 330, 415)); save("horn", ends(horn * np.minimum(1, d * 6) * np.minimum(1, (2.4 - d) * 1.6) + band(2.4, 200, 900) * .4, .05), .28)
d = t(5); beat = (np.sin(2 * np.pi * 3.4 * d * (1 - d / 14)) > .8) * 1.0
train = band(5, 50, 340) * np.minimum(1, d * 1.6) * np.exp(-np.maximum(d - 3, 0) * 1.5) * (1 + beat) + np.sin(2 * np.pi * (2300 - 90 * d) * d) * .13 * np.clip(d - 1.6, 0, 1) * np.clip(4.7 - d, 0, 1)
save("train", ends(train, .05), .7)
d = t(1.6); save("doors", ends(band(1.6, 1800, 9000) * np.exp(-d * 2.6) + np.where(d > 1.1, np.sin(2 * np.pi * 92 * d) * np.exp(-np.maximum(d - 1.1, 0) * 22), 0)), .45)
d = t(.09); save("choose", ends(np.sin(2 * np.pi * 620 * d) * np.exp(-d * 45), .003), .3)
d = t(.7); save("item", ends(sum(np.where(d >= s, np.sin(2 * np.pi * f * (d - s)) * np.exp(-np.maximum(d - s, 0) * 8), 0) for s, f in ((0, 660), (.1, 880), (.2, 1320))), .004), .35)
