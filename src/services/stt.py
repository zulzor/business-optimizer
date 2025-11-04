import io
import os

import soundfile as sf
import torch
from transformers import pipeline

_ASR_PIPE = None


def _should_disable_ai() -> bool:
    return os.getenv("DISABLE_AI", "0") not in (None, "", "0", "false", "False", "FALSE")


def _get_asr_pipe():
    global _ASR_PIPE
    if _ASR_PIPE is None:
        device = 0 if torch.cuda.is_available() else -1
        try:
            _ASR_PIPE = pipeline(
                "automatic-speech-recognition",
                model="openai/whisper-base",
                device=device,
            )
        except Exception as exc:
            print(
                f"Could not initialize ASR pipeline on device {device}. Falling back to CPU. Error: {exc}"
            )
            _ASR_PIPE = pipeline(
                "automatic-speech-recognition",
                model="openai/whisper-base",
            )
    return _ASR_PIPE


def transcribe(audio_bytes: bytes) -> str:
    """Return a transcription for the provided audio bytes.

    When the environment variable ``DISABLE_AI`` is set (to any truthy value)
    the function skips heavy model loading and returns an empty string.
    """
    if _should_disable_ai():
        return ""

    try:
        audio_data, samplerate = sf.read(io.BytesIO(audio_bytes))
        asr_pipe = _get_asr_pipe()
        prediction = asr_pipe({"raw": audio_data, "sampling_rate": samplerate})
        return prediction.get("text", "")
    except Exception as exc:
        print(f"Error during transcription: {exc}")
        return ""
