"""Win-screen celebration sounds, synthesised (no third-party audio): python Tools/win_sfx.py Assets/Game/Audio/SFX
  win_star_1..3   bright wool-bell "ding", three rising notes (one per star)
  win_confetti    party popper: soft pop + a breath of paper
  win_firework_1..2  soft "thoomp" + sparkling crackle that dies away"""
import numpy as np, wave, sys, os

sr = 44100
out = sys.argv[1]
rng = np.random.default_rng(11)


def filt(x, kind, cut):
    """Gentle low / high / band filter done in the frequency domain (numpy only, soft slopes so nothing rings)."""
    spec = np.fft.rfft(x)
    f = np.fft.rfftfreq(len(x), 1 / sr)
    lo = lambda c: 1 / (1 + (f / c) ** 4)
    hi = lambda c: 1 - 1 / (1 + (f / c) ** 4)
    cut = np.array(cut, ndmin=1)
    gain = lo(cut[0]) if kind == 'low' else hi(cut[0]) if kind == 'high' else hi(cut[0]) * lo(cut[1])
    return np.fft.irfft(spec * gain, len(x))


def save(name, x, peak):
    x = x / np.abs(x).max() * peak
    fade = int(0.01 * sr)
    x[-fade:] *= np.linspace(1, 0, fade)
    w = wave.open(os.path.join(out, name), 'wb')
    w.setnchannels(1); w.setsampwidth(2); w.setframerate(sr)
    w.writeframes((x * 32767).astype(np.int16).tobytes()); w.close()


# Star: glockenspiel-like bell (inharmonic partials, each dying faster than the one below) + a tiny felt tap
for k, f in enumerate((1046.5, 1318.5, 1568.0)):          # C6, E6, G6: a rising major chord
    n = int(0.62 * sr); t = np.arange(n) / sr
    x = np.zeros(n)
    for mult, amp, dec in ((1.0, 1.0, 0.20), (2.76, 0.42, 0.11), (5.40, 0.20, 0.06), (8.93, 0.08, 0.035)):
        x += amp * np.sin(2 * np.pi * f * mult * t) * np.exp(-t / dec)
    x *= np.minimum(t / 0.002, 1)
    tap = filt(rng.standard_normal(n), 'low', 3500) * np.exp(-t / 0.006) * 0.35
    save("win_star_%d.wav" % (k + 1), x + tap, 0.62)

# Confetti: rounded pop (low thump + short crack) and paper rustling out
n = int(0.55 * sr); t = np.arange(n) / sr
f = 150 + 230 * np.exp(-t / 0.018)                       # high enough for a phone speaker
thump = np.sin(2 * np.pi * np.cumsum(f) / sr) * np.exp(-t / 0.05)
crack = filt(rng.standard_normal(n), 'band', (900, 5200)) * np.exp(-t / 0.012) * 0.9
rustle = filt(rng.standard_normal(n), 'band', (3200, 9000)) * np.minimum(t / 0.03, 1) * np.exp(-np.maximum(t - 0.03, 0) / 0.14)
rustle *= 0.5 + 0.5 * np.abs(np.sin(2 * np.pi * 23 * t + rng.uniform(0, 6)))        # fluttering, not a steady hiss
save("win_confetti.wav", thump * 0.8 + crack + rustle * 0.5, 0.7)

# Firework: soft far-away burst, then sparks crackling and thinning out
for k in range(2):
    n = int(1.0 * sr); t = np.arange(n) / sr
    f = 82 + 130 * np.exp(-t / 0.05)                       # a phone speaker has nothing below ~150 Hz
    boom = np.sin(2 * np.pi * np.cumsum(f) / sr) * np.minimum(t / 0.004, 1) * np.exp(-t / 0.13)
    puff = filt(rng.standard_normal(n), 'low', 1400) * np.exp(-t / 0.05) * 0.5
    sparks = np.zeros(n)
    for _ in range(70):
        at = 0.06 + rng.exponential(0.22)
        if at > 0.92:
            continue
        i = int(at * sr); m = int(rng.uniform(0.002, 0.006) * sr)
        sparks[i:i + m] += rng.standard_normal(m) * np.hanning(m) * np.exp(-at / 0.32) * rng.uniform(0.4, 1.0)
    sparks = filt(sparks, 'high', 2600)
    ping = np.zeros(n)
    for _ in range(9):                                     # a few glassy twinkles inside the crackle
        at = rng.uniform(0.08, 0.6); i = int(at * sr); m = int(0.09 * sr)
        tt = np.arange(m) / sr
        ping[i:i + m] += np.sin(2 * np.pi * rng.uniform(3200, 6200) * tt) * np.exp(-tt / 0.02) * np.exp(-at / 0.3) * 0.25
    save("win_firework_%d.wav" % (k + 1), boom * 0.7 + puff + sparks * 0.7 + ping * 0.55, 0.66)
print("ok")
