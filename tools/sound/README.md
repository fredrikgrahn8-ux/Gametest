# tools/sound

Makes the game's sound layers and measures them. Where every recording comes from is in `client/sounds/SOURCES.md`.

- `make.py`: makes `client/sounds/*.wav`, `*.ogg` and `levels.tsv`, and pictures of them when asked. The recordings lie in a folder for
  each source: `kenney-impact`, `kenney-rpg`, `bb-mechanisms`, `bb-toolbox`, `bb-fans`, `firearm`, `commons-howling-wind`,
  `archive-rain-bcn`.
- `snd.py`: reads and writes sound through the system's libsndfile, measures loudness (ITU-R BS.1770) and true peak, and draws a
  waveform over a spectrogram.
- `measure.py`: the same measures and picture for a finished recording, as the bench's evening.

They read and write only in this repository, in `~/.cache/gametest-work` and in the machine's temporary folder (`tools/tool_paths.py`).

After a new file, `godot --headless --path client --import` writes its `.import`; a loop needs `loop=true` there (a test asks for it).
