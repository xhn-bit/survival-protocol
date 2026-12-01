"""Render the three Survival Protocol soundtrack loops with NumPy and FFmpeg."""

import argparse
import subprocess
from pathlib import Path

import numpy as np


RATE = 44100
TAU = 2 * np.pi
TRACKS = (
    ("ControlRoom", 76, (45, 41, 48, 43), 0),
    ("LockdownResponse", 112, (40, 43, 45, 38), 1),
    ("ReactorOverload", 138, (38, 37, 41, 36), 2),
)


def render(bpm, roots, intensity):
    beat = 60 / bpm
    mix = np.zeros((round(RATE * 64 * beat), 2), dtype=np.float32)
    random = np.random.default_rng(1729 + intensity)

    def add(start, length, note, gain, kind, pan=0.0):
        count = round(length * beat * RATE)
        begin = round(start * beat * RATE)
        t = np.arange(count) / RATE
        freq = 440 * 2 ** ((note - 69) / 12)
        phase = TAU * freq * t
        edge = np.minimum(1, np.minimum(t / 0.012, (count / RATE - t) / 0.075))
        if kind == "pad":
            envelope = edge * np.minimum(1, np.minimum(t / 0.38, (count / RATE - t) / 0.35))
            signal = (np.sin(phase) + .22 * np.sin(phase * 1.004) + .13 * np.sin(2 * phase)) * envelope
        elif kind == "bell":
            signal = (np.sin(phase) + .28 * np.sin(phase * 2.01) + .13 * np.sin(phase * 3.03)) * np.exp(-2.5 * t) * edge
        elif kind == "bass":
            signal = (np.sin(phase) + .2 * np.sin(phase * 2) + .10 * np.sin(phase * 3)) * np.exp(-2.0 * t) * edge
        elif kind == "kick":
            signal = np.sin(TAU * (43 * t + 2.4 * (1 - np.exp(-28 * t)))) * np.exp(-16 * t) * edge
        else:
            noise = np.diff(random.standard_normal(count + 1))
            signal = (.34 * noise + .2 * np.sin(phase * 3.31)) * np.exp(-28 * t) * edge
        indexes = (begin + np.arange(count)) % len(mix)
        mix[indexes, 0] += gain * signal * (1 - .55 * max(0, pan))
        mix[indexes, 1] += gain * signal * (1 + .55 * min(0, pan))

    for bar in range(16):
        root = roots[bar // 2 % len(roots)]
        offset = bar * 4
        third = 3 if intensity == 2 or bar // 2 % 4 in (0, 3) else 4
        for i, interval in enumerate((0, 7, 12 + third)):
            add(offset, 3.95, root + interval + 12, (.12 - .022 * intensity) / 3, "pad", (i - 1) * .55)
        bass_pattern = (0, 2) if not intensity else (0, 1.5, 2, 3.5)
        for hit in bass_pattern:
            add(offset + hit, .48 if intensity else 1.2, root - 12, .105, "bass")
        motif = (0, 7, 14, 12 + third) if bar % 4 < 2 else (7, 14, 12 + third, 19)
        for i, interval in enumerate(motif):
            if not intensity and (i + bar) % 3 == 0:
                continue
            start = offset + i + (.5 if i % 2 else .25)
            note = root + 24 + interval
            add(start, 1.18, note, .065 if not intensity else .049, "bell", (-1) ** i * .76)
            add(start + .75, .94, note, .015, "bell", (-1) ** (i + 1) * .85)
        if intensity:
            for hit in ((0, 2.5) if intensity == 1 else (0, 1.5, 2, 3.25)):
                add(offset + hit, .38, 34, .17, "kick")
            for hit in (1, 1.75, 3, 3.5):
                add(offset + hit, .16, 56, .048, "noise", (-1) ** int(hit) * .86)

    loudness = np.sqrt(np.mean(mix**2))
    mix *= min(.105 / loudness, .77 / np.max(np.abs(mix)))
    return (mix * 32767).astype("<i2").tobytes()


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--ffmpeg", default="ffmpeg")
    parser.add_argument("--output", type=Path, default=Path("Assets/SurvivalProtocol/Presentation/Music"))
    args = parser.parse_args()
    args.output.mkdir(parents=True, exist_ok=True)
    for name, bpm, roots, intensity in TRACKS:
        subprocess.run(
            [args.ffmpeg, "-y", "-hide_banner", "-loglevel", "error", "-f", "s16le", "-ar", str(RATE), "-ac", "2",
             "-i", "pipe:0", "-c:a", "libvorbis", "-q:a", "5", str(args.output / f"{name}.ogg")],
            input=render(bpm, roots, intensity), check=True,
        )


if __name__ == "__main__":
    main()
