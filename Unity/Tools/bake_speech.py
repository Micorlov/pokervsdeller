"""Run with uv run Tools/bake_speech.py. The player only needs the baked JSON."""
# /// script
# requires-python = ">=3.10"
# dependencies = ["pocketsphinx==5.1.1"]
# ///
import json
import math
from array import array
import re
import subprocess
from pathlib import Path

from pocketsphinx import Decoder

ROOT = Path(__file__).resolve().parents[1]
RES = ROOT / 'Assets/Resources'
# Jaw, rounding, lateral spread and pressure. Treat the tongue/teeth
# consonants separately from full lip closure, even on a very short note.
TARGETS = {
    'SIL SPN': (0, 0, 0, 0),
    'B M P': (0, 0, .08, 1),
    'T D N TH DH S Z': (.17, .02, .32, 0),
    'SH ZH CH JH': (.26, .53, 0, 0),
    'IH IY EY Y': (.34, 0, .80, 0),
    'EH AE': (.69, 0, .48, 0),
    'AA AY AW': (.98, .06, .10, 0),
    'AH HH': (.56, .12, .1, 0),
    'AO OW OY': (.70, .82, 0, 0),
    'ER R': (.33, .46, .05, 0),
    'UW UH W': (.31, 1, 0, 0),
    'L K G NG': (.31, .05, .20, 0),
    'F V': (.15, .03, .23, .37),
}
POSE = {phone: values for names, values in TARGETS.items() for phone in names.split()}


def bake(audio, phones, padding):
    # One control sample every 10 ms, with a short look-ahead for lip rounding.
    pcm = array('h', audio)
    n = math.ceil(len(pcm) / 160)
    targets = [POSE['SIL']] * n
    for phone in phones:
        for i in range(max(0, phone.start-padding), min(n, phone.start+phone.duration-padding)):
            targets[i] = POSE[phone.name]
    levels = []
    for i in range(n):
        window = pcm[i*160:(i+1)*160]
        rms = math.sqrt(sum(x*x for x in window) / len(window))
        levels.append(min(1., max(0., math.log10(max(1, rms)/120)/1.6)))

    frames = []
    for i in range(0, n, 2):
        # Triangular filters model the slower jaw and faster lip gestures.
        def smooth(channel, radius, lead):
            total = 0
            for offset in range(1-radius, radius):
                j = i+offset+lead
                if 0 <= j < n:
                    total += (radius-abs(offset)) * (levels[j] if channel==4 else targets[j][channel])
            return total/(radius*radius)
        power = smooth(4, 8, 2)
        pressure = min(1., smooth(3, 5, 1)*1.22)
        jaw = smooth(0, 8, 2)*(.45+.55*power)
        width = smooth(2, 9, 2)
        rounding = smooth(1, 10, 4)
        if pressure > .75:
            jaw = 0
        controls = [jaw, rounding, width, pressure, power]
        # Five unsigned 6-bit fields fit one positive int. The player linearly
        # interpolates between samples at the audio clock, independent of FPS.
        frames.append(sum(round(c*63) << (6*k) for k,c in enumerate(controls)))
    return frames+[0]


def align(path, text, padding=20):
    print(path.stem, flush=True)
    decoder = Decoder(lm=None, loglevel="ERROR")
    audio = subprocess.check_output([
        'ffmpeg', '-v', 'error', '-i', path, '-ac', '1', '-ar', '16000',
        '-f', 's16le', '-'
    ])
    # Give the aligner a silence boundary on both sides of tightly trimmed clips.
    pad = bytes(320 * padding)
    decoder.set_align_text(' '.join(re.findall("[a-z']+", text.lower())))
    for step in range(2):
        if step:
            decoder.set_alignment()
        decoder.start_utt()
        decoder.process_raw(pad + audio + pad, full_utt=True)
        try:
            decoder.end_utt()
        except RuntimeError:
            if padding == 20:
                return align(path, text, 5)
            if padding == 5:
                return align(path, text, 8)
            if padding == 8:
                return align(path, text, 6)
            raise
    frames = bake(audio, decoder.get_alignment().phones(), padding)
    assert any(frames), path
    return dict(clip=path.stem, frames=frames)


def main():
    lines = dict(line.split('\t') for line in (ROOT / 'Tools/dialogue.tsv').read_text().splitlines())
    tracks = [align(path, lines[path.stem]) for path in sorted((RES / 'Voice').rglob('*.wav'))]
    assert len({t['clip'] for t in tracks}) == len(tracks) == len(lines)
    data = ',\n'.join(json.dumps(track, separators=(',', ':')) for track in tracks)
    (RES / 'SpeechTiming.json').write_text('{"tracks":[\n' + data + '\n]}\n')


if __name__ == '__main__':
    main()
