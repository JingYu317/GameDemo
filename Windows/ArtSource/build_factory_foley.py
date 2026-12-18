"""Generate original mechanical impacts, calls and seamless room tones."""
from array import array
from math import exp, pi, sin, tanh
from pathlib import Path
from random import Random
from wave import open as wav_open

RATE = 32000
OUT = Path(__file__).resolve().parent.parent / "Assets/Demo/Resources/NightShift/Audio"


def write(name, length, render, loop=False):
    rng = Random(name)
    previous = buffered = 0.0
    samples = array('h')
    for sample in range(round(length * RATE)):
        t = sample / RATE
        noise = rng.uniform(-1, 1)
        buffered = .935 * buffered + .065 * noise
        high = noise - previous
        previous = noise
        value = render(t, buffered, high)
        if not loop:
            value *= min(1, t * 460, (length - t) * 50)
        samples.append(int(30300 * tanh(value)))
    with wav_open(str(OUT / f"{name}.wav"), "wb") as stream:
        stream.setparams((1, 2, RATE, 0, 'NONE', 'not compressed'))
        stream.writeframes(samples.tobytes())


def wave(frequency, t, bend=0):
    return sin(2 * pi * (frequency * t + bend * t * t))


def decay(t, onset, duration):
    if t < onset:
        return 0.0
    age = (t - onset) / duration
    return min(1, age * 7) * exp(-age)


def winding(t, noise, high):
    catch = sum(decay(t, i, .021) for i in (0, .053, .086, .137, .246))
    load = min(1, t * 9)
    air = decay(t, .12, .19)
    return catch * (.47 * high + .63 * wave(683, t)) + air * load * (
        .71 * noise + .38 * wave(119, t, -47) + .19 * wave(416, t, -210))


def ram(t, noise, high, hot=False):
    attack = decay(t, 0, .093)
    floor = decay(t, 0, .29)
    steel = decay(t, .006, .125)
    fallout = sum(decay(t, v, .036 + v * .09) * (1 - v) for v in (.082, .149, .202, .273, .397, .526))
    tail = decay(t, .065, .44)
    drop = 61 if hot else 75
    return (1.51 * wave(drop, t, -20) * floor + .47 * wave(drop * 2 + 6, t, -23) * attack
            + steel * (.79 * wave(396, t) + .43 * wave(658, t) + .28 * wave(1203, t))
            + (1.54 * noise + .47 * high) * attack + fallout * (.56 * high + .61 * noise)
            + tail * (.57 * noise + .14 * wave(46, t)))


def hound(t, noise, high):
    ratchet = sum(decay(t, v, .032) for v in (0, .066, .123, .201, .260))
    return ratchet * (.34 * wave(376, t, 304) + .27 * high) + decay(t, .11, .11) * (1.15 * noise + .3 * wave(138, t, -34))


def kiln(t, noise, high):
    exhaust = decay(t, 0, .24)
    return exhaust * (1.48 * noise + .44 * wave(87, t, 20) + .20 * wave(164, t, -16)) + .39 * high * decay(t, .26, .15)


def arc(t, noise, high):
    clicks = sum(decay(t, v, .028) for v in (0, .045, .105, .204, .337))
    buzz = decay(t, .047, .19)
    return .53 * high * clicks + buzz * (.6 * wave(131, t, 90) * wave(594, t, 504) + .47 * noise)


def clamp(t, noise, high):
    coil = decay(t, .06, .24)
    snap = decay(t, .36, .10)
    return coil * (.44 * wave(81, t, 40) + .58 * noise) + snap * (.42 * high + .69 * wave(267, t, -200))


def room(t, mode):
    swell = .66 + .17 * wave(.5, t) + .12 * wave(.75, t)
    hum = (.068 * wave(48, t) + .040 * wave(96.25, t) + .023 * wave(193.75, t))
    # Frequencies are integral multiples of 1/4 Hz, including the amplitude modulation.
    fan = sum(wave((i * i * 5 + 69) / 4, t) / (5 + i) for i in range(1, 28))
    if mode == 'steam':
        return hum * .64 + fan * .28 * swell + .020 * wave(719.75, t) * wave(.75, t)
    if mode == 'furnace':
        return hum * .73 + fan * .15 + .105 * wave(33.25, t) * swell
    return hum + fan * .075 + .021 * wave(321.75, t) * swell


if __name__ == '__main__':
    write("ram_windup", .48, winding)
    write("ram_contact", 1.26, ram)
    write("ram_aftershock", 1.43, lambda t, n, h: ram(t, n, h, hot=True))
    write("unit_hound", .40, hound)
    write("unit_kiln", .86, kiln)
    write("unit_arc", .65, arc)
    write("unit_clamp", .72, clamp)
    for mode in ('motor', 'steam', 'furnace'):
        write(f"bay_{mode}", 4, lambda t, n, h: room(t, mode), loop=True)
