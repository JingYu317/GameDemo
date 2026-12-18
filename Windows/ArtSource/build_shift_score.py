"""Render the original four-cue yard score at a shared 138 BPM."""

from functools import lru_cache
from pathlib import Path
import wave

import numpy as np


RATE = 44100
BPM = 138
BEAT = 60 / BPM
BARS = 32
LENGTH = round(BARS * 4 * BEAT * RATE)
RNG = np.random.default_rng(20261205)
CUES = ('workshop', 'combat', 'boss', 'extraction')
CHORDS = ((38, 50, 53, 57), (34, 50, 53, 58),
          (29, 48, 53, 57), (36, 48, 52, 55))
LEAD = (
    ((0, 62, .7), (3, 69, .38), (6, 72, .58), (10, 69, .55), (14, 65, .32)),
    ((0, 65, .55), (4, 65, .48), (7, 70, .70), (12, 67, .73)),
    ((0, 69, .82), (4, 72, .36), (6, 77, .62), (10, 74, .65), (14, 72, .4)),
    ((0, 67, .55), (3, 64, .46), (6, 67, .52), (10, 69, .53), (13, 62, .66)),
)
BASS_STEPS = (
    ((0, 0), (3, 0), (6, 12), (8, 0), (11, 7), (13, 0), (15, 0)),
    ((0, 0), (4, 0), (7, 7), (8, 12), (10, 0), (14, 0)),
    ((0, 0), (3, 0), (5, 0), (6, 7), (8, 12), (12, 0), (15, 7)),
    ((0, 0), (2, 0), (6, 12), (8, 0), (11, 7), (12, 0), (14, -2)),
)


def clock(seconds):
    return np.arange(round(seconds * RATE), dtype=np.float64) / RATE


def fade(t, start, end):
    rise = np.clip(t / start, 0, 1)
    fall = np.clip((t[-1] - t) / end, 0, 1)
    return np.sin(rise * np.pi / 2) ** 2 * fall ** 2


def noise(t, lower, upper):
    frequencies = np.fft.rfftfreq(len(t), 1 / RATE)
    spectrum = np.fft.rfft(RNG.normal(0, 1, len(t)))
    band = (1 - np.exp(-(frequencies / lower) ** 2)) * np.exp(-(frequencies / upper) ** 2)
    return np.fft.irfft(spectrum * band, n=len(t))


def percussion():
    t = clock(.40)
    kick = (.91 * np.sin(2 * np.pi * (49 * t + 2.15 * (1 - np.exp(-t * 38)))) *
            np.exp(-t * 13) + .17 * noise(t, 1700, 5000) * np.exp(-t * 96))
    t = clock(.42)
    snare = (.62 * noise(t, 880, 10500) * np.exp(-t * 15) +
             .31 * np.sin(2 * np.pi * (171 * t + .95 * (1 - np.exp(-t * 36)))) * np.exp(-t * 24) +
             .17 * np.sin(2 * np.pi * 301 * t) * np.exp(-t * 37))
    t = clock(.30)
    hat = noise(t, 6500, 14500) * np.exp(-t * 24)
    t = clock(.37)
    steel = (np.sin(2 * np.pi * 241 * t + 2.3 * np.sin(2 * np.pi * 649 * t) * np.exp(-t * 19)) *
             np.exp(-t * 18) + .37 * noise(t, 1500, 7200) * np.exp(-t * 32))
    t = clock(1.05)
    crash = (noise(t, 3000, 12200) + .11 * np.sin(2 * np.pi * 3383 * t) *
             np.sin(2 * np.pi * 311 * t)) * np.exp(-t * 5.7)
    t = clock(.59)
    tom = (np.sin(2 * np.pi * (76 * t + 1.6 * (1 - np.exp(-t * 24)))) * np.exp(-t * 10) +
           .24 * noise(t, 500, 5900) * np.exp(-t * 43))
    return {
        name: data.astype(np.float32)
        for name, data in (('kick', kick), ('snare', snare), ('hat', hat),
                           ('steel', steel), ('crash', crash), ('tom', tom))
    }


@lru_cache(maxsize=480)
def instrument(kind, note, duration):
    t = clock(duration)
    frequency = 440 * 2 ** ((note - 69) / 12)
    phase = t * frequency * 2 * np.pi
    if kind == 'bass':
        sub = np.sin(phase)
        reed = np.sin(phase + 1.7 * np.sin(phase * 2) * np.exp(-t * 10))
        voice = (.63 * sub + .37 * reed + .13 * np.sin(phase * 3)) * np.exp(-t * 3.4)
        voice = np.tanh(voice * 1.7) * fade(t, .008, .046)
    elif kind == 'guitar':
        detuned = phase * 1.005
        pick = sum((np.sin(detuned * h) - .51 * np.sin(phase * .995 * h)) *
                   np.exp(-t * (.38 + h * .88)) / h for h in range(1, 13))
        voice = np.tanh(4 * pick) * np.exp(-t * 4.2) * fade(t, .004, .045)
    elif kind == 'horn':
        vibrato = .045 * np.sin(2 * np.pi * 5.2 * t) * np.minimum(1, t * 6)
        bite = np.minimum(1.8, .76 + 1.4 * np.exp(-t * 4.2))
        front = np.sin(phase + vibrato + bite * np.sin(phase * 2))
        voice = (front + .31 * np.sin(phase * 1.006) + .21 * np.sin(phase * 3)) * fade(t, .045, .125)
    else:
        voice = (.68 * np.sin(phase) + .22 * np.sin(phase * 2.001) * np.exp(-t * 8) +
                 .11 * np.sin(phase * 3.99) * np.exp(-t * 18))
        voice *= np.exp(-t * 2.6) * fade(t, .014, .11)
    return voice.astype(np.float32)


class Arrangement:
    def __init__(self, drums):
        self.drums = drums
        self.mix = np.zeros((LENGTH, 2), dtype=np.float32)

    def place(self, sample, bar, step, level, pan=0, delay=0):
        start = round((bar * 4 * BEAT + step * BEAT / 4 + delay) * RATE) % LENGTH
        image = np.sqrt((1 + np.array([-pan, pan], dtype=np.float32)) / 2)
        frames = min(len(sample), LENGTH - start)
        self.mix[start:start + frames] += sample[:frames, None] * (image * level)
        if frames < len(sample):
            self.mix[:len(sample) - frames] += sample[frames:, None] * (image * level)

    def hit(self, kind, bar, step, level, pan=0):
        sample = self.drums[kind]
        self.place(sample, bar, step, level, pan)
        if kind in ('snare', 'steel', 'tom'):
            self.place(sample, bar, step, level * .13, -.55, .036)
            self.place(sample, bar, step, level * .08, .58, .071)

    def note(self, kind, pitch, duration, bar, step, level, pan=0):
        sample = instrument(kind, pitch, round(duration, 3))
        self.place(sample, bar, step, level, pan)
        if kind in ('horn', 'keys'):
            self.place(sample, bar, step, level * .17, -.65, BEAT * .75)
            self.place(sample, bar, step, level * .095, .67, BEAT * 1.5)


def arrange(cue, drums):
    score = Arrangement(drums)
    for bar in range(BARS):
        phrase = bar // 8
        chord_index = (bar // 2) % len(CHORDS)
        root, *chord = CHORDS[chord_index]
        pickup = bar % 8 == 7
        if cue == 'workshop':
            for step in (0, 10) if bar % 2 else (0, 7, 12):
                score.hit('kick', bar, step, .48)
            score.hit('steel', bar, 12 if phrase == 2 else 8, .20, -.30)
            for step, pitch in zip((0, 3, 6, 10, 14), (chord[0], chord[1], chord[2], chord[0] + 12, chord[1])):
                score.note('keys', pitch + 12, .54, bar, step, .28, -.24 if step < 7 else .24)
            score.note('bass', root, .50, bar, 0, .25)
            if pickup:
                score.hit('tom', bar, 13, .19, -.34)
                score.hit('tom', bar, 15, .25, .34)
            continue

        boss = cue == 'boss'
        rush = cue == 'extraction'
        breakbeat = (0, 3, 6, 10, 14) if bar % 2 else (0, 6, 8, 11)
        kicks = (0, 4, 8, 12, 14) if boss and phrase != 2 else breakbeat
        if rush and bar % 2:
            kicks = (0, 3, 8, 10, 13, 15)
        if pickup:
            kicks = (0, 3, 7, 9)
        for step in kicks:
            score.hit('kick', bar, step, .87 if step in (0, 8) else .70)
        for step in (4, 12):
            score.hit('snare', bar, step, .74 if boss else .65)
        for step in range(0, 16, 1 if rush or (boss and phrase == 3) else 2):
            score.hit('hat', bar, step + .07 * (step % 2), .30 if step % 4 == 2 else .14, .32)
        for step in (3, 7, 14) if boss else (7, 15):
            score.hit('steel', bar, step, .39 if boss else .24, -.42 if step < 8 else .40)
        if bar % 8 == 0:
            score.hit('crash', bar, 0, .55 if boss else .44, -.24)
        if pickup:
            for step, pan, level in ((11, -.43, .34), (13, -.15, .42), (14, .18, .51), (15, .42, .63)):
                score.hit('tom', bar, step, level, pan)

        for step, interval in BASS_STEPS[bar % 4]:
            if not pickup or step < 11:
                score.note('bass', root + interval, .21 if rush else .24, bar, step, .58)
        if phrase != 2 or boss:
            guitar_steps = (0, 3, 6, 9, 10, 14) if boss else (0, 6, 10, 13)
            for step in guitar_steps:
                for interval, pan in ((12, -.68), (19, .68)):
                    score.note('guitar', root + interval, .24, bar, step, .23 if boss else .18, pan)
        if boss or phrase in (1, 3) or rush:
            for step, pitch, duration in LEAD[bar % 4]:
                score.note('horn' if boss or not rush else 'keys', pitch, duration, bar, step,
                           .37 if boss else .24, -.16)
                if boss and step in (0, 6, 10):
                    score.note('horn', pitch - 12, duration * .86, bar, step, .21, .33)
        else:
            score.note('keys', chord[2] + 12, .63, bar, 2, .23, .31)
            score.note('keys', chord[1] + 12, .45, bar, 10, .19, -.28)

    # Keep the kick transient while controlling peaks from stacked downbeats.
    gain = {'workshop': .99, 'combat': 1.34, 'boss': 1.42, 'extraction': 1.24}[cue]
    return np.tanh(score.mix * gain) * .90


def write_wav(destination, samples):
    with wave.open(str(destination), 'wb') as output:
        output.setparams((2, 2, RATE, 0, 'NONE', 'not compressed'))
        output.writeframes(np.round(samples * 32767).astype('<i2').tobytes())


if __name__ == '__main__':
    root = Path(__file__).resolve().parents[1]
    audio = root / 'Assets' / 'Demo' / 'Resources' / 'NightShift' / 'Audio'
    hits = percussion()
    for name in CUES:
        music = arrange(name, hits)
        write_wav(audio / f'music_{name}.wav', music)
        print(f'{name}: {len(music) / RATE:.2f} s, peak {np.max(np.abs(music)):.3f}')
