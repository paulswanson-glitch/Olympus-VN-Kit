// Looks the whole story over for mistakes before anyone plays it: names that lead nowhere, cards nobody can reach, directions
// that cannot be read. The VN Studio window shows what it finds.
#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace Olympus.Kits.VN;

public readonly record struct StoryProblem(string Card, int Line, string What, bool Serious);

public static class StoryCheck
{
    public static List<StoryProblem> Look(StoryData data)
    {
        var found = new List<StoryProblem>();
        if (data.Cards.Count == 0) { found.Add(new StoryProblem("", 0, "There are no cards yet. Put a .twt story in Assets, or press New card.", true)); return found; }

        var plain = new HashSet<string>();
        var leads = new Dictionary<string, List<string>>();
        foreach (Card card in data.Cards)
        {
            var to = leads[card.id] = new List<string>();
            void Say(int line, string what, bool serious = true) => found.Add(new StoryProblem(card.id, line, what, serious));
            void Lead(int line, string next, string from)
            {
                if (next.Length == 0) return;
                if (StoryData.Find(data.Cards, next) == null) Say(line, $"{from} leads to '{next}', which is not a card.");
                else to.Add(next);
            }
            void Directed(int line, string text)
            {
                try
                {
                    Direction d = Direction.Read(text);
                    if (d.If.Length > 0) Condition.Work(d.If, new Asked(data));
                    if (d.Name == "set") Condition.Work(d.Rest[(d.Rest.IndexOf('=') + 1)..], new Asked(data));
                    if (Unknown(data, d) is { } wrong) Say(line, $"'{text}': {wrong}");
                    if (d.Name == "jump") Lead(line, d.Word(0), "jump");
                    if (d.Name == "show" && data.Who(d.Word(0)) is { } shown && !shown.looks.Exists(l => l.picture.Length > 0) && plain.Add(shown.id))
                        Say(line, $"{StoryData.NameOf(shown.name, shown.id)} has no picture yet: a plain figure stands in.", false);
                }
                catch (FormatException e) { Say(line, e.Message); }
            }

            if (card.background.Length > 0 && !Has(data, "Backgrounds", card.background)) Say(0, $"There is no background '{card.background}'.");
            if (card.music.Length > 0 && !Has(data, "Sounds", card.music)) Say(0, $"There is no sound '{card.music}'.");
            for (int i = 0; i < card.pages.Count; i++)
            {
                CardPages page = card.pages[i];
                foreach (string line in page.directions) Directed(i + 1, line);
                if (Direction.Inside(page.text) is { } inside) { Directed(i + 1, inside); continue; }
                if (page.voice.Length > 0 && !Has(data, "Sounds", page.voice)) Say(i + 1, $"There is no sound '{page.voice}'.");
                if (page.speaker.Length == 0) continue;
                if (data.Who(page.speaker) is not { } who) Say(i + 1, $"'{page.speaker}' is not in Characters: shown as a plain name.", false);
                else if (page.mood.Length > 0 && !HasMood(who, page.mood)) Say(i + 1, $"{StoryData.NameOf(who.name, who.id)} has no look '{page.mood}'.", false);
            }
            bool wayOn = card.choices.Count == 1 && card.choices[0].text.Trim().Length == 0;
            foreach (CardChoices choice in card.choices)
            {
                string words = StoryRunner.ChoiceText(choice, out string condition);
                string named = words.Length > 0 ? $"The choice \"{words}\"" : "The way on";
                if (words.Length == 0 && !wayOn) Say(card.pages.Count, "A choice has no words.");
                if (choice.next.Length == 0) Say(card.pages.Count, $"{named} leads nowhere: the story ends there.", false);
                Lead(card.pages.Count, choice.next, named);
                foreach (string line in choice.directions) Directed(card.pages.Count, line);
                try { if (condition.Length > 0) Condition.Work(condition, new Asked(data)); }
                catch (FormatException e) { Say(card.pages.Count, e.Message); }
            }
            Lead(card.pages.Count, card.next, "Next");
        }

        var reached = new HashSet<string>();
        var going = new Queue<string>();
        going.Enqueue(data.FirstCard());
        while (going.TryDequeue(out string? at))
            if (reached.Add(at) && leads.TryGetValue(at, out List<string>? on)) foreach (string next in on) going.Enqueue(next);
        foreach (Card card in data.Cards.Where(c => !reached.Contains(c.id))) found.Add(new StoryProblem(card.id, 0, "Nothing leads to this card.", false));
        return found.OrderByDescending(p => p.Serious).ToList();
    }

    public static bool HasMood(Character who, string mood) => who.looks.Exists(l => string.Equals(l.mood, mood, StringComparison.OrdinalIgnoreCase));

    public static bool Has(StoryData data, string table, string id) => table switch
    {
        "Characters" => data.Who(id) != null,
        "Backgrounds" => StoryData.Find(data.Backgrounds, id) != null,
        "Sounds" => StoryData.Find(data.Sounds, id) != null,
        "Items" => StoryData.Find(data.Items, id) != null,
        "Quests" => StoryData.Find(data.Quests, id) != null,
        "Notes" => StoryData.Find(data.Notes, id) != null,
        "Gallery" => StoryData.Find(data.Gallery, id) != null,
        "Variables" => StoryData.Find(data.Variables, id) != null,
        "Cards" => StoryData.Find(data.Cards, id) != null,
        _ => table == id,
    };

    // What the first word names, or what is wrong with it.
    private static string? Unknown(StoryData data, Direction d)
    {
        Direction.Kind kind = Direction.KindOf(d.Name)!;
        if (kind.Tables.Length == 0) return null;
        string first = d.Name == "set" ? d.Rest[..d.Rest.IndexOf('=')].TrimEnd('+', '-', ' ') : d.Word(0);
        string[] any = kind.Tables[0].Split('|');
        if (d.Name == "music" && first == "off") return null;
        if (!any.Any(t => Has(data, t, first))) return $"'{first}' is not in {any[0]}.";
        if (d.Name == "jump") return null;
        if (any[0] != "Characters" || data.Who(first) is not { } who) return null;
        string mood = d.Name == "mood" ? d.Word(1) : d.Name == "show" ? d.Words.Skip(1).LastOrDefault(w => StoryRunner.Place(w) == null) ?? "" : "";
        if (mood.Length > 0 && !HasMood(who, mood)) return $"{StoryData.NameOf(who.name, who.id)} has no look '{mood}'.";
        if (d.Name == "fact" && !who.facts.Exists(f => f.id == d.Word(1))) return $"{StoryData.NameOf(who.name, who.id)} has no fact '{d.Word(1)}'.";
        return null;
    }

    // Asks nothing of a game: only that every name in a condition is a real one.
    private sealed class Asked : IStoryFacts
    {
        private readonly StoryData _data;
        public Asked(StoryData data) => _data = data;
        public double Variable(string name) => Has(_data, "Variables", name) ? 0 : throw new FormatException($"'{name}' is not in Variables.");
        public double Ask(string question, string[] about)
        {
            string table = question switch { "has" => "Items", "quest" => "Quests", "seen" => "Cards", "note" => "Notes", "picture" => "Gallery", _ => "Characters" };
            return Has(_data, table, about[0]) ? 0 : throw new FormatException($"'{about[0]}' is not in {table}.");
        }
    }
}
