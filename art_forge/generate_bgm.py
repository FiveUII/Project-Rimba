import json
import wave
from pathlib import Path
import numpy as np
from scipy import signal

SR = 44100
OUT_DIR = Path(__file__).resolve().parent.parent / "Project Rimba" / "Assets" / "Project" / "Resources" / "Audio" / "BGM"


def midi_to_hz(midi: float) -> float:
    return 440.0 * (2.0 ** ((midi - 69.0) / 12.0))


def butter_lp(sig: np.ndarray, cutoff_hz: float, order: int = 2) -> np.ndarray:
    nyq = 0.5 * SR
    wn = min(0.95, max(0.004, cutoff_hz / nyq))
    sos = signal.butter(order, wn, btype="low", output="sos")
    return signal.sosfilt(sos, sig, axis=0)


def butter_hp(sig: np.ndarray, cutoff_hz: float, order: int = 2) -> np.ndarray:
    nyq = 0.5 * SR
    wn = min(0.95, max(0.002, cutoff_hz / nyq))
    sos = signal.butter(order, wn, btype="high", output="sos")
    return signal.sosfilt(sos, sig, axis=0)


def butter_bp(sig: np.ndarray, lo_hz: float, hi_hz: float, order: int = 2) -> np.ndarray:
    nyq = 0.5 * SR
    lo = min(0.92, max(0.002, lo_hz / nyq))
    hi = min(0.96, max(lo + 0.01, hi_hz / nyq))
    sos = signal.butter(order, [lo, hi], btype="band", output="sos")
    return signal.sosfilt(sos, sig, axis=0)


def place_circular(buf: np.ndarray, hit_stereo: np.ndarray, start_idx: int, gain: float = 1.0) -> None:
    n = buf.shape[0]
    m = hit_stereo.shape[0]
    s = start_idx % n
    end = s + m
    if end <= n:
        buf[s:end] += hit_stereo * gain
    else:
        first = n - s
        buf[s:n] += hit_stereo[:first] * gain
        buf[0 : m - first] += hit_stereo[first:] * gain


def circular_fx(sig: np.ndarray, step_samples: int, delay_mix: float = 0.28, rev_mix: float = 0.24) -> np.ndarray:
    out = sig.copy()
    if delay_mix > 0.0:
        d1 = int(step_samples * 3)
        d2 = int(step_samples * 6)
        d3 = int(step_samples * 9)
        l_del = np.roll(sig[:, 1], d1) * 0.62 + np.roll(sig[:, 0], d2) * 0.38 + np.roll(sig[:, 1], d3) * 0.20
        r_del = np.roll(sig[:, 0], d1 + 110) * 0.62 + np.roll(sig[:, 1], d2 + 110) * 0.38 + np.roll(sig[:, 0], d3 + 110) * 0.20
        del_st = butter_lp(np.stack([l_del, r_del], axis=1), 5800.0, order=2)
        out += del_st * delay_mix
    if rev_mix > 0.0:
        taps = (1399, 2111, 3187, 4639, 6421, 9137)
        rev = np.zeros_like(sig)
        for k, tap in enumerate(taps):
            g = (0.76 ** k) * 0.32
            rev[:, 0] += np.roll(sig[:, 0], tap) * g + np.roll(sig[:, 1], tap + 337) * (g * 0.45)
            rev[:, 1] += np.roll(sig[:, 1], tap + 193) * g + np.roll(sig[:, 0], tap + 521) * (g * 0.45)
        rev = butter_lp(butter_hp(rev, 190.0, 1), 6800.0, 2)
        out += rev * rev_mix
    return out


# ---------------- Drum & Percussion Builders ----------------

def make_kick(punch: float = 1.0, decay: float = 0.22, f_start: float = 175.0, f_end: float = 46.0) -> np.ndarray:
    n = int(SR * decay)
    t = np.arange(n) / SR
    freq = f_end + (f_start - f_end) * np.exp(-t * 36.0 * punch)
    phase = 2.0 * np.pi * np.cumsum(freq) / SR
    body = np.sin(phase) * np.exp(-t * (11.5 if punch < 1.1 else 13.0))
    click = np.sin(2.0 * np.pi * 1600.0 * t) * np.exp(-t * 140.0) * (0.26 * punch)
    mono = np.tanh((body + click) * (1.35 * punch)) * 0.92
    ramp = min(64, n // 4)
    mono[:ramp] *= np.linspace(0.0, 1.0, ramp)
    return np.stack([mono, mono], axis=1)


def make_snare(rng: np.random.Generator, brightness: float = 1.0, pitch_mul: float = 1.0, heavy: bool = False) -> np.ndarray:
    n = int(SR * (0.26 if heavy else 0.19))
    t = np.arange(n) / SR
    f0 = (165.0 if heavy else 198.0) * pitch_mul
    freq = f0 + 135.0 * np.exp(-t * 44.0)
    phase = 2.0 * np.pi * np.cumsum(freq) / SR
    tone = np.sin(phase) * np.exp(-t * (16.0 if heavy else 22.0)) * (0.72 if heavy else 0.60)
    noise = rng.standard_normal(n)
    noise_bp = butter_bp(noise, 1200.0 * pitch_mul, min(14500.0, 9500.0 * brightness), order=2) * np.exp(-t * (11.5 if heavy else 16.5)) * 0.80
    snap = butter_hp(rng.standard_normal(n), 3200.0, 2) * np.exp(-t * 85.0) * 0.44
    l = np.tanh((tone + noise_bp + snap * 1.05) * (1.55 if heavy else 1.32))
    r = np.tanh((tone + np.roll(noise_bp, 15) + snap * 0.95) * (1.55 if heavy else 1.32))
    return np.stack([l, r], axis=1) * 0.80


def make_rim_tick() -> np.ndarray:
    n = int(SR * 0.06)
    t = np.arange(n) / SR
    sig = (np.sin(2.0 * np.pi * 680.0 * t) + 0.5 * np.sin(2.0 * np.pi * 1420.0 * t)) * np.exp(-t * 95.0)
    return np.stack([sig * 0.85, np.roll(sig, 8) * 1.05], axis=1) * 0.40


def make_hat(rng: np.random.Generator, decay: float = 0.055, open_hat: bool = False, soft: bool = False) -> np.ndarray:
    dur = 0.24 if open_hat else decay
    n = int(SR * dur)
    t = np.arange(n) / SR
    partials = sum(np.sin(2.0 * np.pi * f * t) for f in (3100.0, 4280.0, 5620.0, 7410.0)) * (0.04 if soft else 0.14)
    noise = butter_hp(rng.standard_normal(n), 5400.0 if soft else 6500.0, order=2)
    env = np.exp(-t / (0.095 if open_hat else (0.030 if soft else 0.022)))
    if soft:
        env *= (1.0 - np.exp(-t * 240.0))
    mono = (partials + noise) * env
    return np.stack([mono * 0.92, np.roll(mono, 9) * 1.02], axis=1) * (0.28 if soft else (0.48 if open_hat else 0.40))


def make_crash(rng: np.random.Generator, gong: bool = False) -> np.ndarray:
    n = int(SR * (1.5 if gong else 1.15))
    t = np.arange(n) / SR
    noise = butter_bp(rng.standard_normal(n), 2800.0 if gong else 3800.0, 12500.0, order=2)
    env = (1.0 - np.exp(-t * 140.0)) * np.exp(-t * (2.0 if gong else 2.9))
    sig = noise * env * (0.55 if gong else 1.0)
    if gong:
        sig += (np.sin(2.0 * np.pi * 110.0 * t) * 0.45 + np.sin(2.0 * np.pi * 166.0 * t) * 0.30) * np.exp(-t * 1.8)
    return np.stack([sig, np.roll(sig, 43)], axis=1) * 0.36


def make_clang(rng: np.random.Generator, base_hz: float = 430.0) -> np.ndarray:
    n = int(SR * 0.18)
    t = np.arange(n) / SR
    sig = (
        np.sin(2.0 * np.pi * base_hz * t) * 0.6
        + np.sin(2.0 * np.pi * (base_hz * 1.49) * t) * 0.4
        + np.sin(2.0 * np.pi * (base_hz * 2.68) * t) * 0.25
    ) * np.exp(-t * 18.0)
    transient = butter_bp(rng.standard_normal(n), 1500.0, 5800.0, 2) * np.exp(-t * 80.0) * 0.32
    return np.stack([sig + transient, np.roll(sig, 18) + transient * 0.85], axis=1) * 0.48


# ---------------- Melodic & Harmonic Instruments ----------------

def make_sape_note(freq_hz: float, dur: float = 0.62) -> np.ndarray:
    n = int(SR * dur)
    t = np.arange(n) / SR
    sig = np.zeros(n, dtype=np.float64)
    for h, amp, damp in ((1, 0.72, 3.8), (2, 0.34, 7.0), (3, 0.16, 11.5), (4, 0.08, 17.0)):
        if freq_hz * h < 11000.0:
            sig += np.sin(2.0 * np.pi * (freq_hz * h) * t) * amp * np.exp(-t * damp)
    attack_env = 1.0 - np.exp(-t * 320.0)
    body_tap = np.sin(2.0 * np.pi * 180.0 * t * np.exp(-t * 14.0)) * np.exp(-t * 55.0) * 0.20
    mono = butter_lp(sig * attack_env + body_tap, 4000.0, order=2)
    return np.stack([mono * 1.04, np.roll(mono, 15) * 0.92], axis=1) * 0.64


def make_bell_note(freq_hz: float, dur: float = 0.34) -> np.ndarray:
    n = int(SR * dur)
    t = np.arange(n) / SR
    mod = np.sin(2.0 * np.pi * (freq_hz * 2.0) * t) * (2.1 * np.exp(-t * 13.0))
    car = np.sin(2.0 * np.pi * freq_hz * t + mod)
    shimmer = np.sin(2.0 * np.pi * (freq_hz * 3.0) * t) * np.exp(-t * 22.0) * 0.20
    env = (1.0 - np.exp(-t * 420.0)) * np.exp(-t * 8.0)
    mono = (car + shimmer) * env
    return np.stack([mono * 0.94, np.roll(mono, 11) * 1.03], axis=1) * 0.44


def make_suling_note(freq_hz: float, dur: float, rng: np.random.Generator) -> np.ndarray:
    """Breathy Borneo bamboo flute with expressive vibrato & soft chiff attack."""
    n = int(SR * dur)
    t = np.arange(n) / SR
    vib = 1.0 + 0.008 * np.sin(2.0 * np.pi * 5.2 * t) * np.clip(t * 3.0, 0.0, 1.0)
    phase = 2.0 * np.pi * np.cumsum(freq_hz * vib) / SR
    body = np.sin(phase) * 0.72 + np.sin(2.0 * phase) * 0.16 + np.sin(3.0 * phase) * 0.06
    breath = butter_bp(rng.standard_normal(n), freq_hz * 0.85, min(9000.0, freq_hz * 3.2), order=2) * 0.28
    env = (1.0 - np.exp(-t * 18.0)) * np.exp(-t * (1.8 / max(0.35, dur)))
    env[-min(180, n // 4):] *= np.linspace(1.0, 0.0, min(180, n // 4))
    mono = butter_lp((body + breath) * env, 4600.0, order=2)
    return np.stack([mono * 0.96, np.roll(mono, 21) * 1.02], axis=1) * 0.62


def make_boss_lead_note(freq_hz: float, dur: float, grit: float = 0.8) -> np.ndarray:
    """Sharp Neon White / Machine Girl detuned saw/square boss synth lead."""
    n = int(SR * dur)
    t = np.arange(n) / SR
    w1 = signal.sawtooth(2.0 * np.pi * (freq_hz * 0.996) * t)
    w2 = signal.sawtooth(2.0 * np.pi * (freq_hz * 1.004) * t)
    sq = np.sign(np.sin(2.0 * np.pi * (freq_hz * 0.5) * t)) * 0.32
    raw = butter_lp(w1 * 0.45 + w2 * 0.45 + sq, 5200.0, order=2)
    env = (1.0 - np.exp(-t * 240.0)) * np.exp(-t * (2.8 / max(0.25, dur)))
    env[-min(140, n // 4):] *= np.linspace(1.0, 0.0, min(140, n // 4))
    l = np.tanh(raw * (1.0 + grit)) * env
    r = np.tanh(np.roll(raw, 13) * (1.0 + grit)) * env
    return np.stack([l, r], axis=1) * 0.40


def make_rave_stab(chord_midis: list[int], dur: float = 0.20) -> np.ndarray:
    n = int(SR * dur)
    t = np.arange(n) / SR
    l = np.zeros(n, dtype=np.float64)
    r = np.zeros(n, dtype=np.float64)
    for m in chord_midis:
        f = midi_to_hz(m)
        l += signal.sawtooth(2.0 * np.pi * (f * 0.995) * t) * 0.4 + np.sin(2.0 * np.pi * f * t) * 0.5
        r += signal.sawtooth(2.0 * np.pi * (f * 1.005) * t) * 0.4 + np.sin(2.0 * np.pi * f * t) * 0.5
    env = (1.0 - np.exp(-t * 360.0)) * np.exp(-t * 14.0)
    st = butter_lp(butter_hp(np.stack([l, r], axis=1), 260.0, 1), 4800.0, 2) * env[:, None]
    return st * (0.28 / max(1, len(chord_midis) ** 0.5))


def synth_pad_track(total_samples: int, chords: list[list[int]], step_samples: int, cutoff_base: float, rhodes: bool = False) -> np.ndarray:
    out = np.zeros((total_samples, 2), dtype=np.float64)
    steps_per_chord = 256 // len(chords)
    chord_len = steps_per_chord * step_samples
    fade = min(int(SR * 0.10), chord_len // 4)
    env = np.ones(chord_len, dtype=np.float64)
    env[:fade] = np.linspace(0.0, 1.0, fade)
    env[-fade:] = np.linspace(1.0, 0.0, fade)
    t = np.arange(chord_len) / SR

    for idx, midis in enumerate(chords):
        block = np.zeros((chord_len, 2), dtype=np.float64)
        for m in midis:
            f = midi_to_hz(m)
            for dl, dr in ((0.9965, 1.0035), (0.9985, 1.0015)):
                if rhodes:
                    # Warm electric Rhodes bell + sine body
                    bell = np.exp(-t * 6.0) * 0.35
                    wl = np.sin(2.0 * np.pi * f * dl * t) + np.sin(2.0 * np.pi * f * 3.0 * dl * t) * bell
                    wr = np.sin(2.0 * np.pi * f * dr * t) + np.sin(2.0 * np.pi * f * 3.0 * dr * t) * bell
                else:
                    wl = np.sin(2.0 * np.pi * f * dl * t) * 0.65 + np.sin(4.0 * np.pi * f * dl * t) * 0.25 + np.sin(6.0 * np.pi * f * dl * t) * 0.12
                    wr = np.sin(2.0 * np.pi * f * dr * t) * 0.65 + np.sin(4.0 * np.pi * f * dr * t) * 0.25 + np.sin(6.0 * np.pi * f * dr * t) * 0.12
                block[:, 0] += wl
                block[:, 1] += wr
        block *= env[:, None] * (0.14 / max(1, len(midis) ** 0.5))
        place_circular(out, block, idx * chord_len, 1.0)

    lfo = 0.5 + 0.5 * np.sin(2.0 * np.pi * np.arange(total_samples) / (total_samples / 4.0))
    lo = butter_lp(out, cutoff_base * 0.72, 2)
    hi = butter_lp(out, cutoff_base * 1.45, 2)
    return butter_hp(lo * (1.0 - lfo[:, None]) + hi * lfo[:, None], 160.0, 1)


def synth_bass_track(total_samples: int, step_samples: int, notes: list[tuple[int, int, int]], mode: str = "sub", drive: float = 1.2) -> np.ndarray:
    out = np.zeros((total_samples, 2), dtype=np.float64)
    for step_idx, midi, dur_steps in notes:
        n = max(64, dur_steps * step_samples)
        t = np.arange(n) / SR
        f = midi_to_hz(midi)
        env = (1.0 - np.exp(-t * 280.0)) * np.exp(-t * (1.8 if dur_steps >= 6 else 4.8))
        env[-min(160, n // 4):] *= np.linspace(1.0, 0.0, min(160, n // 4))
        sub = np.sin(2.0 * np.pi * f * t) * 0.78

        if mode == "reese":
            ml = np.tanh((signal.sawtooth(2.0 * np.pi * (f * 0.993) * t) + 0.5 * signal.sawtooth(2.0 * np.pi * (f * 2.004) * t)) * drive)
            mr = np.tanh((signal.sawtooth(2.0 * np.pi * (f * 1.007) * t) + 0.5 * signal.sawtooth(2.0 * np.pi * (f * 1.996) * t)) * drive)
            mid = butter_lp(np.stack([ml, mr], axis=1), 1350.0, 2) * 0.45
        elif mode == "acid":
            cutoff = 450.0 + 1800.0 * np.exp(-t * 14.0)
            saw = signal.sawtooth(2.0 * np.pi * f * t)
            mid_mono = butter_lp(np.tanh(saw * drive), float(cutoff[0]), 2) * 0.52
            mid = np.stack([mid_mono, mid_mono * 0.95], axis=1)
        elif mode == "fm":
            fm = np.sin(2.0 * np.pi * (f * 2.0) * t + np.sin(2.0 * np.pi * f * t) * 1.4) * np.exp(-t * 7.5)
            mid_mono = butter_lp(np.tanh(fm * drive), 1950.0, 2) * 0.38
            mid = np.stack([mid_mono, mid_mono * 0.96], axis=1)
        else:
            mid = np.zeros((n, 2), dtype=np.float64)

        place_circular(out, (np.stack([sub, sub], axis=1) + mid) * env[:, None] * 0.62, step_idx * step_samples, 1.0)
    return out


def finalize_and_write(filename: str, mix: np.ndarray, total_samples: int, bpm: float) -> dict:
    mix = butter_hp(np.concatenate([mix, mix], axis=0), 24.0, order=1)[total_samples:]
    seam = 96
    ramp_in = np.linspace(0.0, 1.0, seam)[:, None]
    mix[:seam] *= ramp_in
    mix[-seam:] *= (1.0 - ramp_in)
    mix = np.tanh(mix * 1.15)
    peak = float(np.max(np.abs(mix)))
    if peak > 1e-6:
        mix = mix * (0.84 / peak)

    OUT_DIR.mkdir(parents=True, exist_ok=True)
    out_path = OUT_DIR / filename
    pcm = np.clip(np.round(mix * 32767.0), -32768, 32767).astype("<i2")
    with wave.open(str(out_path), "wb") as wf:
        wf.setnchannels(2)
        wf.setsampwidth(2)
        wf.setframerate(SR)
        wf.writeframes(pcm.tobytes())

    return {
        "file": str(out_path),
        "bpm": bpm,
        "duration_sec": round(total_samples / SR, 3),
        "samples": total_samples,
        "channels": 2,
        "sr": SR,
        "peak": round(float(np.max(np.abs(mix))), 4),
        "rms": round(float(np.sqrt(np.mean(mix ** 2))), 4),
        "boundary_delta": round(float(np.max(np.abs(mix[-1] - mix[0]))), 6),
    }


def make_grid(bpm: float) -> tuple[int, int]:
    step_samples = int(round(SR * 60.0 / bpm / 4.0))
    return step_samples, 256 * step_samples


# ---------------- Track 1: Lobby (118 BPM Downtempo Liquid Ambient + Solo Sape) ----------------

def gen_lobby() -> dict:
    rng = np.random.default_rng(101)
    bpm = 118.0
    step, total = make_grid(bpm)
    chords = [[50, 53, 57, 60, 64], [46, 50, 53, 57, 60], [43, 46, 50, 53, 57], [45, 50, 52, 55, 57]]
    pad = synth_pad_track(total, chords, step, cutoff_base=1450.0, rhodes=True)

    # Sparse gentle downtempo pulse (soft kick + delicate rim + quiet brushed shaker)
    drums = np.zeros((total, 2), dtype=np.float64)
    kick = make_kick(punch=0.72, decay=0.26, f_start=110.0, f_end=46.0)
    rim = make_rim_tick()
    shaker = make_hat(rng, open_hat=False, soft=True)
    for bar in range(16):
        b = bar * 16
        place_circular(drums, kick, b * step, 0.78)
        place_circular(drums, kick, (b + 10) * step, 0.58)
        place_circular(drums, rim, (b + 8) * step, 0.55)
        for hs in (2, 6, 10, 14):
            place_circular(drums, shaker, (b + hs) * step, 0.42 if hs % 4 == 2 else 0.25)

    # Warm long sub bass notes aligned to chord roots
    bass_notes = [(0, 38, 12), (12, 41, 4), (32, 38, 12), (44, 43, 4),
                  (64, 34, 12), (76, 38, 4), (96, 34, 12), (108, 36, 4),
                  (128, 31, 12), (140, 34, 4), (160, 31, 12), (172, 38, 4),
                  (192, 33, 12), (204, 38, 4), (224, 33, 12), (240, 40, 14)]
    bass = synth_bass_track(total, step, bass_notes, mode="sub", drive=1.0)

    # Composed 8-bar lyrical Borneo Sape Dayak melody (A bars 0..7, A' octave lift bars 8..15)
    mel = np.zeros((total, 2), dtype=np.float64)
    phrase = [
        (0, 62, 0.85), (6, 65, 0.70), (10, 69, 0.82), (14, 67, 0.65),
        (16, 65, 0.80), (22, 64, 0.72), (26, 62, 0.78),
        (32, 69, 0.88), (38, 72, 0.76), (42, 69, 0.80), (46, 67, 0.68),
        (48, 65, 0.76), (54, 62, 0.70), (58, 60, 0.72),
        (64, 58, 0.84), (70, 62, 0.72), (74, 65, 0.80), (78, 67, 0.68),
        (80, 69, 0.84), (86, 67, 0.72), (90, 65, 0.78),
        (96, 67, 0.82), (102, 65, 0.72), (106, 64, 0.78), (112, 62, 0.85), (120, 64, 0.68),
    ]
    for s_idx, midi, g in phrase:
        place_circular(mel, make_sape_note(midi_to_hz(midi), 0.78), s_idx * step, g)
        place_circular(mel, make_sape_note(midi_to_hz(midi), 0.78), (128 + s_idx) * step, g)
        if s_idx % 16 == 0:
            place_circular(mel, make_bell_note(midi_to_hz(midi + 12), 0.45), (128 + s_idx) * step, g * 0.45)

    mel = circular_fx(mel, step, delay_mix=0.38, rev_mix=0.40)
    pad = circular_fx(pad, step, delay_mix=0.0, rev_mix=0.30)
    mix = drums * 0.46 + bass * 0.72 + pad * 0.82 + mel * 0.70
    return finalize_and_write("bgm_lobby.wav", mix, total, bpm)


# ---------------- Track 2: Stage 1-1 (164 BPM Bright Neon White Euphoric Jungle) ----------------

def gen_stage1_1() -> dict:
    rng = np.random.default_rng(202)
    bpm = 164.0
    step, total = make_grid(bpm)
    chords = [[41, 48, 52, 57, 60], [40, 47, 50, 55, 59], [38, 45, 48, 52, 57], [36, 43, 47, 50, 55]]
    pad = synth_pad_track(total, chords, step, cutoff_base=2800.0, rhodes=False)

    # Crisp bouncy 2-step Liquid Jungle drums + duck mask
    drums = np.zeros((total, 2), dtype=np.float64)
    duck = np.ones(total, dtype=np.float64)
    kick = make_kick(punch=0.95, decay=0.19, f_start=170.0, f_end=50.0)
    snare = make_snare(rng, brightness=1.15, pitch_mul=1.10)
    snare_hi = make_snare(rng, brightness=1.30, pitch_mul=1.32)
    hat_c = make_hat(rng, open_hat=False)
    hat_o = make_hat(rng, open_hat=True)
    crash = make_crash(rng)
    place_circular(drums, crash, 0, 0.80)
    duck_shape = 1.0 - 0.50 * np.exp(-np.arange(int(SR * 0.08)) / (SR * 0.028))

    for bar in range(16):
        b = bar * 16
        for ks in (0, 2, 10):
            idx = (b + ks) * step
            place_circular(drums, kick, idx, 0.92)
            end = min(total, idx + len(duck_shape))
            duck[idx:end] = np.minimum(duck[idx:end], duck_shape[: end - idx])
        place_circular(drums, snare, (b + 4) * step, 0.88)
        place_circular(drums, snare, (b + 12) * step, 0.88)
        for gs, gg in ((7, 0.30), (9, 0.34), (15, 0.38)):
            place_circular(drums, snare_hi, (b + gs) * step, gg)
        for hs in range(16):
            if hs == 14:
                place_circular(drums, hat_o, (b + hs) * step, 0.65)
            else:
                place_circular(drums, hat_c, (b + hs) * step, 0.78 if hs % 2 == 0 else 0.42)
        if bar % 4 == 3:
            place_circular(drums, snare_hi, (b + 14) * step + step // 2, 0.50)

    pad *= duck[:, None]

    # Bouncy uplifting bassline (octave hops)
    bass_notes = []
    for c_idx, ch in enumerate(chords):
        r = ch[0] - 12
        for bar_off in range(0, 64, 16):
            s0 = c_idx * 64 + bar_off
            for off, d, dur in ((0, 0, 4), (4, 12, 2), (6, 7, 4), (10, 0, 4), (14, 12, 2)):
                bass_notes.append((s0 + off, r + d, dur))
    bass = synth_bass_track(total, step, bass_notes, mode="fm", drive=1.1)

    # Composed 16-bar bright A + B melody (Glassy Bells + Sape Harmony)
    mel = np.zeros((total, 2), dtype=np.float64)
    # 4-bar chord roots: F(65), E(64), D(62), C(60)
    a_mel = [
        (0, 72, 0.9), (4, 77, 0.85), (8, 76, 0.8), (12, 72, 0.75), (16, 74, 0.9), (24, 72, 0.8),
        (32, 71, 0.9), (36, 76, 0.85), (40, 74, 0.8), (44, 71, 0.75), (48, 72, 0.9), (56, 69, 0.8),
        (64, 69, 0.9), (68, 74, 0.85), (72, 72, 0.8), (76, 69, 0.75), (80, 71, 0.9), (88, 67, 0.8),
        (96, 67, 0.9), (100, 72, 0.85), (104, 74, 0.85), (108, 76, 0.85), (112, 79, 0.95), (120, 76, 0.85),
    ]
    b_mel = [
        (0, 81, 0.95), (4, 79, 0.85), (6, 77, 0.80), (10, 76, 0.85), (14, 72, 0.75),
        (16, 77, 0.9), (20, 76, 0.85), (24, 72, 0.85),
        (32, 79, 0.95), (36, 76, 0.85), (38, 74, 0.80), (42, 71, 0.85), (48, 74, 0.9), (56, 76, 0.85),
        (64, 77, 0.95), (68, 74, 0.85), (72, 72, 0.85), (76, 74, 0.80), (80, 76, 0.90), (88, 77, 0.85),
        (96, 79, 0.95), (102, 76, 0.85), (108, 72, 0.85), (114, 74, 0.85), (120, 76, 0.85),
    ]
    for s_idx, m, g in a_mel:
        place_circular(mel, make_bell_note(midi_to_hz(m), 0.36), s_idx * step, g)
        place_circular(mel, make_sape_note(midi_to_hz(m - 12), 0.50), s_idx * step, g * 0.78)
    for s_idx, m, g in b_mel:
        place_circular(mel, make_bell_note(midi_to_hz(m), 0.38), (128 + s_idx) * step, g)
        place_circular(mel, make_sape_note(midi_to_hz(m - 12), 0.50), (128 + s_idx) * step, g * 0.82)

    mel = circular_fx(mel, step, delay_mix=0.34, rev_mix=0.26)
    pad = circular_fx(pad, step, delay_mix=0.0, rev_mix=0.22)
    mix = drums * 0.70 + bass * 0.78 + pad * 0.64 + mel * 0.68
    return finalize_and_write("bgm_stage1_1.wav", mix, total, bpm)


# ---------------- Track 3: Stage 1-2 (140 BPM Dark Halftime Stomp -> Tech-Jungle + Suling) ----------------

def gen_stage1_2() -> dict:
    rng = np.random.default_rng(303)
    bpm = 140.0
    step, total = make_grid(bpm)
    # C# Phrygian ominous progressions: C#m -> Dmaj7 -> Bm -> G#sus4
    chords = [[37, 44, 49, 52], [38, 45, 49, 54], [35, 42, 47, 50], [44, 49, 51, 56]]
    pad = synth_pad_track(total, chords, step, cutoff_base=1650.0, rhodes=False)

    drums = np.zeros((total, 2), dtype=np.float64)
    duck = np.ones(total, dtype=np.float64)
    kick = make_kick(punch=1.22, decay=0.25, f_start=150.0, f_end=42.0)
    snare_heavy = make_snare(rng, brightness=0.88, pitch_mul=0.84, heavy=True)
    snare_tight = make_snare(rng, brightness=1.18, pitch_mul=1.18)
    hat_c = make_hat(rng, open_hat=False)
    clang = make_clang(rng, base_hz=390.0)
    crash = make_crash(rng, gong=True)
    place_circular(drums, crash, 0, 0.85)
    place_circular(drums, crash, 128 * step, 0.85)
    duck_shape = 1.0 - 0.58 * np.exp(-np.arange(int(SR * 0.10)) / (SR * 0.036))

    for bar in range(16):
        b = bar * 16
        if bar < 8:
            # Part A (Bars 1-8): Heavy ominous Halftime Industrial Stomp (Kick on 0,3,6; Huge Snare on 8!)
            for ks in (0, 3, 14 if bar % 2 == 1 else 6):
                idx = (b + ks) * step
                place_circular(drums, kick, idx, 1.0)
                end = min(total, idx + len(duck_shape))
                duck[idx:end] = np.minimum(duck[idx:end], duck_shape[: end - idx])
            place_circular(drums, snare_heavy, (b + 8) * step, 1.0)
            place_circular(drums, clang, (b + 4) * step, 0.62)
            place_circular(drums, clang, (b + 12) * step, 0.52)
            for hs in range(0, 16, 2):
                place_circular(drums, hat_c, (b + hs) * step, 0.55)
        else:
            # Part B (Bars 9-16): Menacing Tech-Jungle Drop!
            for ks in (0, 2, 10):
                idx = (b + ks) * step
                place_circular(drums, kick, idx, 0.96)
                end = min(total, idx + len(duck_shape))
                duck[idx:end] = np.minimum(duck[idx:end], duck_shape[: end - idx])
            place_circular(drums, snare_heavy, (b + 4) * step, 0.92)
            place_circular(drums, snare_heavy, (b + 12) * step, 0.92)
            for hs in range(16):
                place_circular(drums, hat_c, (b + hs) * step, 0.78 if hs % 2 == 0 else 0.45)
            if bar % 2 == 1:
                place_circular(drums, clang, (b + 6) * step, 0.58)
            if bar in (11, 15):
                for r in range(6):
                    place_circular(drums, snare_tight, (b + 12) * step + r * (step // 2), 0.55 + 0.07 * r)

    pad *= duck[:, None]

    # Long growling Reese bass drones (completely different feel from Stage 1-1 bouncy bass!)
    bass_notes = [
        (0, 37, 28), (28, 38, 4), (32, 37, 28), (60, 40, 4),
        (64, 38, 28), (92, 37, 4), (96, 38, 28), (124, 41, 4),
        (128, 35, 24), (152, 37, 8), (160, 35, 24), (184, 38, 8),
        (192, 32, 24), (216, 38, 8), (224, 37, 16), (240, 38, 14),
    ]
    bass = synth_bass_track(total, step, bass_notes, mode="reese", drive=1.75)

    # Haunting Bamboo Suling Flute lead over dark scorched peatlands (long vibrato notes!)
    mel = np.zeros((total, 2), dtype=np.float64)
    suling_notes = [
        (0, 73, 1.35), (18, 74, 0.90), (28, 76, 0.70), (36, 73, 1.45),
        (64, 74, 1.35), (82, 76, 0.85), (92, 73, 0.85), (104, 71, 1.25),
        (128, 76, 1.10), (144, 74, 0.85), (156, 73, 0.90), (170, 71, 1.20),
        (192, 74, 1.05), (208, 73, 0.85), (220, 71, 0.95), (236, 68, 1.15),
    ]
    for s_idx, m, dur in suling_notes:
        place_circular(mel, make_suling_note(midi_to_hz(m), dur, rng), s_idx * step, 0.88)

    mel = circular_fx(mel, step, delay_mix=0.35, rev_mix=0.36)
    pad = circular_fx(pad, step, delay_mix=0.0, rev_mix=0.25)
    mix = drums * 0.76 + bass * 0.84 + pad * 0.56 + mel * 0.76
    return finalize_and_write("bgm_stage1_2.wav", mix, total, bpm)


# ---------------- Track 4: Stage 1-3 Escape Chase (178 BPM Hyper Breakcore + Rave Stabs) ----------------

def gen_stage1_3_chase() -> dict:
    rng = np.random.default_rng(404)
    bpm = 178.0
    step, total = make_grid(bpm)
    chords = [[40, 47, 52, 55], [36, 43, 48, 52], [38, 45, 50, 55], [35, 42, 47, 50]]
    pad = synth_pad_track(total, chords, step, cutoff_base=2900.0, rhodes=False)

    drums = np.zeros((total, 2), dtype=np.float64)
    duck = np.ones(total, dtype=np.float64)
    kick = make_kick(punch=1.18, decay=0.17, f_start=185.0, f_end=48.0)
    snare = make_snare(rng, brightness=1.25, pitch_mul=1.12)
    snare_chop = make_snare(rng, brightness=1.40, pitch_mul=1.55)
    hat_c = make_hat(rng, open_hat=False)
    crash = make_crash(rng)
    place_circular(drums, crash, 0, 0.88)
    place_circular(drums, crash, 128 * step, 0.84)
    duck_shape = 1.0 - 0.55 * np.exp(-np.arange(int(SR * 0.08)) / (SR * 0.025))

    for bar in range(16):
        b = bar * 16
        k_steps = (0, 2, 10, 14) if bar % 2 == 1 else (0, 2, 10)
        for ks in k_steps:
            idx = (b + ks) * step
            place_circular(drums, kick, idx, 0.98)
            end = min(total, idx + len(duck_shape))
            duck[idx:end] = np.minimum(duck[idx:end], duck_shape[: end - idx])
        place_circular(drums, snare, (b + 4) * step, 0.94)
        place_circular(drums, snare, (b + 12) * step, 0.94)
        for hs in range(16):
            place_circular(drums, hat_c, (b + hs) * step, 0.85 if hs % 2 == 0 else 0.50)
        if bar % 2 == 1:
            sub = max(256, step // 2)
            for r in range(8):
                place_circular(drums, snare_chop if r >= 4 else snare, (b + 12) * step + r * sub, 0.50 + 0.07 * r)

    pad *= duck[:, None]

    # Driving 16th-note Acid Bass + Rave Stabs
    bass_notes = []
    stabs = np.zeros((total, 2), dtype=np.float64)
    for c_idx, ch in enumerate(chords):
        r = ch[0] - 12
        stab_hit = make_rave_stab([n + 12 for n in ch], dur=0.18)
        for bar_off in range(0, 64, 16):
            s0 = c_idx * 64 + bar_off
            for off in range(0, 16, 2):
                bass_notes.append((s0 + off, r + (12 if off % 4 == 2 else 0), 2))
            for st_off in (0, 3, 6, 11):
                place_circular(stabs, stab_hit, (s0 + st_off) * step, 0.82)
    bass = synth_bass_track(total, step, bass_notes, mode="acid", drive=1.7)

    mel = np.zeros((total, 2), dtype=np.float64)
    chase_arp = [0, 3, 7, 10, 12, 10, 7, 3]
    for bar in range(16):
        ch = chords[bar // 4]
        root_m = ch[0] + 24
        for step_off in range(0, 16, 2):
            m = root_m + chase_arp[(step_off // 2) % len(chase_arp)]
            place_circular(mel, make_boss_lead_note(midi_to_hz(m), 0.14, grit=0.55), (bar * 16 + step_off) * step, 0.60)
        if bar % 2 == 0:
            place_circular(mel, make_sape_note(midi_to_hz(root_m - 12), 0.35), bar * 16 * step, 0.80)

    mel = circular_fx(mel, step, delay_mix=0.28, rev_mix=0.20)
    mix = drums * 0.82 + bass * 0.84 + stabs * 0.66 + pad * 0.48 + mel * 0.62
    return finalize_and_write("bgm_stage1_3_chase.wav", mix, total, bpm)


# ---------------- Track 5: Stage 1-3 Boss (184 BPM Executioner Boss Breakcore + Sharp Lead) ----------------

def gen_stage1_3_boss() -> dict:
    rng = np.random.default_rng(505)
    bpm = 184.0
    step, total = make_grid(bpm)
    # Dramatic Boss F# Harmonic Minor: F#m -> Dmaj7 -> Bm -> C#7
    chords = [[42, 49, 54, 57], [38, 45, 50, 54], [35, 42, 47, 50], [37, 44, 49, 53]]
    pad = synth_pad_track(total, chords, step, cutoff_base=3300.0, rhodes=False)

    drums = np.zeros((total, 2), dtype=np.float64)
    duck = np.ones(total, dtype=np.float64)
    kick = make_kick(punch=1.28, decay=0.18, f_start=190.0, f_end=46.0)
    snare = make_snare(rng, brightness=1.35, pitch_mul=1.08, heavy=True)
    snare_chop = make_snare(rng, brightness=1.45, pitch_mul=1.62)
    hat_c = make_hat(rng, open_hat=False)
    gong = make_crash(rng, gong=True)
    place_circular(drums, gong, 0, 1.0)
    place_circular(drums, gong, 128 * step, 0.95)
    duck_shape = 1.0 - 0.60 * np.exp(-np.arange(int(SR * 0.08)) / (SR * 0.024))

    for bar in range(16):
        b = bar * 16
        k_steps = (0, 2, 6, 10, 13) if bar % 4 == 3 else (0, 2, 10)
        for ks in k_steps:
            idx = (b + ks) * step
            place_circular(drums, kick, idx, 1.0)
            end = min(total, idx + len(duck_shape))
            duck[idx:end] = np.minimum(duck[idx:end], duck_shape[: end - idx])
        place_circular(drums, snare, (b + 4) * step, 0.98)
        if bar % 2 == 0:
            place_circular(drums, snare, (b + 12) * step, 0.98)
        else:
            sub = max(220, step // 2)
            for r in range(8):
                place_circular(drums, snare_chop if r % 2 == 1 else snare, (b + 12) * step + r * sub, 0.55 + 0.06 * r)
        for hs in range(16):
            place_circular(drums, hat_c, (b + hs) * step, 0.88 if hs % 2 == 0 else 0.52)

    pad *= duck[:, None]

    # Heavy distorted FM sub-bass
    bass_notes = []
    for c_idx, ch in enumerate(chords):
        r = ch[0] - 12
        for bar_off in range(0, 64, 16):
            s0 = c_idx * 64 + bar_off
            for off, d, dur in ((0, 0, 2), (2, 0, 2), (4, 12, 2), (6, 7, 2), (8, 0, 2), (10, 12, 2), (12, 8, 2), (14, 7, 2)):
                bass_notes.append((s0 + off, r + d, dur))
    bass = synth_bass_track(total, step, bass_notes, mode="fm", drive=2.0)

    # Composed 16-bar Heroic & Aggressive Boss Synth Lead (A bars 0-7 + B climactic lift bars 8-15)
    mel = np.zeros((total, 2), dtype=np.float64)
    lead_a = [
        (0, 78, 0.35), (6, 81, 0.25), (10, 80, 0.25), (14, 78, 0.25),
        (18, 77, 0.32), (24, 78, 0.30), (30, 81, 0.22),
        (32, 85, 0.35), (38, 83, 0.25), (42, 81, 0.25), (46, 78, 0.30),
        (52, 80, 0.35), (58, 78, 0.25),
        (64, 78, 0.35), (70, 83, 0.25), (74, 81, 0.25), (78, 78, 0.25),
        (82, 74, 0.32), (88, 78, 0.30),
        (96, 80, 0.35), (102, 77, 0.28), (108, 73, 0.30), (114, 77, 0.28), (120, 80, 0.32),
    ]
    lead_b = [
        (0, 85, 0.32), (4, 86, 0.22), (8, 85, 0.24), (12, 81, 0.26), (16, 83, 0.32), (22, 81, 0.26), (26, 78, 0.28),
        (32, 86, 0.34), (36, 85, 0.22), (40, 83, 0.24), (44, 81, 0.26), (48, 85, 0.34), (56, 81, 0.28),
        (64, 83, 0.34), (68, 81, 0.22), (72, 78, 0.28), (78, 81, 0.26), (84, 83, 0.32),
        (96, 85, 0.35), (102, 83, 0.25), (108, 80, 0.28), (114, 77, 0.28), (120, 85, 0.34),
    ]
    for s_idx, m, dur in lead_a:
        place_circular(mel, make_boss_lead_note(midi_to_hz(m), dur, grit=0.90), s_idx * step, 0.90)
        place_circular(mel, make_sape_note(midi_to_hz(m - 12), 0.38), s_idx * step, 0.65)
    for s_idx, m, dur in lead_b:
        place_circular(mel, make_boss_lead_note(midi_to_hz(m), dur, grit=1.05), (128 + s_idx) * step, 0.95)
        place_circular(mel, make_sape_note(midi_to_hz(m - 12), 0.38), (128 + s_idx) * step, 0.70)

    mel = circular_fx(mel, step, delay_mix=0.30, rev_mix=0.22)
    mix = drums * 0.84 + bass * 0.86 + pad * 0.52 + mel * 0.72
    return finalize_and_write("bgm_stage1_3_boss.wav", mix, total, bpm)


def main() -> None:
    report = [
        gen_lobby(),
        gen_stage1_1(),
        gen_stage1_2(),
        gen_stage1_3_chase(),
        gen_stage1_3_boss(),
    ]
    print(json.dumps(report, indent=2))


if __name__ == "__main__":
    main()
