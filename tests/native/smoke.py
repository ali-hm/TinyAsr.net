"""Offline development probe for the pinned TinyASR shared library."""

import argparse
import ctypes as c
import hashlib
import json
from pathlib import Path
import sys
import wave

ROOT = Path(__file__).resolve().parents[2]
DLL = ROOT / "runtimes/win-x64/native/tinyasr.dll"
MODELS = ROOT / "models/fa"
FIXTURE = Path(__file__).parent / "fixtures/persian-digits.wav"
SAMPLE_RATE = 16000
REFERENCE = "یک دو سه چهار پنج شش هفت هشت نه صفر"


def bind_native(path):
    if c.sizeof(c.c_void_p) != 8:
        raise ValueError("This probe requires 64-bit Python.")
    api = c.CDLL(str(path.resolve()))
    ptr, size, string, uint = c.c_void_p, c.c_size_t, c.c_char_p, c.c_uint32
    signatures = {
        "tinyasr_version": (uint, []),
        "tinyasr_load_file": (ptr, [string, string, ptr, size]),
        "tinyasr_free": (None, [ptr]),
        "tinyasr_lang_count": (uint, [ptr]),
        "tinyasr_lang": (string, [ptr, uint]),
        "tinyasr_file_new": (ptr, [ptr, string, uint, ptr, size]),
        "tinyasr_file_push": (None, [ptr, c.POINTER(c.c_float), size]),
        "tinyasr_file_next": (string, [ptr]),
        "tinyasr_file_finish": (None, [ptr]),
        "tinyasr_file_free": (None, [ptr]),
    }
    for name, (result, args) in signatures.items():
        fn = getattr(api, name)
        fn.restype = result
        fn.argtypes = args
    if api.tinyasr_version() != 10:
        raise ValueError("Expected TinyASR native API version 10.")
    return api


def drain(api, context, words):
    # c_char_p copies the borrowed UTF-8 bytes before the next native call.
    while (piece := api.tinyasr_file_next(context)) is not None:
        words.extend(json.loads(piece))


def transcribe(api, model, wav_path, report):
    with wave.open(str(wav_path), "rb") as wav:
        if (wav.getnchannels(), wav.getsampwidth(), wav.getframerate()) != (1, 2, SAMPLE_RATE):
            raise ValueError("Expected a mono 16 kHz PCM16 WAV.")
        remaining = wav.getnframes()
        if not remaining:
            raise ValueError("The WAV contains no samples.")
        report["samples"] = remaining
        error = c.create_string_buffer(1024)
        context = api.tinyasr_file_new(model, b"fa", 0, error, len(error))
        if not context:
            raise ValueError(f"File context: {error.value.decode()}")
        report["contexts_opened"] += 1
        try:
            words = []
            while remaining:
                count = min(remaining, 4096)
                data = wav.readframes(count)
                if len(data) != count * 2:
                    raise ValueError("Truncated PCM data.")
                pcm = (c.c_int16 * count).from_buffer_copy(data)
                samples = (c.c_float * count)(*(value / 32768.0 for value in pcm))
                api.tinyasr_file_push(context, samples, count)
                drain(api, context, words)
                remaining -= count
            api.tinyasr_file_finish(context)
            drain(api, context, words)
            return words
        finally:
            api.tinyasr_file_free(context)
            report["contexts_released"] += 1


def run(args, report):
    api = bind_native(args.dll)
    report["abi"] = api.tinyasr_version()
    error = c.create_string_buffer(1024)
    model = api.tinyasr_load_file(
        str(args.model.resolve()).encode(), str(args.vad.resolve()).encode(), error, len(error)
    )
    if not model:
        raise ValueError(f"Model load: {error.value.decode()}")
    report["models_opened"] += 1
    try:
        languages = [api.tinyasr_lang(model, i).decode() for i in range(api.tinyasr_lang_count(model))]
        report["languages"] = languages
        if "fa" not in languages:
            raise ValueError("The selected model does not support fa.")
        words = transcribe(api, model, args.wav, report)
        report["words"] = words
        report["text"] = "".join(
            ("" if i == 0 or word.get("join") else " ") + word["text"]
            for i, word in enumerate(words)
        )
        if not report["text"].strip():
            raise ValueError("No speech was recognized.")
    finally:
        api.tinyasr_free(model)
        report["models_released"] += 1


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("wav", type=Path, nargs="?", default=FIXTURE)
    parser.add_argument("--dll", type=Path, default=DLL, help="Staged native library.")
    parser.add_argument("--expected", help="Reference words for a custom WAV.")
    parser.add_argument("--model", type=Path, default=MODELS / "model.tzf")
    parser.add_argument("--vad", type=Path, default=MODELS / "silero_vad.onnx")
    args = parser.parse_args()
    report = dict(models_opened=0, models_released=0, contexts_opened=0, contexts_released=0)
    try:
        run(args, report)
        for key, path in (("dll", args.dll), ("model", args.model), ("vad", args.vad), ("wav", args.wav)):
            with path.open("rb") as data:
                report[key + "_sha256"] = hashlib.sha256(data.read()).hexdigest()
        expected = args.expected
        if expected is None and args.wav.resolve() == FIXTURE.resolve():
            expected = REFERENCE
        if expected is not None:
            # Compare words while retaining the original punctuation in the report.
            actual = report["text"].translate(str.maketrans("", "", "،,."))
            report["reference"] = expected
            report["reference_match"] = actual.split() == expected.split()
            if not report["reference_match"]:
                raise ValueError("Transcript differs from the reference words.")
    except (OSError, ValueError, wave.Error, EOFError, AttributeError) as error:
        report["error"] = str(error)
    print(json.dumps(report, ensure_ascii=False))
    return int("error" in report)


if __name__ == "__main__":
    sys.exit(main())
