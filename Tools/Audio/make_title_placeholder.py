"""
The title screen's placeholder music (7 Nov 2026, Round 3, Builder H; his playtest of 6 Nov, M01, and his answer a8: "a CC0
placeholder now, mine later").

His words as the game opened: "the title card... has to have its own separate audio. It has to have music in the background and
it has to do its own thing." Until his own track comes, this makes one, synthesized here from nothing but numpy and scipy: no
samples, no loops or presets from anywhere, so it is ours outright (treat it as CC0) and safe to ship or throw away.

What it is: a cozy café loop, chaos with a hint of cozy, kept calm for a menu someone may sit on for minutes.
  * A major, the key of the café's own door bell (CafeSoundscape: "a faint chime in the café's A major"), so the title and the
    café it opens onto belong together; 84 BPM; 28 bars, exactly 80.0 s; 8th notes swung a little (58:42).
  * Soft chords: a Rhodes-like electric piano (two-operator FM, its bell fading in a quarter second, a little stereo
    detune), rootless jazz voicings round middle C: | Amaj7 | F#m9 | Dmaj9 | E7sus4 E7 | for the four-bar intro, then
    A | Amaj7 C#m7 Dmaj7 Bm7-E7 Amaj7 F#m7 Bm9 E7sus4-E7 |, B | Dmaj7 E7 C#m7 F#m7 Bm7 E7 Amaj7-F#m7 Bm7-E7 |, and
    A' with the borrowed minor iv (Dm6: the nostalgic turn) and a turnaround that lands back on the intro's Amaj7.
  * A gentle bass: a round sine with a little second harmonic, roots and fifths with a walking note into each change.
  * Brushes: a brushed hi-hat on the swung 8ths (band-passed noise, 2 and 4 leaning), a soft brush swish on 2 and 4, and a
    faint circular sweep under it all.
  * A vibraphone-like tune over the A, B and A' sections (a fundamental with the bar's 4x and 10x overtones, a 5 Hz motor
    tremolo), simple and singable, mostly the A major pentatonic.
  * A small synthetic room (decorrelated noise tails, 1.4 s, darkened), a soft master lowpass and a gentle compressor.
  * A SEAMLESS LOOP: everything that rings past bar 28 (notes, the room) is folded back onto the start, and the master is
    processed on three copies end to end and the middle one kept, so the end runs into the start with no seam or click.

Out: a 44.1 kHz, 16-bit, stereo WAV (TPDF-dithered), peak -3 dBFS, about 14 MB, and a .txt beside it saying what it is.

    python3 Tools/Audio/make_title_placeholder.py [<out folder>]      (default Assets/Audio/Music)

Deterministic: the same seed makes the same file, byte for byte.
"""
import os
import sys

import numpy as np
from scipy import signal
from scipy.io import wavfile

SR = 44100
BPM = 84.0
BEAT = 60.0 / BPM
BAR = 4 * BEAT
SWING = 0.58                      # where the off-beat 8th falls in its beat (0.5 straight)
SEED = 6112026
rng = np.random.default_rng(SEED)

NAME = 'TitlePlaceholder'
HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.abspath(os.path.join(HERE, '..', '..'))


def midi_hz(n):
    return 440.0 * 2.0 ** ((n - 69) / 12.0)


def at(bar, beat):
    """Seconds at a bar (0-based) and a beat within it (a .5 off-beat is swung)."""
    whole = np.floor(beat + 1e-9)
    frac = beat - whole
    if abs(frac - 0.5) < 1e-6:
        frac = SWING
    return bar * BAR + (whole + frac) * BEAT


def humanize(t, ms=6.0):
    return t + rng.uniform(-ms, ms) / 1000.0


# ---------------------------------------------------------------------------------------------------- the score

# Chords as rootless voicings (MIDI) and the bass root; each bar is one chord or two (beats 1-2 and 3-4).
V = {
    'Amaj7':  ([56, 59, 61, 64], 45), 'F#m9':  ([57, 61, 64, 68], 42), 'Dmaj9': ([57, 61, 64, 66], 38),
    'E7sus4': ([57, 59, 62, 66], 40), 'E7':    ([56, 59, 62, 66], 40), 'C#m7':  ([56, 59, 61, 64], 37),
    'Dmaj7':  ([57, 61, 62, 66], 38), 'Bm7':   ([57, 61, 62, 66], 35), 'F#m7':  ([57, 61, 64, 66], 42),
    'Bm9':    ([57, 61, 62, 66], 35), 'Dm6':   ([57, 59, 62, 65], 38),
}
INTRO = [['Amaj7'], ['F#m9'], ['Dmaj9'], ['E7sus4', 'E7']]
A = [['Amaj7'], ['C#m7'], ['Dmaj7'], ['Bm7', 'E7'], ['Amaj7'], ['F#m7'], ['Bm9'], ['E7sus4', 'E7']]
B = [['Dmaj7'], ['E7'], ['C#m7'], ['F#m7'], ['Bm7'], ['E7'], ['Amaj7', 'F#m7'], ['Bm7', 'E7']]
A2 = [['Amaj7'], ['C#m7'], ['Dmaj7'], ['Dm6'], ['C#m7'], ['F#m7'], ['Bm7', 'E7sus4'], ['E7']]
FORM = INTRO + A + B + A2          # 28 bars
BARS = len(FORM)
LENGTH = BARS * BAR                # 80.0 s

E4, F4, F_4, G_4, A4, B4, C_5, D5, E5, F5, F_5, G_5, A5 = 64, 65, 66, 68, 69, 71, 73, 74, 76, 77, 78, 80, 81
R = None
# The tune: per bar, (beat, note, beats long); swung off-beats; None is a breath.
TUNE_A = [
    [(0.5, E5, .5), (1, C_5, 1), (2, E5, .5), (2.5, F_5, .5), (3, E5, 1)],
    [(0, C_5, 2), (2, B4, 1), (3, G_4, 1)],
    [(0, A4, .5), (0.5, B4, .5), (1, C_5, 1), (2, F_5, 1.5), (3.5, E5, .5)],
    [(0, D5, 1.5), (1.5, C_5, .5), (2, B4, 2)],
    [(0.5, E5, .5), (1, C_5, 1), (2, E5, .5), (2.5, A5, .5), (3, G_5, 1)],
    [(0, F_5, 1.5), (1.5, E5, .5), (2, C_5, 2)],
    [(0, D5, 1), (1, C_5, .5), (1.5, B4, .5), (2, A4, 1), (3, F_4, 1)],
    [(0, G_4, 1), (1, A4, .5), (1.5, B4, .5)],
]
TUNE_B = [
    [(0, F_5, 1.5), (1.5, E5, .5), (2, F_5, 1), (3, A5, 1)],
    [(0, G_5, 2), (2, F_5, .5), (2.5, E5, .5), (3, D5, 1)],
    [(0, E5, 1.5), (1.5, C_5, .5), (2, E5, 1), (3, G_5, 1)],
    [(0, A5, 2.5), (2.5, G_5, .5), (3, F_5, 1)],
    [(0, F_5, 1), (1, D5, 1), (2, B4, 1), (3, D5, 1)],
    [(0, C_5, 1.5), (1.5, B4, .5), (2, G_4, 2)],
    [(0, A4, 1), (1, C_5, 1), (2, E5, 1), (3, C_5, 1)],
    [(0, B4, 2), (3, E5, .5), (3.5, F_5, .5)],
]
TUNE_A2 = [
    [(0, E5, 1), (1, C_5, 1), (2, E5, .5), (2.5, F_5, .5), (3, E5, 1)],
    [(0, C_5, 2), (2, B4, 1), (3, G_4, 1)],
    [(0, A4, .5), (0.5, B4, .5), (1, C_5, 1), (2, F_5, 2)],
    [(0, F5, 1.5), (1.5, E5, .5), (2, D5, 2)],
    [(0, E5, 1), (1, C_5, 1), (2, B4, 1), (3, C_5, 1)],
    [(0, A4, 3)],
    [(0, D5, 1), (1, C_5, .5), (1.5, B4, .5), (2, A4, 1), (3, B4, 1)],
    [(0, G_4, 2)],
]
TUNE = [[] for _ in INTRO] + TUNE_A + TUNE_B + TUNE_A2


# ---------------------------------------------------------------------------------------------------- the instruments

def env_ar(n, attack, release_at, release, sr=SR):
    """An attack ramp, then 1, then a release from release_at seconds (each a fraction of n samples)."""
    t = np.arange(n) / sr
    e = np.minimum(1.0, t / max(attack, 1e-4))
    rel = np.where(t > release_at, np.exp(-(t - release_at) / max(release, 1e-4)), 1.0)
    return e * rel


def e_piano(freq, gate, vel, detune_cents=0.0):
    """A Rhodes-like tone: FM (ratio 1) with its bell index falling away, a faint tine, a slow decay."""
    tail = 0.45
    n = int((gate + tail) * SR)
    t = np.arange(n) / SR
    f = freq * 2.0 ** (detune_cents / 1200.0)
    index = (1.6 * vel) * np.exp(-t / 0.22) + 0.22
    mod = np.sin(2 * np.pi * f * t)
    tone = np.sin(2 * np.pi * f * t + index * mod)
    tone += 0.05 * vel * np.sin(2 * np.pi * 7.0 * f * t) * np.exp(-t / 0.035)        # the tine's bark, very short
    decay = 1.7 * (220.0 / f) ** 0.3
    return tone * np.exp(-t / decay) * env_ar(n, 0.004, gate, 0.11) * vel


def bass(freq, gate, vel):
    """A round bass: a sine with a little 2nd and 3rd, a soft thump into the note, softly saturated."""
    n = int((gate + 0.12) * SR)
    t = np.arange(n) / SR
    f = freq * (1.0 + 0.015 * np.exp(-t / 0.02))
    ph = 2 * np.pi * np.cumsum(f) / SR
    x = np.sin(ph) + 0.22 * np.sin(2 * ph) + 0.06 * np.sin(3 * ph)
    x = np.tanh(1.3 * x) / np.tanh(1.3)
    return x * np.exp(-t / 1.1) * env_ar(n, 0.008, gate, 0.06) * vel


def vibes(freq, gate, vel):
    """A vibraphone-like bar: the fundamental with the 4x and 10x overtones, each dying faster, a 5 Hz motor tremolo."""
    ring = 0.35
    n = int((gate + ring + 0.6) * SR)
    t = np.arange(n) / SR
    x = (np.sin(2 * np.pi * freq * t) * np.exp(-t / 2.3)
         + 0.22 * np.sin(2 * np.pi * 4.0 * freq * t) * np.exp(-t / 0.45)
         + 0.05 * np.sin(2 * np.pi * 10.0 * freq * t) * np.exp(-t / 0.12))
    motor = 1.0 - 0.16 * (0.5 + 0.5 * np.sin(2 * np.pi * 5.2 * t))
    return x * motor * env_ar(n, 0.003, gate + ring, 0.22) * vel


_HAT_B = signal.butter(2, [5200 / (SR / 2), 10500 / (SR / 2)], btype='band', output='sos')
_SWISH_B = signal.butter(2, [1300 / (SR / 2), 5500 / (SR / 2)], btype='band', output='sos')


def brush_hat(vel):
    n = int(0.16 * SR)
    t = np.arange(n) / SR
    x = signal.sosfilt(_HAT_B, rng.standard_normal(n))
    return x * np.minimum(1.0, t / 0.002) * np.exp(-t / 0.032) * vel


def brush_swish(vel):
    n = int(0.42 * SR)
    t = np.arange(n) / SR
    x = signal.sosfilt(_SWISH_B, rng.standard_normal(n))
    return x * np.minimum(1.0, t / 0.018) * np.exp(-t / 0.11) * vel


# ---------------------------------------------------------------------------------------------------- the mix

TAIL = 4.0
TOTAL = int((LENGTH + TAIL) * SR)


class Bus:
    def __init__(self):
        self.l = np.zeros(TOTAL)
        self.r = np.zeros(TOTAL)

    def add(self, x, t0, pan=0.0, gain=1.0, right=None):
        """Mono x (or x left and right) at t0 seconds, panned (-1 left, 1 right) equal-power."""
        i = int(round(t0 * SR))
        if i >= TOTAL:
            return
        a = (pan + 1.0) * np.pi / 4.0
        gl, gr = np.cos(a) * gain, np.sin(a) * gain
        xr = x if right is None else right
        m = min(len(x), TOTAL - i)
        self.l[i:i + m] += gl * x[:m]
        self.r[i:i + m] += gr * xr[:m]


def chords_and_bass(keys, low):
    for b, cell in enumerate(FORM):
        halves = len(cell)
        for h, name in enumerate(cell):
            voicing, root = V[name]
            start = h * 2.0 if halves == 2 else 0.0
            span = 2.0 if halves == 2 else 4.0
            # the comp: a chord on the downbeat, a lighter push on the swung and-of-2 (a whole bar), or just the one (a half bar)
            hits = [(start, 1.4 if span == 4.0 else 1.6, 1.0)]
            if span == 4.0:
                hits.append((start + 1.5, .9, .62))
                if b % 2 == 1:
                    hits.append((start + 3.5, .4, .45))
            for beat, length, v in hits:
                t0 = at(b, beat)
                for k, note in enumerate(voicing):
                    vel = v * rng.uniform(.88, 1.0) * (0.92 if k == 0 else 1.0)
                    roll = k * 0.012 if beat == start else 0.0          # a hand rolls a chord a hair
                    left = e_piano(midi_hz(note), length * BEAT, vel, -2.5)
                    right = e_piano(midi_hz(note), length * BEAT, vel, +2.5)
                    keys.add(left, humanize(t0 + roll, 4.0), pan=-.12 + .08 * k, gain=.16, right=right)
            # the bass: the root, the fifth on the swung and-of-2, the root on 3, a walking note into the next change
            nxt = FORM[(b + 1) % BARS][0] if h == halves - 1 else cell[h + 1]
            next_root = V[nxt][1]
            if span == 4.0:
                line = [(0.0, root, 1.4, 1.0), (1.5, root + 7, .45, .7), (2.0, root, 1.4, .85),
                        (3.0, next_root + (1 if next_root < root else -1) if next_root != root else root + 7, .9, .7)]
            else:
                line = [(start, root, 1.4, 1.0), (start + 1.5, root + 7 if halves == 1 else root, .45, .65)]
            for beat, note, length, v in line:
                low.add(bass(midi_hz(note), length * BEAT, v * rng.uniform(.9, 1.0)), humanize(at(b, beat), 5.0), gain=.42)


def drums(kit):
    for b in range(BARS):
        for k in range(8):                                   # the swung 8ths on the hat
            beat = k * 0.5
            accent = 1.0 if k in (2, 6) else (.75 if k % 2 == 0 else .55)
            kit.add(brush_hat(accent * rng.uniform(.85, 1.0)), humanize(at(b, beat), 5.0), pan=.28, gain=.075)
        for beat in (1.0, 3.0):                              # the swish on 2 and 4
            kit.add(brush_swish(rng.uniform(.85, 1.0)), humanize(at(b, beat) - 0.012, 4.0), pan=-.18, gain=.07)
    # the brush's slow circles under it all: band-passed noise breathing with the beat (made over the whole length, folded)
    n = TOTAL
    t = np.arange(n) / SR
    sweep = signal.sosfilt(_SWISH_B, rng.standard_normal(n)) * (0.55 + 0.45 * np.sin(np.pi * t / BEAT) ** 2)
    kit.l += .010 * sweep
    kit.r += .010 * np.roll(sweep, 337)


def melody(lead):
    for b, notes in enumerate(TUNE):
        for beat, note, length in notes:
            if note is None:
                continue
            v = rng.uniform(.82, .95) * (1.0 if beat == int(beat) else .9)
            lead.add(vibes(midi_hz(note), length * BEAT, v), humanize(at(b, beat), 7.0), pan=-.22, gain=.30)


def room_ir(seconds=1.45, seed=0):
    """A small room: decorrelated noise falling away (RT60 about 1.4 s), darker as it goes, a 14 ms pre-delay."""
    g = np.random.default_rng(SEED + seed)
    n = int(seconds * SR)
    t = np.arange(n) / SR
    tail = g.standard_normal(n) * np.exp(-6.9 * t / 1.4)
    sos = signal.butter(1, 3800 / (SR / 2), btype='low', output='sos')
    tail = signal.sosfilt(sos, tail)
    pre = int(0.014 * SR)
    ir = np.concatenate([np.zeros(pre), tail])
    return ir / np.sqrt(np.sum(ir ** 2))


def fold(x, length):
    """What rings past the loop's end is added onto its start: the loop then plays on into itself."""
    out = x[:length].copy()
    over = x[length:]
    while len(over):
        m = min(len(over), length)
        out[:m] += over[:m]
        over = over[m:]
    return out


def compress(x, threshold_db=-24.0, ratio=1.5, attack=.015, release=.25):
    """A gentle compressor on the stereo pair (linked), as a level follower and a gain curve."""
    level = np.maximum(np.abs(x[0]), np.abs(x[1]))
    a_a, a_r = np.exp(-1.0 / (attack * SR)), np.exp(-1.0 / (release * SR))
    # a fast follower in blocks of 64 (a gain this smooth needs no more)
    block = 64
    nb = len(level) // block
    peaks = level[:nb * block].reshape(nb, block).max(axis=1)
    env = np.zeros(nb)
    e = 0.0
    ka, kr = a_a ** block, a_r ** block
    for i, p in enumerate(peaks):
        k = ka if p > e else kr
        e = k * e + (1 - k) * p
        env[i] = e
    db = 20 * np.log10(np.maximum(env, 1e-6))
    over = np.maximum(db - threshold_db, 0.0)
    gain_db = -over * (1 - 1 / ratio)
    gain = 10 ** (gain_db / 20)
    gain = np.repeat(gain, block)
    gain = np.concatenate([gain, np.full(len(level) - len(gain), gain[-1] if len(gain) else 1.0)])
    return x * gain


def master(left, right):
    length = int(round(LENGTH * SR))
    L, Rr = fold(left, length), fold(right, length)
    # Three copies end to end, processed, the middle one kept: the filters and the compressor see the loop as it plays.
    x = np.stack([np.tile(L, 3), np.tile(Rr, 3)])
    sos = signal.butter(1, 9000 / (SR / 2), btype='low', output='sos')
    x = np.stack([signal.sosfilt(sos, x[0]), signal.sosfilt(sos, x[1])])
    hp = signal.butter(2, 32 / (SR / 2), btype='high', output='sos')
    x = np.stack([signal.sosfilt(hp, x[0]), signal.sosfilt(hp, x[1])])
    # A light glue, not a squash: the mix set to peak at -6 dBFS first, so the compressor's threshold means what it says
    # (the first cut compressed an unscaled mix and came out at -12 LUFS with no breath in it).
    x = x * (10 ** (-6.0 / 20) / np.max(np.abs(x)))
    x = compress(x)
    x = x[:, length:2 * length]
    peak = np.max(np.abs(x))
    return x * (10 ** (-3.0 / 20) / peak)


def render():
    keys, low, kit, lead = Bus(), Bus(), Bus(), Bus()
    chords_and_bass(keys, low)
    drums(kit)
    melody(lead)
    # the room: each bus sends its share (the bass hardly any), left and right tails decorrelated
    irl, irr = room_ir(seed=1), room_ir(seed=2)
    send_l = .30 * keys.l + .42 * lead.l + .18 * kit.l + .04 * low.l
    send_r = .30 * keys.r + .42 * lead.r + .18 * kit.r + .04 * low.r
    wet_l = signal.fftconvolve(send_l, irl)[:TOTAL]
    wet_r = signal.fftconvolve(send_r, irr)[:TOTAL]
    # the keys a touch darker than the rest (a warm suitcase piano)
    warm = signal.butter(2, 3600 / (SR / 2), btype='low', output='sos')
    dry_l = signal.sosfilt(warm, keys.l) + lead.l + kit.l + low.l
    dry_r = signal.sosfilt(warm, keys.r) + lead.r + kit.r + low.r
    return master(dry_l + .55 * wet_l, dry_r + .55 * wet_r)


def write(out_dir):
    os.makedirs(out_dir, exist_ok=True)
    x = render()
    # TPDF dither to 16 bits
    lsb = 1.0 / 32768.0
    d = (rng.uniform(-.5, .5, x.shape) + rng.uniform(-.5, .5, x.shape)) * lsb
    pcm = np.clip(np.round((x + d) * 32767.0), -32768, 32767).astype(np.int16).T
    wav = os.path.join(out_dir, NAME + '.wav')
    wavfile.write(wav, SR, pcm)
    seconds = pcm.shape[0] / SR
    rms = np.sqrt(np.mean((pcm.astype(np.float64) / 32768.0) ** 2))
    seam = np.max(np.abs(pcm[0].astype(int) - pcm[-1].astype(int)))
    txt = os.path.join(out_dir, NAME + '.txt')
    with open(txt, 'w') as fh:
        fh.write(
            "TitlePlaceholder.wav: the title screen's music, a PLACEHOLDER until Mansoor's own.\n"
            "\n"
            "Synthesized for Fix It Fiasco on 7 Nov 2026 (Round 3, Builder H) by Tools/Audio/make_title_placeholder.py, from\n"
            "nothing but numpy and scipy: no samples, recordings, loops or presets from anywhere. It is ours outright; treat it as\n"
            "CC0 (no rights reserved, no credit needed), to ship or to throw away.\n"
            "\n"
            "What it is: a cozy cafe loop in A major (the key of the cafe's own door bell), 84 BPM, a little swing, 28 bars,\n"
            "%.1f s, a seamless loop: a Rhodes-like electric piano, a round bass, brushes on the hat and the snare, a\n"
            "vibraphone-like tune, a small room. 44.1 kHz, 16-bit, stereo, peak -3 dBFS.\n"
            "\n"
            "To replace it with yours: put your file here under the same name (TitlePlaceholder.wav), or set the scene's Start\n"
            "screen object's TitleScreen > Music to your clip; then Fixit Fidget > Start screen > Start screen 2 - The title's own\n"
            "music (scene, with Undo), and save the scene. The title fades it in with the picture, loops it, and fades it out into\n"
            "the day; Settings' music volume sets how loud.\n" % seconds)
    print('%s: %.2f s, %d Hz, 2 ch, 16-bit, %.1f MB, RMS %.1f dBFS, the seam (last sample to first) %d of 32768' % (
        wav, seconds, SR, os.path.getsize(wav) / 1e6, 20 * np.log10(rms), seam))
    print(txt)
    return wav


if __name__ == '__main__':
    write(sys.argv[1] if len(sys.argv) > 1 else os.path.join(REPO, 'Assets', 'Audio', 'Music'))
