// A stage direction: one thing the story does, written as a line. "show maya worried left", "music rain", "give coffee".
// They go in a page's or a choice's Directions, or in the story's own text between << and >>.
#nullable enable
using System;
using System.Collections.Generic;

namespace Olympus.Kits.VN;

public sealed class Direction
{
    /// <summary>One kind of direction: what it is called, what follows it, and what it does. The editor lists these.</summary>
    public sealed record Kind(string Name, string Form, string About, int Least, params string[] Tables);

    // Tables: what each word after the name must be a row of ("" for anything).
    public static readonly Kind[] Kinds =
    {
        new("show", "show who [mood] [left|center|right]", "A character comes on, or changes look or place.", 1, "Characters"),
        new("hide", "hide who|all", "A character goes.", 1, "Characters|all"),
        new("mood", "mood who look", "A character's look changes.", 2, "Characters"),
        new("background", "background place [cut]", "The picture behind changes: fading, or at once with cut.", 1, "Backgrounds"),
        new("picture", "picture which|off", "A full-screen picture, kept in the gallery; off takes it away.", 1, "Gallery|off"),
        new("music", "music which|stop", "Music plays, over and over.", 1, "Sounds|stop"),
        new("sound", "sound which", "A sound is heard once.", 1, "Sounds"),
        new("shake", "shake [seconds]", "The screen shakes.", 0),
        new("flash", "flash [white|red|black]", "The screen flashes.", 0),
        new("wait", "wait seconds", "Nothing happens for a moment.", 1),
        new("set", "set variable = sum", "A variable changes: set courage = courage + 1.", 1, "Variables"),
        new("affection", "affection who +2", "What a character feels goes up or down.", 2, "Characters"),
        new("introduce", "introduce who", "The player learns a character's name.", 1, "Characters"),
        new("fact", "fact who which", "Something about a character is added to the Cast screen.", 2, "Characters"),
        new("give", "give item", "The player gets an item.", 1, "Items"),
        new("take", "take item", "The player loses an item.", 1, "Items"),
        new("read", "read item", "An item's pages are opened to read.", 1, "Items"),
        new("quest", "quest which stage", "The Journal's thread moves to a stage (1 is the first).", 2, "Quests"),
        new("note", "note which", "An entry is added to the Journal.", 1, "Notes"),
        new("ask", "ask name|variable \"Question?\"", "The player types their name, or a number for a variable.", 2, "Variables|name"),
        new("jump", "jump card [if condition]", "The story goes to another card.", 1, "Cards"),
        new("event", "event name", "The game's own code is told, and says when to go on: a minigame.", 1),
        new("ending", "ending \"Name\"", "The story ends here.", 0),
    };

    public string Name { get; }
    public string[] Words { get; }
    /// <summary>Everything after the name, as written.</summary>
    public string Rest { get; }
    /// <summary>What must hold for it to happen ("... if courage > 2"); empty: always.</summary>
    public string If { get; }

    private Direction(string name, string[] words, string rest, string condition) { Name = name; Words = words; Rest = rest; If = condition; }

    public string Word(int index, string otherwise = "") => index < Words.Length ? Words[index] : otherwise;

    public static Kind? KindOf(string name) => Array.Find(Kinds, k => k.Name == name);

    /// <summary>Reads one. A FormatException says what is wrong with it.</summary>
    public static Direction Read(string line)
    {
        string text = Inside(line) ?? line.Trim();
        // "... if condition" at the end, outside quotes.
        string condition = "";
        bool quoted = false;
        for (int i = 0; i < text.Length; i++)
        {
            if (text[i] == '"') quoted = !quoted;
            if (quoted || i + 4 > text.Length || !text.AsSpan(i, 4).Equals(" if ", StringComparison.OrdinalIgnoreCase)) continue;
            condition = text[(i + 4)..].Trim();
            text = text[..i].Trim();
            break;
        }
        if (quoted) throw new FormatException($"A quotation mark is not closed: {line}");
        int space = text.IndexOfAny(new[] { ' ', '\t' });
        string name = (space < 0 ? text : text[..space]).ToLowerInvariant(), rest = space < 0 ? "" : text[space..].Trim();
        Kind kind = KindOf(name) ?? throw new FormatException(name.Length == 0 ? "A direction is empty." : $"There is no direction '{name}'.");
        string[] words = Split(rest);
        if (words.Length < kind.Least) throw new FormatException($"'{text}' is not finished. It is written: {kind.Form}");
        if (name == "set" && rest.IndexOf('=') < 1) throw new FormatException($"'{text}' has no '='. It is written: {kind.Form}");
        return new Direction(name, words, rest, condition);
    }

    /// <summary>What is between &lt;&lt; and &gt;&gt;, when a line of the story is a direction; else null.</summary>
    public static string? Inside(string line)
    {
        string t = line.Trim();
        return t.Length >= 4 && t.StartsWith("<<", StringComparison.Ordinal) && t.EndsWith(">>", StringComparison.Ordinal) ? t[2..^2].Trim() : null;
    }

    private static string[] Split(string text)
    {
        var words = new List<string>();
        for (int i = 0; i < text.Length;)
        {
            if (char.IsWhiteSpace(text[i])) { i++; continue; }
            int from = i;
            if (text[i] == '"')
            {
                int end = text.IndexOf('"', i + 1);
                words.Add(text[(i + 1)..end]);
                i = end + 1;
                continue;
            }
            while (i < text.Length && !char.IsWhiteSpace(text[i])) i++;
            words.Add(text[from..i]);
        }
        return words.ToArray();
    }
}
