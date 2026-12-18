"""Mix four dispatch sounds from the credited CC0 recordings and synthesized layers."""

from array import array
from math import exp, pi, sin
from pathlib import Path
from random import Random
from wave import open as wave_open


RATE = 44100
AUDIO = Path(__file__).resolve().parents[1] / "Assets/Demo/Resources/NightShift/Audio"
OUTPUT = AUDIO / "Dispatch"


def foley(name):
    with wave_open(str(AUDIO / "YardFoley" / (name + ".wav")), "rb") as source:
        channels = source.getnchannels()
        assert source.getsampwidth() == 2 and source.getframerate() == RATE
        raw = array('h', source.readframes(source.getnframes()))
    return [sum(raw[i:i + channels]) / (32768 * channels) for i in range(0, len(raw), channels)]


def lay(samples, sound, at, length, gain, speed=1):
    start = int(at * RATE)
    frames = min(int(length * RATE), len(samples) - start)
    for i in range(frames):
        offset = i * speed
        k = int(offset)
        if k + 1 >= len(sound):
            break
        tail = min(1, (frames - i) / (RATE * .027), i / (RATE * .0018))
        value = sound[k] + (sound[k + 1] - sound[k]) * (offset - k)
        samples[start + i] += value * tail * gain


def synth(samples, at, length, tone, gain, grit=0):
    rng = Random(8317)
    start = int(at * RATE)
    count = min(int(length * RATE), len(samples) - start)
    phase, low = 0, 0
    for i in range(count):
        t = i / RATE
        phase += (tone * (.47 + .53 * exp(-t * 16))) * (2 * pi / RATE)
        low += .19 * (rng.uniform(-1, 1) - low)
        envelope = min(1, t * 400, (count - i) / (.018 * RATE)) * exp(-4.6 * t / length)
        samples[start + i] += (sin(phase) + low * grit) * gain * envelope


def save(name, data, volume, destination=OUTPUT):
    destination.mkdir(exist_ok=True)
    peak = max(max(data), -min(data), .001)
    converted = array('h', (round(v * 32767 * volume / peak) for v in data))
    with wave_open(str(destination / (name + ".wav")), "wb") as result:
        result.setparams((1, 2, RATE, 0, 'NONE', 'not compressed'))
        result.writeframes(converted.tobytes())


def build_dispatch():
    servo = foley('yard_servo')
    clank = foley('yard_clank')
    rattle = foley('yard_rattle')
    grit = foley('yard_grit')

    tick = [0.] * int(RATE * .105)
    lay(tick, servo, 0, .097, .46, 1.46)
    synth(tick, 0, .036, 168, .12, .66)
    save('dispatch_tick', tick, .49)

    switch = [0.] * int(RATE * .242)
    lay(switch, servo, 0, .11, .43, 1.19)
    lay(switch, rattle, .071, .13, .29, 1.28)
    synth(switch, .054, .148, 121, .30, .38)
    save('dispatch_switch', switch, .70)

    latch = [0.] * int(RATE * .360)
    lay(latch, rattle, 0, .18, .40, 1.15)
    lay(latch, clank, .047, .30, .64, 1.07)
    synth(latch, .044, .24, 89, .26, .75)
    save('dispatch_latch', latch, .78)

    launch = [0.] * int(RATE * .62)
    lay(launch, servo, 0, .26, .40, .83)
    lay(launch, grit, .07, .52, .36, .89)
    lay(launch, clank, .12, .38, .30, .85)
    synth(launch, .063, .47, 104, .45, 1.05)
    save('dispatch_launch', launch, .75)


if __name__ == "__main__":
    build_dispatch()
