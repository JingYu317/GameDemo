"""Mix the Breakout sound cues from credited CC0 recordings and synthesized tones."""

from math import exp, pi, sin
from pathlib import Path
from wave import open as wave_open

from build_dispatch_audio import AUDIO, RATE, lay, save, synth


SOURCE = Path(__file__).resolve().parent / "BreakoutFoley"
OUTPUT = AUDIO / "Breakout"


def read(path):
    with wave_open(str(path), "rb") as sound:
        channels, width, source_rate = sound.getnchannels(), sound.getsampwidth(), sound.getframerate()
        data = sound.readframes(sound.getnframes())
    frame_size = width * channels
    scale = channels * (1 << (8 * width - 1))
    frames = [
        sum(int.from_bytes(data[i + offset:i + offset + width], "little", signed=True)
            for offset in range(0, frame_size, width)) / scale
        for i in range(0, len(data), frame_size)
    ]
    if source_rate == RATE:
        return frames
    ratio = source_rate / RATE
    result = []
    for i in range(int((len(frames) - 1) / ratio)):
        sample = i * ratio
        k = int(sample)
        result.append(frames[k] + (frames[k + 1] - frames[k]) * (sample - k))
    return result


def blank(seconds):
    return [0.] * round(seconds * RATE)


def ping(data, at, length, hz, gain, fall=0):
    phase = 0
    start = round(at * RATE)
    frames = min(round(RATE * length), len(data) - start)
    for i in range(frames):
        t = i / RATE
        phase += 2 * pi * (hz + t / length * fall) / RATE
        envelope = min(1, t * 120, (frames - i) / (.032 * RATE)) * exp(-t * 1.6 / length)
        data[start + i] += (sin(phase) + .12 * sin(phase * 3)) * envelope * gain


def build():
    motor = read(SOURCE / "mechanical2.wav")
    switch = read(SOURCE / "squeakyclick2.wav")
    ring = read(SOURCE / "clink3.wav")
    yard = AUDIO / "YardFoley"
    rattle = read(yard / "yard_rattle.wav")
    bass_hit = read(yard / "yard_heavy.wav")

    for i, variant in enumerate(("a", "b")):
        step = read(yard / ("yard_step_" + variant + ".wav"))
        data = blank(.21)
        lay(data, step, 0, .13, .70, 1 - i * .08)
        lay(data, ring, .013 + i * .008, .16, .27, 1.72 - i * .26)
        synth(data, .023, .12, 230 - i * 34, .12, .4)
        save("breakout_grate_" + variant, data, .51, OUTPUT)

    data = blank(.64)
    lay(data, bass_hit, 0, .34, .75, .92)
    lay(data, ring, .012, .23, .51, 1.06)
    lay(data, motor, .063, .41, .35, 1.24)
    lay(data, rattle, .107, .45, .22, .81)
    synth(data, .009, .23, 93, .29, .49)
    save("breakout_latch", data, .89, OUTPUT)

    data = blank(.87)
    lay(data, bass_hit, 0, .38, .55, .73)
    lay(data, motor, .022, .56, .71, .94)
    lay(data, switch, .29, .48, .43, 1.07)
    synth(data, .012, .36, 69, .31, .72)
    ping(data, .46, .28, 509, .12, 80)
    save("breakout_power", data, .83, OUTPUT)

    data = blank(.79)
    ping(data, .016, .26, 630, .50, -59)
    ping(data, .34, .34, 551, .42, -108)
    lay(data, switch, .007, .17, .12, 1.29)
    save("breakout_alarm", data, .62, OUTPUT)

    data = blank(.48)
    lay(data, switch, 0, .23, .57, 1.23)
    lay(data, ring, .097, .27, .20, 1.26)
    synth(data, 0, .46, 119, .20, 2.1)
    ping(data, .033, .23, 127, .26, 20)
    save("breakout_arc", data, .68, OUTPUT)


if __name__ == "__main__":
    build()
