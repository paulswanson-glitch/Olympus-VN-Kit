# VN Kit for Olympus

A kit for making visual novels in Olympus, and a short one made with it: **The Midnight Platform**.

- The kit is `Kits/VN`. How to use it is the manual's page, *The visual novel kit* (`docs/manual/kits/visual-novel.md` in Olympus).
- The story's words are in `Assets/Story/The Midnight Platform.twt`. Open it in TheWriteTool to change them; save, and they come in again.
- Its staging (looks, sounds, the coffee, the train) is in `Data/VN/Cards.json`, edited in **Tools > VN Studio**.
- Characters, places, sounds, items and the rest are in **Window > Data Editor**.

The pictures and sounds are stand-ins, made by `Tools/make_art.py` and `Tools/make_sounds.py`. Put real ones over the
files of the same name.

It needs an Olympus from 2026-12-30 or later, which has the VN kit and its engine parts.

## The features, and where the demo uses them

| Feature | Where |
| --- | --- |
| Title, options, saving, stepping back, history, skip, auto | Everywhere |
| Narration, speakers, name colors, looks | Every card |
| Characters coming and going | Maya on line 3 and off at the end; Julian on line 6 |
| `????` until introduced | Julian, until Maya says his name |
| One choice, two ways that meet again | Coffee, or waiting outside |
| Affection, an item | Accepting the coffee |
| Facts on the Cast screen, the Journal | Julian's coffee and his shift; the delay, the flood |
| Music, sounds, shake, flash, a gallery picture | Rain throughout; the train coming in |
| A named ending | The 11:48 |
| In the kit, not in this story | Typing a name, variables and conditions, voices, something to read, minigame events |
