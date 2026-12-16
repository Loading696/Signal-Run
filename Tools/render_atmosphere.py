"""Rebuild Signal Run's original ambient beds and movement cues with NumPy."""
from pathlib import Path
import wave
import numpy as np

OUT = Path(__file__).resolve().parents[1] / "Assets/Audio/Atmosphere"
RATE, SECONDS = 24000, 16
N = RATE * SECONDS
t = np.arange(N) / RATE
tau = 2 * np.pi
rng = np.random.default_rng(2609)


def save(name, samples, rms):
    samples = samples - samples.mean(axis=0)
    samples *= rms / np.sqrt(np.mean(samples ** 2))
    peak = np.max(np.abs(samples))
    samples *= min(1, .87 / peak)
    with wave.open(str(OUT / (name + ".wav")), "wb") as stream:
        stream.setparams((samples.shape[1], 2, RATE, 0, "NONE", "NONE"))
        stream.writeframes(np.rint(samples * 32767).astype("<i2").tobytes())


def air(low, high):
    # Shape a periodic noise spectrum. The end of the buffer borders sample zero.
    f = np.fft.rfftfreq(N, 1 / RATE)
    weight = (1 - np.exp(-(f / low)**4)) * np.exp(-(f / high)**2)
    a = np.fft.irfft(np.fft.rfft(rng.normal(size=N)) * weight)
    return a / a.std()


def wavelet(cycles, phase=0):
    return np.sin(tau * cycles * t / SECONDS + phase)


def tone(hz, wobble=0):
    return np.sin(tau * round(hz * SECONDS) * t / SECONDS + wobble * wavelet(3))


def stereo(mono, pan=0):
    return np.column_stack((mono * np.sqrt(1 - pan), mono * np.sqrt(1 + pan)))


def texture(lo, hi, depth=.3, cycles=3):
    wind = stereo(air(lo, hi)) + .66 * np.column_stack((air(lo, hi), air(lo, hi)))
    return wind * (1 + depth * wavelet(cycles) + .13 * wavelet(7, 1))[:, None]


def accent(at, hz, decay, level, pan=0, slide=0, attack=.006):
    age = (t - at) % SECONDS
    env = (1 - np.exp(-age / attack)) * np.exp(-age / decay)
    phase = tau * (age * hz + slide * decay * (1 - np.exp(-age / decay)))
    return stereo(level * env * (np.sin(phase) + .19 * np.sin(2.01 * phase)), pan)


def bed(index):
    a = .16 * texture(80, 320)
    if index == 0:  # surf breaking at different distances
        a += .62 * texture(110, 510, .55, 4)
        a += .22 * texture(850, 4100, .74, 4)
        a += accent(6, 146.83, .92, .68, -.42, attack=.38)
        a += accent(6.08, 220, .83, .36, -.38, attack=.34)
    elif index == 1:  # drips reflecting between mineral walls
        a += .46 * texture(75, 235, .38, 2)
        for at, hz, pan in [(1.2, 587, -.52), (4.72, 440, .35), (9.1, 659, .27), (13.7, 392, -.42)]:
            for n in range(4):
                a += accent(at + .154*n, hz, .29, 1.65 * .45**n, pan*(-1)**n, 64)
                a += accent(at + .154*n, hz*2, .14, .52 * .45**n, pan*(-1)**n)
    elif index == 2:  # submerged glass, ascending bubbles
        a += .62 * texture(62, 265, .4, 3) + .28 * stereo(tone(146.83, 2))
        for at in (1.45, 7.7, 12.5):
            for j in range(5):
                a += accent(at + j*.14, 410 + j*71, .055, .95, .6*np.sin(at), -180)
    elif index == 3:  # wind across the aerials
        a += .43 * texture(260, 1450, .55, 2)
        a += stereo(.32 * tone(293.66, 5) * (1 + wavelet(3)), .38)
        a += stereo(.16 * tone(440, 6) * (1 + wavelet(5)), -.45)
    elif index == 4:  # fan blades and bearings
        a += .65 * texture(108, 790) * (1 + .26 * wavelet(101, .8))[:, None]
        a += stereo(.38 * tone(110, 3) + .14 * tone(220, 4))
    elif index == 5:  # resonant core
        a += .4 * texture(70, 330)
        for k, hz in enumerate((123.47, 185, 246.94, 369.99)):
            a += stereo(.46 * tone(hz, 1.5) * (1 + wavelet(4+k, k)), .42*(-1)**k)
    elif index == 6:  # fire and popping embers
        a += .55 * texture(65, 570, .24, 4) + .12 * texture(900, 3600)
        for at in rng.uniform(0, SECONDS, 66):
            a += accent(at, rng.uniform(600, 1450), .022, 1.5, rng.uniform(-.6,.6), 320, .001)
    elif index == 7:  # open dock, a distant ship
        a += .43 * texture(150, 1030, .27, 4)
        for hz in (130.81, 196):
            a += accent(3.6, hz, 1.12, 1.55, .4, attack=.35)
            a += accent(10.1, hz*1.5, .76, .64, -.6, attack=.32)
    elif index == 8:  # passing counterweights
        a += .45 * texture(125, 950, .72, 2)
        a += stereo(.35 * tone(196, 8) * (1 + wavelet(2)), .46*wavelet(2))
        a += stereo(.2 * tone(98, 3), -.4)
    elif index == 9:  # transformer hum
        a += .31 * texture(400, 1900, .22, 6)
        for j, hz in enumerate((98, 196, 294, 392)):
            a += stereo(.56 / (1+j) * tone(hz, .9) * (1 + .42*wavelet(21+j)), .34*(-1)**j)
    elif index == 10:  # interleaved rollers and pneumatic arms
        a += .43 * texture(90, 660)
        a += .17 * texture(1000, 3300) * (1 + wavelet(9))[:, None]**2
        for j in range(18):
            a += accent(j*SECONDS/18, 175 if j%2 else 131, .13, 1.8, .36*(-1)**j, 24)
    else:  # rain on metal and traffic
        a += .36 * texture(920, 5900, .12, 3) + .36 * texture(95, 545, .64, 2)
        a += stereo(.21 * tone(123.47, 6) * (1 + wavelet(2)), .5*wavelet(2))
    return a


def contact(name, duration, pitch, decay, strength):
    u = t[:int(RATE * duration)]
    impact = np.sin(tau * (pitch*u + 1.6*(1 - np.exp(-95*u)))) * np.exp(-u/decay)
    grit = air(400, 3400)[:len(u)] * np.exp(-u/.016)
    shell = np.sin(tau * pitch * 3.8 * u) * np.exp(-u/.032)
    sound = (.88*impact + .26*grit + .23*shell) * (1 - np.exp(-1400*u))
    sound[-120:] *= np.linspace(1, 0, 120)
    save(name, sound[:, None], strength)


if __name__ == "__main__":
    OUT.mkdir(exist_ok=True)
    names = "Scanner LandingMines Pulse Relay Survival Core Beltworks Freight Liftshaft Transfer Sorting Dispatcher"
    for index, name in enumerate(names.split()):
        save(name, bed(index), .135)
    contact("Boot A", .095, 182, .021, .13)
    contact("Boot B", .105, 161, .024, .13)
    contact("Landing", .245, 104, .054, .15)
