# Original character recordings

Original character appearance IDs 1–6 select their own German voice bank. Appearance 0 preserves the existing custom pony voices. Changing a character appearance stops the previous voice and refreshes the bank; a species match alone never selects an original character's recording.

Private recordings are read from `Application.dataPath/Content/OriginalVoices/de/voicepack.json`. The installed Content junction retains this data across game releases. Original episode recordings and derived WAV files are not included in Resources, builds, or the public repository.

A schema-one manifest contains language `de` and a `clips` array. Each entry has `appearance`, the exact `OrchardVoice.Line` name in `line`, a local WAV basename in `file`, and its complete SHA-256 in `sha256`. The loader accepts bounded mono PCM16 WAV files at 16–48 kHz, verifies their hashes, and derives the mouth envelope from the actual playback samples. It preserves recorded pitch and speed. It rejects missing, changed, malformed, silent, or out-of-range data.

Only an expression explicitly present in that character bank can play in a conversation or an action. Missing expressions stay silent. The explicit voice preview can choose an available greeting, answer, happy reaction, admiration, or question from the selected character. Host voices and appearance-zero custom pony voices retain their existing behavior.

The private pack's `provenance.json` records the source episode/audio and excerpt hashes, source times, scene frames, transcript evidence, trims, and processing. Each pack records its own scene, transcript and listening review status. A bank with only selected reactions is not a complete character dialogue library; available expressions are exactly those listed in its manifest.
