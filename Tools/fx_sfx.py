"""Gameplay effect sounds, synthesised (no third-party audio): python Tools/fx_sfx.py Assets/Game/Audio/SFX
  ice_chip_1..2   a chip snaps off the ice: short glassy tick
  ice_break       the ice bursts: crunch + a shower of glass pings
  slot_add        a new rack socket: falls (soft whoosh), lands (wooden thock at 0.30 s = RackSocket Drop Time), two rising chime notes
  coin            a won coin lands in the coin bar: bright two-note metal "ching" (B6 -> E7) with a light tick"""
import numpy as np, wave, sys, os

sr = 44100
out = sys.argv[1]
rng = np.random.default_rng(23)


def filt(x, kind, cut):
    spec = np.fft.rfft(x)
    f = np.fft.rfftfreq(len(x), 1 / sr)
    lo = lambda c: 1 / (1 + (f / c) ** 4)
    hi = lambda c: 1 - 1 / (1 + (f / c) ** 4)
    cut = np.array(cut, ndmin=1)
    gain = lo(cut[0]) if kind == 'low' else hi(cut[0]) if kind == 'high' else hi(cut[0]) * lo(cut[1])
    return np.fft.irfft(spec * gain, len(x))


def save(name, x, peak):
    x = x / np.abs(x).max() * peak
    fade = int(0.008 * sr)
    x[-fade:] *= np.linspace(1, 0, fade)
    w = wave.open(os.path.join(out, name), 'wb')
    w.setnchannels(1); w.setsampwidth(2); w.setframerate(sr)
    w.writeframes((x * 32767).astype(np.int16).tobytes()); w.close()


def ping(n, at, freq, decay, amp=1.0):
    """One glassy partial starting at 'at' seconds."""
    x = np.zeros(n)
    i = int(at * sr)
    t = np.arange(n - i) / sr
    x[i:] = np.sin(2 * np.pi * freq * t) * np.exp(-t / decay) * amp
    return x


def bell(n, at, freq, amp=1.0):
    return sum(ping(n, at, freq * m, d, a * amp) for m, a, d in ((1.0, 1.0, 0.22), (2.76, 0.4, 0.11), (5.4, 0.18, 0.06)))


# Ice chip: a dry crack and two or three high glass partials that die at once
for k, base in enumerate((3100.0, 3650.0)):
    n = int(0.16 * sr); t = np.arange(n) / sr
    crack = filt(rng.standard_normal(n), 'band', (2200, 9000)) * np.exp(-t / 0.006)
    glass = ping(n, 0.0, base, 0.030) + ping(n, 0.004, base * 1.52, 0.022, 0.6) + ping(n, 0.009, base * 2.31, 0.014, 0.35)
    save("ice_chip_%d.wav" % (k + 1), crack * 0.8 + glass, 0.55)

# Ice break: crunch, then many small shards ringing as they scatter
n = int(0.6 * sr); t = np.arange(n) / sr
crunch = filt(rng.standard_normal(n), 'band', (1200, 8000)) * np.exp(-t / 0.035)
thud = np.sin(2 * np.pi * np.cumsum(170 + 160 * np.exp(-t / 0.02)) / sr) * np.exp(-t / 0.045) * 0.6
shards = np.zeros(n)
for _ in range(16):
    at = rng.exponential(0.07)
    if at < 0.42:
        shards += ping(n, at, rng.uniform(2600, 6800), rng.uniform(0.02, 0.06), rng.uniform(0.25, 0.7) * np.exp(-at / 0.2))
save("ice_break.wav", crunch + thud + shards * 0.7, 0.7)

# New slot: whoosh down for 0.30 s, thock when it lands, then E6 -> A6
land = 0.30
n = int(0.95 * sr); t = np.arange(n) / sr
air = rng.standard_normal(n)
whoosh = np.zeros(n)
for lo, hi, a, b in ((2600, 5200, 0.0, 0.12), (1500, 3200, 0.08, 0.22), (700, 1700, 0.17, 0.31)):   # the band slides down as it falls
    shape = np.clip((t - a) / 0.05, 0, 1) * np.clip((b + 0.05 - t) / 0.05, 0, 1)
    whoosh += filt(air, 'band', (lo, hi)) * shape
whoosh *= np.clip(t / land, 0, 1) ** 1.2 * 1.5
i = int(land * sr); tl = np.arange(n - i) / sr
thock = np.zeros(n)
thock[i:] = np.sin(2 * np.pi * np.cumsum(190 + 260 * np.exp(-tl / 0.012)) / sr) * np.exp(-tl / 0.06)
thock[i:] += filt(rng.standard_normal(n - i), 'band', (800, 3800)) * np.exp(-tl / 0.008) * 0.5
chime = bell(n, land + 0.03, 1318.5, 0.6) + bell(n, land + 0.14, 1760.0, 0.75)
save("slot_add.wav", whoosh + thock * 0.9 + chime * 0.8, 0.7)

# Coin: a tiny metal tick, then two quick bright notes with inharmonic (metal) partials
n = int(0.26 * sr); t = np.arange(n) / sr
tick = filt(rng.standard_normal(n), 'band', (4500, 11000)) * np.exp(-t / 0.003)


def metal(at, freq, amp):
    return sum(ping(n, at, freq * m, d, a * amp) for m, a, d in ((1.0, 1.0, 0.07), (2.41, 0.32, 0.035), (3.98, 0.14, 0.02)))


save("coin.wav", tick * 0.35 + metal(0.0, 1975.5, 0.8) + metal(0.045, 2637.0, 1.0), 0.6)
print("ok")
