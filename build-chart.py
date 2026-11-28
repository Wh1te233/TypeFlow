import json
import math
import re
import struct
import subprocess
import wave
from pathlib import Path
from tempfile import TemporaryDirectory


root = Path(__file__).parent / "src" / "TypeFlow"
folder = root / "Chart"
passages = (folder / "passages.txt").read_text(encoding="utf-8").strip("\n").split("\n\n")
if len(passages) < 2 or any(
    not re.fullmatch(r"[a-z0-9]+(?: [a-z0-9]+)*", sentence)
    for passage in passages
    for sentence in passage.splitlines()
):
    raise ValueError("Provide at least two passages with one punctuation-free sentence per line.")
lengths = {sum(len(sentence) for sentence in passage.splitlines()) for passage in passages}
if len(lengths) != 1:
    raise ValueError("All passages must have the same number of beats.")
tap_count = lengths.pop()
bpm = 60
beat_seconds = 60 / bpm
countdown = 4
level = {
    "angleData": [0] * (tap_count + 1),
    "settings": {
        "version": 15,
        "artist": "TypeFlow",
        "song": "Keep Time",
        "author": "TypeFlow",
        "songFilename": "pulse.ogg",
        "bpm": bpm,
        "volume": 80,
        "offset": 0,
        "pitch": 100,
        "hitsound": "Kick",
        "hitsoundVolume": 35,
        "countdownTicks": countdown,
        "trackColorType": "Single",
        "trackColor": "609b96",
        "trackStyle": "Standard",
        "backgroundColor": "111a29",
        "zoom": 115,
    },
    "actions": [],
    "decorations": [],
}
(folder / "main.adofai").write_text(json.dumps(level, indent=2) + "\n", encoding="utf-8", newline="\n")

# A short synthesized pulse marks each beat, with a lower accent every four beats.
rate = 22050
beats = tap_count + countdown
total_samples = int(rate * (beats + 3) * beat_seconds)
samples = [0] * total_samples
for beat in range(beats):
    onset = round(beat * beat_seconds * rate)
    frequency = 330 if beat % 4 == 0 else 510
    for index in range(int(0.105 * rate)):
        time = index / rate
        envelope = min(time / 0.003, 1) * math.exp(-time * 52)
        value = math.sin(frequency * time * math.tau)
        value += 0.2 * math.sin(frequency * 2.01 * time * math.tau)
        samples[onset + index] = round(13500 * envelope * value)

with TemporaryDirectory() as temporary:
    input_file = Path(temporary) / "pulse.wav"
    with wave.open(str(input_file), "wb") as audio:
        audio.setparams((1, 2, rate, 0, "NONE", "not compressed"))
        audio.writeframes(struct.pack(f"<{len(samples)}h", *samples))
    subprocess.run(
        ["ffmpeg", "-v", "error", "-y", "-i", str(input_file), "-c:a", "libvorbis", str(folder / "pulse.ogg")],
        check=True,
    )
