# Building Briar Cottage voices

The shipped Ogg files contain original phoneme performances generated offline with Kokoro. The player decodes recordings only; it does not load a model or require a network connection. These are character-inspired performances, not copies of the television actors' recordings.

## Runtime contract

Six mono, 24 kHz banks live in `Assets/Resources/BriarSpeech`: Sorrel, Clover, Lyric, Pip, Marigold and Chime. Each contains exactly 48 slots of 48,000 samples (96 seconds including padding). Every expression has three variations. The order must match `OrchardVoice.Line`:

`Hello, Answer, Tease, Laugh, Admire, Glad, Protest, Grumble, Sorry, Quiet, Curious, Rest, Gather, Taste, Lesson, Trade`.

Unity must import each bank with **Decompress On Load**. The runtime reads from exact two-second boundaries, trims trailing silence with a short release, and measures the decoded envelope for mouth motion. It reuses trimmed clips across scene loads. Simulation speed selects shorter reactions; it does not pitch-shift the voices. Dialogue pauses and resumes with the clock, while an explicit greeting preview works while paused.

Sorrel, Clover and Lyric are the Pegasus, Earth pony and Unicorn resident profiles. Pip, Marigold and Chime are distinct market keepers. Their exact style mixtures, phoneme scripts, expression controls and processing live in `make_briar_voices.py`. No source show/game recording or voice-cloning encoder is supplied to that script.

## Verified model inputs

Use the following original source:

- Repository: [onnx-community/Kokoro-82M-v1.0-ONNX](https://huggingface.co/onnx-community/Kokoro-82M-v1.0-ONNX).
- Pinned revision: `1939ad2a8e416c0acfeecc08a694d14ef25f2231`.
- Model: `onnx/model.onnx`, 325,532,232 bytes, SHA-256 `8fbea51ea711f2af382e88c833d9e288c6dc82ce5e98421ea61c058ce21a34cb`.
- Tokenizer: `tokenizer.json`, SHA-256 `77a02c8e164413299b4b4c403b14f8e0e1c1b727db4d46a09d6327b861060a34`.
- Styles under `voices/`: af_bella, af_sarah, bf_emma, af_heart, af_nicole, am_puck, am_fenrir, af_sky, jf_tebukuro, af_kore and bf_isabella, with the original `.bin` extension.

`briar_voice_model.json` records every input size, local SHA-256 and original source identifier, independently checked against the pinned repository. Check existing files as well as newly downloaded files before a bake. Never treat a download skipped because a file exists as an integrity check.

The [pinned ONNX model card](https://huggingface.co/onnx-community/Kokoro-82M-v1.0-ONNX/blob/1939ad2a8e416c0acfeecc08a694d14ef25f2231/README.md) declares Apache-2.0 and identifies [hexgrad/Kokoro-82M](https://huggingface.co/hexgrad/Kokoro-82M) as its base. The base model card also declares Apache-2.0 and contains training-data attributions. The pinned conversion has no separate LICENSE file; preserve its model card and the input provenance when redistributing model files. No weights are included in this game repository.

## Reproduction

The verified environment was Python 3.12.3, NumPy 2.2.6, SciPy 1.16.3, pyworld 0.3.5, ONNX 1.20.1, ONNX Runtime 1.22.1, setuptools 80.9.0 (required by pyworld) and FFmpeg 6.1.1 with libvorbis. Use `briar_voice_requirements.txt` in an isolated environment, and verify `onnxruntime.__version__` before starting. The original host's base environment exposed an older runtime; the successful bake used the 1.22.1 package overlay.

After obtaining the host's required resource allocation, run from a disposable output directory:

```bash
OPENBLAS_NUM_THREADS=1 OMP_NUM_THREADS=1 \
python /path/to/The-Ponies-2021/Tools/make_briar_voices.py /path/to/verified-model
```

The current directory receives `Assets/Resources/BriarSpeech`. The command overwrites matching output banks. Optional character names after the model path restrict which banks are generated. CPU inference uses two intra-op threads and one inter-op thread.

The script makes a temporary model copy that controls the predicted vocal fundamental before synthesis, while preserving the original model bytes. It blends styles, adjusts timing and pitch within bounded ranges, filters and levels audio, fades the edges and pads each slot. Long forms use tempo compression rather than a hard crop. Exact compressed-byte reproducibility is not promised across different hardware, inference versions or encoders; preserve the verified shipped banks.

## Acceptance

The December 14 audit decoded every one of the 288 shipped takes. All decoded banks contain exactly 2,304,000 finite samples. Every take is non-silent, no sample reaches 0.999 absolute amplitude, and every slot has at least 0.848 seconds of trailing quiet. The maximum final-50-ms amplitude was 0.000104, with maximum adjacent-slot boundary jump 0.000090. These checks establish correct indexing, useful signal and clean separation, not a listening-quality verdict.

The former two Flite banks were also non-silent and unclipped. The new set expands from 72 takes across two voices to 288 across six independently mixed voices; numerical amplitude checks alone do not prove acting quality or likeness. Assess those through playback in the game.

Unity acceptance includes decoding all six banks, greeting previews without clock advancement, distinct actual market dialogue, playback pitch within 0.99 to 1.01, pause/resume and cancellation. The complete PlayMode suite also covers existing saves, household creation, needs, building, routines, learning, market transactions and interface behavior.

| Bank | Bytes | SHA-256 |
| --- | ---: | --- |
| Sorrel | 261849 | 194f50f1e0a01cc622f558dde734d403cf3b739b9720546b74c340fc4f7236cc |
| Clover | 323720 | 8f7988a9b76abae61f9135796d0579bcdfdac5fbcc0e48b1823881630792312f |
| Lyric | 299259 | 3b1bf4f9483c2e7721a8ce7dfa04f3b91a1256e8f7f895ffdbf018abf66f64fc |
| Pip | 257330 | 3b27f360d41b0c11e86f791dfe980723e0fe688eff4b9d48433764660a10cb4b |
| Marigold | 306916 | 64ec3ea9b81d97a028a59e64960ca3d140dd4f7f465ac865a15e32f3aab66ada |
| Chime | 296844 | f4f7dbfe32c0f4652797976b7de70fc68169826e9945e0997ec347f69de89990 |
