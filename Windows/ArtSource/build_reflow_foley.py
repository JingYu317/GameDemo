"""Synthesize the mechanical cues for the foundry floor. No source recordings."""
from array import array
from math import exp, sin, tau, tanh
from pathlib import Path
from random import Random
import sys
import wave


RATE = 32000
OUTPUT = Path(__file__).resolve().parents[1] / "Assets/Demo/Resources/NightShift/Audio/Dispatch"


def render(name, duration, strikes, scrape, motor, reflections, seed):
    noise = Random(seed)
    samples = []
    low = slow = phase = 0.0
    for index in range(round(duration * RATE)):
        time = index / RATE
        white = noise.uniform(-1.0, 1.0)
        low += 0.22 * (white - low)
        slow += 0.025 * (white - slow)
        current = 0.0
        for offset, modes, grit in strikes:
            age = time - offset
            if age >= 0.0:
                knock = sum(amplitude * sin(tau * hz * age) * exp(-decay * age)
                            for hz, amplitude, decay in modes)
                current += (1.0 - exp(-720 * age)) * (knock + (white - low) * grit * exp(-37 * age))
        if scrape:
            rise, fall, weight, tone = scrape
            bed = (white - low) * tone + (low - slow) * (1.0 - tone)
            current += bed * weight * (1.0 - exp(-rise * time)) * exp(-fall * time)
        if motor:
            frequency, drift, amplitude, decay = motor
            phase += tau * frequency * (0.32 + 0.68 * exp(-drift * time)) / RATE
            rising = 1.0 - exp(-65 * time)
            current += (sin(phase) + 0.34 * sin(phase * 1.503)) * amplitude * rising * exp(-decay * time)
        for offset, weight in reflections:
            delay = round(offset * RATE)
            if index >= delay:
                current += samples[index - delay] * weight
        samples.append(current)

    peak = max(abs(sample) for sample in samples)
    pcm = array("h", (round(26300 * tanh(1.55 * sample / peak) * min(1, (len(samples) - index) / 430))
                      for index, sample in enumerate(samples)))
    if sys.byteorder != "little":
        pcm.byteswap()
    with wave.open(str(OUTPUT / (name + ".wav")), "wb") as stream:
        stream.setparams((1, 2, RATE, len(pcm), "NONE", ""))
        stream.writeframes(pcm.tobytes())


def main():
    OUTPUT.mkdir(parents=True, exist_ok=True)
    render("yard_feed", .61, [
        (0, ((226, .41, 23), (691, .35, 20), (1530, .24, 31)), .30),
        (.104, ((81, .83, 17), (304, .32, 19), (900, .19, 25)), .54),
        (.231, ((124, .36, 16), (537, .32, 19)), .22)],
        (22, 11, .63, .37), (261, 7, .19, 9), [(.044, .20), (.096, .13)], 111)
    render("yard_coil", .91, [
        (.024, ((334, .39, 11), (721, .26, 14)), .19),
        (.255, ((118, .73, 8), (263, .29, 11), (539, .22, 10)), .22)],
        (11, 6, .28, .50), (396, 2.8, .49, 4.4), [(.067, .16)], 14)
    render("yard_furnace", 1.38, [
        (0, ((41, .89, 8), (67, .38, 9), (140, .23, 11)), .42),
        (.079, ((57, .76, 5), (97, .30, 8), (176, .18, 11)), .71),
        (.294, ((48, .34, 5), (126, .26, 7)), .17)],
        (41, 4.23, 1.43, .17), (162, 4.4, .24, 4.0), [(.089, .29), (.169, .14)], 83)
    render("yard_wedge", .72, [
        (0, ((159, .64, 15), (644, .42, 19), (1483, .24, 22)), .47),
        (.088, ((109, .71, 12), (472, .28, 13), (2231, .17, 23)), .20)],
        (33, 12.4, .98, .65), (982, 11, .33, 13), [(.053, .23), (.102, .11)], 377)
    render("yard_conjugate", 1.22, [
        (0, ((51, .88, 9), (188, .50, 15), (1707, .22, 21)), .59),
        (.066, ((277, .55, 11), (391, .45, 9), (625, .27, 10)), .48),
        (.181, ((71, .62, 8), (143, .37, 6), (301, .36, 12)), .25)],
        (133, 9, .64, .74), (746, 10, .37, 7), [(.099, .25), (.153, .13)], 551)
    render("yard_unseal", .95, [
        (0, ((193, .55, 15), (316, .43, 10), (1221, .21, 17)), .37),
        (.111, ((103, .49, 12), (571, .35, 11), (862, .30, 11)), .35),
        (.208, ((72, .67, 12), (287, .31, 9), (1327, .17, 11)), .16)],
        (32, 7, .69, .57), (904, 7, .26, 6.6), [(.071, .24), (.124, .12)], 57)


if __name__ == "__main__":
    main()
