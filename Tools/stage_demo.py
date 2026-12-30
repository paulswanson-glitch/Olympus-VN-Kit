"""Puts the demo's staging on the story's cards: who stands where, looks, sounds, the coffee. The words are the story's own
(Assets/Story/The Midnight Platform.twt) and are not touched. Run once the story has come in; VN Studio does the same by
hand.   python Tools/stage_demo.py"""
import json, os
FILE = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "Data", "VN", "Cards.json")
data = json.load(open(FILE, encoding="utf-8"))
card = {c["id"]: c for c in data["rows"]}
def line(where, starts, *directions, mood=""):
    found = [p for p in card[where]["pages"] if p["text"].startswith(starts)]
    assert len(found) == 1, (where, starts)
    found[0]["directions"], found[0]["mood"] = list(directions), mood
def choice(starts, *directions):
    found = [c for c in card["the_midnight_platform"]["choices"] if c["text"].startswith(starts)]
    assert len(found) == 1, starts
    found[0]["directions"] = list(directions)
first, last = "the_midnight_platform", "right_on_time"
card[first]["music"] = "rain"
line(first, "Did I read", "show maya left", mood="worried")
line(first, '"Attention', "sound chime", "quest last_train 1")
line(first, "Indefinitely?", mood="surprised")
line(first, "They can when", "show julian right", "note flood", mood="calm")
line(first, "Oh! Sorry", mood="surprised")
line(first, "You look like", mood="smile")
choice("Yes, please", "affection julian +2", "give thermos")
choice("No thanks", "affection julian -1")
line("yes_please", "Yes, please", mood="happy")
line("yes_please", "Good choice", "fact julian coffee", mood="smile")
line("no_thanks", "No thanks", mood="worried")
line("no_thanks", "Suit yourself", mood="calm")
line(last, "The wind", "sound wind", "shake 0.4")
line(last, "So... how long", mood="calm")
line(last, "That's because", "fact julian shift", mood="calm")
line(last, "Wait", "sound horn", mood="surprised")
line(last, "Right on time", mood="smile")
line(last, "A blinding", "sound train", "flash white", "shake 1.2", "picture the_1148", "quest last_train 2")
line(last, "Thank goodness", "picture off", "introduce julian", mood="happy")
line(last, "Anytime", mood="smile")
line(last, "The doors", "sound doors", "hide maya")
card[last]["ending"] = "The 11:48"
json.dump(data, open(FILE, "w", encoding="utf-8", newline="\n"), indent=2, ensure_ascii=False)
print("Staged.")
