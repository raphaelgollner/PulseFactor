# Gera os efeitos sonoros do PulseFactor por sintese (numpy), sem depender de nenhum arquivo externo.
# Uso: python Docs/Audio/make_sfx.py   -> grava os .wav em Assets/_Project/Audio/Resources/Sfx
# Os loops sao construidos no dominio da frequencia (ruido periodico) e com tons de periodo inteiro,
# entao emendam sem estalo.
import os
import wave
import numpy as np

SR = 44100
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Assets", "_Project", "Audio", "Resources", "Sfx")
rng = np.random.default_rng(7)


def t(seconds):
    return np.arange(int(SR * seconds)) / SR


def save(name, x, peak=0.9):
    x = np.asarray(x, dtype=np.float64)
    m = np.max(np.abs(x))
    if m > 0:
        x = x / m * peak
    data = (x * 32767).astype("<i2")
    os.makedirs(OUT, exist_ok=True)
    with wave.open(os.path.join(OUT, name + ".wav"), "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes(data.tobytes())
    print(f"{name}.wav  {len(x) / SR:.2f}s")


def noise(seconds, lo, hi, slope=0.0):
    """Ruido filtrado entre lo e hi Hz (periodico: serve para loop). slope < 0 escurece."""
    n = int(SR * seconds)
    spec = np.fft.rfft(rng.standard_normal(n))
    f = np.fft.rfftfreq(n, 1 / SR)
    gain = 1 / (1 + (lo / np.maximum(f, 1e-3)) ** 6) / (1 + (f / hi) ** 6)
    if slope:
        gain *= np.maximum(f, 20.0) ** slope
    return np.fft.irfft(spec * gain, n)


def env(seconds, attack, decay_rate):
    x = t(seconds)
    return np.minimum(1, x / max(attack, 1e-4)) * np.exp(-x * decay_rate)


def sweep(seconds, f0, f1, shape="sin", curve=1.0):
    x = t(seconds)
    k = (x / seconds) ** curve
    freq = f0 * (f1 / f0) ** k
    phase = 2 * np.pi * np.cumsum(freq) / SR
    if shape == "saw":
        return 2 * ((phase / (2 * np.pi)) % 1) - 1
    if shape == "square":
        return np.sign(np.sin(phase))
    return np.sin(phase)


def tone(seconds, freq, shape="sin"):
    return sweep(seconds, freq, freq, shape)


def loop_tone(seconds, freq):
    """Seno com numero inteiro de ciclos no trecho (emenda perfeita)."""
    cycles = max(1, round(freq * seconds))
    return np.sin(2 * np.pi * cycles * t(seconds) / seconds)


def fade(x, a=0.004, r=0.01):
    n_a, n_r = int(SR * a), int(SR * r)
    x = x.copy()
    x[:n_a] *= np.linspace(0, 1, n_a)
    x[-n_r:] *= np.linspace(1, 0, n_r)
    return x


def mix(*parts):
    """Soma sinais de tamanhos diferentes (completa com silencio)."""
    out = np.zeros(max(len(p) for p in parts))
    for p in parts:
        out[: len(p)] += p
    return out


# ---------- Interface ----------

def ui():
    save("ui_hover", fade(tone(0.03, 2400) * env(0.03, 0.002, 120), 0.001, 0.008), 0.35)
    save("ui_tab", fade(sweep(0.06, 1300, 1700) * env(0.06, 0.003, 60)), 0.5)
    click = sweep(0.09, 900, 1500) * env(0.09, 0.003, 45) + 0.3 * tone(0.09, 3000) * env(0.09, 0.001, 140)
    save("ui_click", fade(click), 0.6)
    opened = sweep(0.22, 320, 980, curve=0.6) * env(0.22, 0.03, 9) + 0.5 * noise(0.22, 1500, 7000) * env(0.22, 0.05, 14)
    save("ui_open", fade(opened), 0.55)
    closed = sweep(0.18, 900, 300, curve=0.7) * env(0.18, 0.01, 14) + 0.4 * noise(0.18, 1200, 6000) * env(0.18, 0.01, 22)
    save("ui_close", fade(closed), 0.5)
    buzz = tone(0.09, 196, "square") * 0.6 + tone(0.09, 147, "saw") * 0.4
    gap = np.zeros(int(SR * 0.05))
    save("ui_error", fade(np.concatenate([buzz * env(0.09, 0.004, 10), gap, buzz * env(0.09, 0.004, 14)])), 0.45)
    a = tone(0.35, 1318.5) * env(0.35, 0.004, 9)
    b = np.concatenate([np.zeros(int(SR * 0.08)), tone(0.27, 1760) * env(0.27, 0.004, 9)])
    save("ui_buy", fade(mix(a, b, 0.25 * (tone(0.35, 2637) * env(0.35, 0.004, 14)))), 0.55)
    ping = tone(0.4, 1046.5) * env(0.4, 0.004, 10) + 0.4 * tone(0.4, 1568) * env(0.4, 0.004, 13)
    save("ui_notice", fade(ping), 0.5)
    beep = tone(0.13, 880, "square") * 0.5 + tone(0.13, 880) * 0.5
    beep = fade(beep, 0.004, 0.02)
    save("ui_alert", np.concatenate([beep, np.zeros(int(SR * 0.07)), beep]), 0.5)
    lock = fade(tone(0.05, 1800) * env(0.05, 0.002, 30))
    save("target_lock", np.concatenate([lock, np.zeros(int(SR * 0.03)), fade(tone(0.07, 2400) * env(0.07, 0.002, 25))]), 0.5)
    pick = np.concatenate([fade(tone(0.07, f) * env(0.07, 0.003, 18)) for f in (784, 988, 1318.5)])
    save("pickup", pick, 0.55)


# ---------- Nave ----------

def ship():
    # Motor: ronco grave com batimento lento + ruido escuro. O jogo sobe volume e tom com o acelerador.
    d = 4.0
    x = t(d)
    rumble = loop_tone(d, 55) * 0.6 + loop_tone(d, 82.5) * 0.35 + loop_tone(d, 110.25) * 0.3 + loop_tone(d, 165.5) * 0.12
    wobble = 1 + 0.18 * np.sin(2 * np.pi * 2 * x / d * 3)
    save("engine_loop", rumble * wobble + 1.6 * noise(d, 40, 420, -0.3) + 0.25 * noise(d, 900, 3500), 0.8)

    d = 3.0
    roar = 1.0 * noise(d, 120, 2600, -0.2) + 0.5 * noise(d, 2500, 9000)
    whine = 0.12 * loop_tone(d, 620) + 0.08 * loop_tone(d, 931)
    save("boost_loop", roar * (1 + 0.1 * np.sin(2 * np.pi * 9 * t(d) / d * 3)) + whine, 0.85)

    d = 0.7
    burst = noise(d, 150, 6000) * env(d, 0.02, 5.5) + 0.6 * sweep(d, 90, 320, curve=0.5) * env(d, 0.02, 6)
    save("boost_start", fade(burst), 0.85)

    # Dobra
    d = 3.2
    k = t(d) / d
    charge = sweep(d, 70, 520, "saw", 1.6) * 0.25 + sweep(d, 140, 1040, curve=1.6) * 0.4
    charge = charge * (0.2 + 0.8 * k ** 1.5) + noise(d, 300, 5000) * (k ** 2) * 0.5
    save("warp_charge", fade(charge, 0.05, 0.03), 0.75)
    d = 1.5
    boom = sweep(d, 160, 32, curve=0.5) * env(d, 0.004, 3.2) + noise(d, 200, 8000) * env(d, 0.01, 4.5) * 0.9
    save("warp_enter", fade(boom, 0.002, 0.05), 0.95)
    d = 4.0
    drone = loop_tone(d, 98) * 0.4 + loop_tone(d, 147.25) * 0.3 + loop_tone(d, 196.5) * 0.2 + loop_tone(d, 392.75) * 0.08
    air = noise(d, 500, 6000) * (0.6 + 0.4 * np.sin(2 * np.pi * 2 * t(d) / d))
    save("warp_loop", drone + 0.9 * air, 0.7)
    d = 1.1
    out = sweep(d, 900, 70, curve=0.5) * env(d, 0.01, 3.5) * 0.6 + noise(d, 100, 5000) * env(d, 0.01, 5) * 0.8
    save("warp_exit", fade(out, 0.004, 0.05), 0.85)
    d = 1.6
    gate = noise(d, 200, 7000) * np.sin(np.pi * t(d) / d) ** 2 + 0.5 * sweep(d, 110, 660, curve=1.4) * np.sin(np.pi * t(d) / d) ** 2
    save("gate_jump", fade(gate, 0.02, 0.05), 0.85)

    # Docagem
    d = 0.7
    thunk = sweep(d, 120, 38, curve=0.4) * env(d, 0.002, 9) + noise(d, 300, 3000) * env(d, 0.002, 26) * 0.7
    hiss = np.concatenate([np.zeros(int(SR * 0.12)), noise(d - 0.12, 3000, 11000) * env(d - 0.12, 0.03, 6)]) * 0.35
    save("dock_clamp", fade(mix(thunk, hiss), 0.001, 0.04), 0.9)
    d = 0.9
    release = noise(d, 2500, 11000) * env(d, 0.05, 4) * 0.7 + sweep(d, 60, 110) * env(d, 0.05, 4) * 0.5
    save("undock", fade(release, 0.01, 0.05), 0.7)
    d = 5.0
    hum = loop_tone(d, 60) * 0.5 + loop_tone(d, 120.2) * 0.25 + loop_tone(d, 180.4) * 0.1
    save("station_loop", hum + 1.2 * noise(d, 60, 900, -0.4) + 0.15 * noise(d, 2000, 6000), 0.6)


# ---------- Combate ----------

def combat():
    d = 0.2
    pew = sweep(d, 2100, 380, "saw", 0.5) * 0.5 + sweep(d, 2100, 380, curve=0.5) * 0.7
    save("laser_pulse", fade(pew * env(d, 0.002, 16) + 0.3 * noise(d, 3000, 10000) * env(d, 0.001, 60), 0.001, 0.02), 0.75)

    d = 2.0
    beam = loop_tone(d, 142) * 0.4 + loop_tone(d, 284.5) * 0.3 + loop_tone(d, 569) * 0.2 + loop_tone(d, 1138.5) * 0.1
    beam = np.sign(beam) * np.abs(beam) ** 0.6
    save("laser_beam_loop", beam * (1 + 0.15 * np.sin(2 * np.pi * 30 * t(d))) + 0.5 * noise(d, 3000, 9000), 0.6)

    d = 0.28
    shot = sweep(d, 150, 45, curve=0.4) * env(d, 0.001, 14) + noise(d, 200, 5000, -0.2) * env(d, 0.001, 30) * 1.2
    save("autocannon", fade(shot, 0.0005, 0.03), 0.95)
    d = 0.1
    crack = noise(d, 500, 9000) * env(d, 0.0005, 55) + 0.5 * sweep(d, 260, 90) * env(d, 0.001, 40)
    save("gatling", fade(crack, 0.0005, 0.015), 0.85)

    d = 2.0
    mine = loop_tone(d, 96) * 0.5 + loop_tone(d, 192.5) * 0.3 + loop_tone(d, 481) * 0.12
    crackle = noise(d, 2500, 9000) * (rng.random(len(t(d))) > 0.7) * 0.5
    crackle[: 200] *= np.linspace(0, 1, 200)
    crackle[-200:] *= np.linspace(1, 0, 200)
    save("mining_loop", mine * (1 + 0.2 * np.sin(2 * np.pi * 12 * t(d))) + crackle + 0.3 * noise(d, 1500, 5000), 0.6)

    d = 0.25
    zap = noise(d, 2000, 10000) * np.sin(2 * np.pi * 180 * t(d)) * env(d, 0.001, 14) + 0.5 * sweep(d, 1400, 500) * env(d, 0.001, 18)
    save("hit_shield", fade(zap, 0.0005, 0.03), 0.7)
    d = 0.3
    clank = sum(tone(d, f) * env(d, 0.001, r) * a for f, r, a in ((412, 14, 1), (733, 18, 0.7), (1187, 24, 0.5), (1931, 30, 0.3)))
    save("hit_hull", fade(clank + noise(d, 300, 6000) * env(d, 0.0005, 35) * 1.3, 0.0005, 0.03), 0.8)

    d = 2.0
    blast = noise(d, 30, 1800, -0.4) * env(d, 0.004, 2.6) * 1.5 + sweep(d, 110, 26, curve=0.4) * env(d, 0.004, 2.2)
    debris = noise(d, 1500, 9000) * env(d, 0.002, 7) * 0.5
    save("explosion", fade(blast + debris, 0.001, 0.1), 0.98)


if __name__ == "__main__":
    ui()
    ship()
    combat()
