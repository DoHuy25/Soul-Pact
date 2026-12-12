# Generates the game's chiptune sound effects and music as 16-bit mono WAV files.
# Everything is synthesised here from square / triangle / noise waves, so there are no
# licensing concerns. Usage: python make_audio.py <output folder>
import sys, os, wave
import numpy as np

SR = 22050
OUT = sys.argv[1] if len(sys.argv) > 1 else 'out'
os.makedirs(OUT, exist_ok=True)
rng = np.random.default_rng(3)

def t_axis(dur): return np.arange(int(SR * dur)) / SR

def freq(note):
    """'A4', 'C#5', 'Eb3' -> Hz"""
    names = {'C': 0, 'D': 2, 'E': 4, 'F': 5, 'G': 7, 'A': 9, 'B': 11}
    n = names[note[0]]; i = 1
    if note[i:i+1] == '#': n += 1; i += 1
    elif note[i:i+1] == 'b': n -= 1; i += 1
    octave = int(note[i:])
    return 440.0 * 2 ** ((n + 12 * (octave + 1) - 69) / 12)

def square(f, dur, duty=0.5):
    ph = np.cumsum(np.full(int(SR * dur), f) if np.isscalar(f) else f) / SR
    return np.where((ph % 1.0) < duty, 1.0, -1.0)

def sweep_square(f0, f1, dur, duty=0.5):
    f = np.linspace(f0, f1, int(SR * dur))
    return square(f, dur, duty)

def triangle(f, dur):
    ph = np.cumsum(np.full(int(SR * dur), f) if np.isscalar(f) else f) / SR
    return 2 * np.abs(2 * (ph % 1.0) - 1) - 1

def noise(dur):
    # chunky 8-bit style noise: hold each random value for a few samples
    n = int(SR * dur); hold = 3
    v = rng.uniform(-1, 1, n // hold + 1)
    return np.repeat(v, hold)[:n]

def env(n, attack=0.005, release=0.05, total=None):
    """Linear attack, exponential-ish decay to zero at the end (no clicks)."""
    a = max(1, int(SR * attack)); e = np.ones(n)
    e[:a] = np.linspace(0, 1, a)
    r = min(n - a, max(1, int(SR * release)))
    e[n - r:] *= np.linspace(1, 0, r) ** 2
    return e

def decay(n, rate):
    return np.exp(-rate * np.arange(n) / SR)

def seq(notes, step, wave_fn, gate=0.85, vol=1.0, duty=0.5):
    """notes: list of note names or None (rest); each lasts `step` seconds."""
    out = []
    for nt in notes:
        n = int(SR * step)
        if nt is None:
            out.append(np.zeros(n)); continue
        on = int(n * gate)
        w = wave_fn(freq(nt), on / SR) if wave_fn is triangle else wave_fn(freq(nt), on / SR, duty)
        w = w * env(on, 0.003, 0.03) * vol
        out.append(np.concatenate([w, np.zeros(n - on)]))
    return np.concatenate(out)

def mix(*tracks):
    n = max(len(t) for t in tracks)
    m = np.zeros(n)
    for t in tracks: m[:len(t)] += t
    return m

def save(name, x, peak=0.8, rms=None):
    # scale to the peak, but never louder than the target loudness (rms), so harsh square
    # waves and soft noise bursts end up at a similar perceived volume
    x = np.asarray(x, dtype=float)
    gain = peak / (np.max(np.abs(x)) or 1.0)
    if rms:
        gain = min(gain, rms / (np.sqrt(np.mean(x ** 2)) or 1.0))
    x = x * gain
    data = (x * 32767).astype(np.int16)
    with wave.open(os.path.join(OUT, name + '.wav'), 'wb') as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes(data.tobytes())
    print(f'{name}.wav  {len(x) / SR:.2f}s')

# ---------------- sound effects ----------------
def sfx_click():
    d = 0.05; n = int(SR * d)
    return square(1400, d, 0.25) * decay(n, 70) * env(n, 0.001, 0.01)

def sfx_hit():
    d = 0.16; n = int(SR * d)
    body = sweep_square(220, 70, d, 0.5) * decay(n, 18)
    crack = noise(d) * decay(n, 35)
    return (0.6 * body + 0.8 * crack) * env(n, 0.001, 0.03)

def sfx_heal():
    parts = []
    for nt in ['C5', 'E5', 'G5', 'C6', 'E6']:
        d = 0.07; n = int(SR * d)
        parts.append(triangle(freq(nt), d) * env(n, 0.003, 0.03))
    tail = triangle(freq('C6'), 0.25) * decay(int(SR * 0.25), 10) * env(int(SR * 0.25), 0.002, 0.08)
    return np.concatenate(parts + [tail])

def sfx_buff():
    d = 0.24; n = int(SR * d)
    return sweep_square(330, 990, d, 0.25) * env(n, 0.005, 0.08) * (0.7 + 0.3 * np.sin(2 * np.pi * 30 * t_axis(d)))

def sfx_debuff():
    d = 0.28; n = int(SR * d)
    return sweep_square(760, 200, d, 0.5) * env(n, 0.005, 0.1) * (0.7 + 0.3 * np.sin(2 * np.pi * 22 * t_axis(d)))

def sfx_guard():
    d = 0.22; n = int(SR * d)
    ring = square(freq('A5'), d, 0.5) * 0.5 + square(freq('E6'), d, 0.25) * 0.4
    return (ring * decay(n, 14) + noise(d) * decay(n, 60) * 0.4) * env(n, 0.001, 0.05)

def sfx_taunt():
    d = 0.38; n = int(SR * d); tt = t_axis(d)
    f = 110 * (1 + 0.06 * np.sin(2 * np.pi * 11 * tt))
    growl = square(f, d, 0.35) * 0.7 + noise(d) * 0.15
    return growl * env(n, 0.01, 0.15)

def sfx_faint():
    d = 0.6; n = int(SR * d); tt = t_axis(d)
    tone = sweep_square(620, 90, d, 0.5) * (0.6 + 0.4 * (np.sin(2 * np.pi * 16 * tt) > 0))
    return tone * env(n, 0.005, 0.2)

def sfx_summon():
    d = 0.75; n = int(SR * d); tt = t_axis(d)
    rise = noise(d) * np.linspace(0.1, 0.6, n) * (0.5 + 0.5 * np.sin(2 * np.pi * np.linspace(3, 18, n) * tt))
    sparkle = seq(['G5', 'C6', 'E6', 'G6', 'C7', 'G6', 'C7', 'E7'], d / 8, triangle, gate=0.7, vol=0.5)
    return mix(rise * env(n, 0.05, 0.2), sparkle)

def sfx_levelup():
    return seq(['C5', 'D5', 'E5', 'G5', 'A5', 'C6', None, 'C6'], 0.07, square, gate=0.8, duty=0.25)

def jingle(lead, bass, step):
    a = seq(lead, step, square, gate=0.9, vol=0.55, duty=0.25)
    b = seq(bass, step, triangle, gate=0.95, vol=0.8)
    return mix(a, b)

def sfx_victory():
    lead = ['C5', 'E5', 'G5', 'C6', None, 'G5', 'C6', 'C6', 'C6', 'C6']
    bass = ['C3', None, 'G3', None, 'C4', None, 'G3', 'C3', 'C3', 'C3']
    x = jingle(lead, bass, 0.13)
    return x * env(len(x), 0.002, 0.25)

def sfx_defeat():
    lead = ['G4', None, 'Eb4', None, 'C4', None, 'B3', 'C4', 'C4', 'C4']
    bass = ['C3', None, 'Ab2', None, 'F2', None, 'G2', 'C2', 'C2', 'C2']
    x = jingle(lead, bass, 0.17)
    return x * env(len(x), 0.002, 0.35)

# ---------------- music ----------------
def chord_notes(root, minor):
    # root note name with octave, returns triad names via semitone offsets
    base = freq(root)
    return [base, base * 2 ** ((3 if minor else 4) / 12), base * 2 ** (7 / 12)]

def music(progression, bpm, lead_pattern, bass_pattern, hats=True, bars_per_chord=1, lead_duty=0.25):
    """progression: list of (bass root e.g. 'A2', minor?, lead scale notes list for that bar)."""
    beat = 60.0 / bpm; step = beat / 2            # eighth notes
    lead, bass, perc = [], [], []
    for root, minor, scale in progression:
        for _ in range(bars_per_chord):
            # bass: pattern of offsets in semitones from root (None = rest)
            for off in bass_pattern:
                n = int(SR * step)
                if off is None: bass.append(np.zeros(n)); continue
                f = freq(root) * 2 ** (off / 12)
                on = int(n * 0.9)
                bass.append(np.concatenate([triangle(f, on / SR) * env(on, 0.002, 0.02), np.zeros(n - on)]))
            # lead: indices into this bar's scale
            for idx in lead_pattern:
                n = int(SR * step)
                if idx is None: lead.append(np.zeros(n)); continue
                f = freq(scale[idx % len(scale)])
                on = int(n * 0.8)
                lead.append(np.concatenate([square(f, on / SR, lead_duty) * env(on, 0.003, 0.03), np.zeros(n - on)]))
            # percussion: hats on every eighth, kick on beats 1 and 3
            for k in range(8):
                n = int(SR * step); x = np.zeros(n)
                if hats:
                    h = int(SR * 0.025); x[:h] += noise(0.025) * decay(h, 120) * env(h, 0.001, 0.005) * 0.25
                if k in (0, 4):
                    kd = min(n, int(SR * 0.12)); x[:kd] += sweep_square(140, 45, kd / SR) * decay(kd, 25) * env(kd, 0.002, 0.01) * 0.6
                perc.append(x)
    return mix(np.concatenate(lead) * 0.45, np.concatenate(bass) * 0.75, np.concatenate(perc))

def music_menu():
    # calm A minor loop, 4 chords x 2 bars, 92 bpm
    prog = [('A2', True, ['A4', 'C5', 'E5', 'G5', 'E5']),
            ('F2', False, ['A4', 'C5', 'F5', 'A5', 'F5']),
            ('C3', False, ['G4', 'C5', 'E5', 'G5', 'E5']),
            ('G2', False, ['B4', 'D5', 'G5', 'B5', 'D5'])]
    lead = [0, None, 1, 2, None, 3, 2, 1]
    bass = [0, None, 7, None, 12, None, 7, None]
    a = music(prog, 92, lead, bass, hats=False, bars_per_chord=2, lead_duty=0.5)
    lead2 = [4, 3, None, 2, 1, None, 0, None]
    b = music(prog, 92, lead2, bass, hats=False, bars_per_chord=2, lead_duty=0.5)
    return np.concatenate([a, b])

def music_battle():
    # driving A minor loop, 140 bpm
    prog = [('A2', True, ['A4', 'C5', 'E5', 'A5', 'G5']),
            ('G2', False, ['G4', 'B4', 'D5', 'G5', 'F5']),
            ('F2', False, ['F4', 'A4', 'C5', 'F5', 'E5']),
            ('E2', False, ['E4', 'G#4', 'B4', 'E5', 'D5'])]
    bass = [0, 0, 12, 0, 0, 12, 7, 12]
    lead1 = [0, 2, 1, 3, 2, 4, 3, 1]
    lead2 = [3, None, 3, 2, 4, None, 2, 1]
    a = music(prog, 140, lead1, bass, hats=True)
    b = music(prog, 140, lead2, bass, hats=True)
    return np.concatenate([a, b, a, b])

if __name__ == '__main__':
    for name, fn in [('click', sfx_click), ('hit', sfx_hit), ('heal', sfx_heal), ('buff', sfx_buff),
                     ('debuff', sfx_debuff), ('guard', sfx_guard), ('taunt', sfx_taunt), ('faint', sfx_faint),
                     ('summon', sfx_summon), ('levelup', sfx_levelup), ('victory', sfx_victory),
                     ('defeat', sfx_defeat)]:
        save(name, fn(), peak=0.7, rms=0.2)
    save('music_menu', music_menu(), peak=0.55)
    save('music_battle', music_battle(), peak=0.55)
