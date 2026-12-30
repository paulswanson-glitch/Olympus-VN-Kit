// Everything about one playing of the story: where it is, who is on, what has been given and felt. A save is this, as JSON.
#nullable enable
using System;
using System.Collections.Generic;
using System.Text.Json;

namespace Olympus.Kits.VN;

public enum Resting { Line, Choice, Ask, Wait, Event, Read, End }

public sealed class OnStage
{
    public string who = "", mood = "";
    public CharacterPlace place;
}

public sealed class Said
{
    public string speaker = "", text = "";
}

public sealed class StoryState : IStoryFacts
{
    public string card = "";
    public int page = -1;
    /// <summary>Directions still to be done before the line (or after the choice) now under way.</summary>
    public List<string> todo = new();
    /// <summary>The card gone to once todo is done (a choice was made); empty: this one goes on.</summary>
    public string then = "";
    /// <summary>The line of this page is still to be said, once todo is done.</summary>
    public bool lineDue;

    public Resting resting = Resting.Line;
    /// <summary>What it is resting on: the variable asked for, the event, the item read, the ending.</summary>
    public string about = "", question = "";
    public float seconds;

    public string speaker = "", text = "", voice = "";
    public string background = "", music = "", picture = "";
    public List<OnStage> stage = new();

    public string playerName = "";
    public Dictionary<string, double> variables = new(), affection = new();
    public Dictionary<string, int> items = new(), quests = new();
    public HashSet<string> introduced = new(), facts = new(), notes = new(), pictures = new(), cards = new();
    public List<Said> history = new();
    public float played;

    private static readonly JsonSerializerOptions Options = new() { IncludeFields = true };
    public string ToJson() => JsonSerializer.Serialize(this, Options);
    public static StoryState? FromJson(string json)
    {
        if (json.Length == 0) return null;
        try { return JsonSerializer.Deserialize<StoryState>(json, Options); }
        catch (JsonException) { return null; }
    }

    public static StoryState New(StoryData data)
    {
        var s = new StoryState { playerName = data.Rules.playerName };
        foreach (Variable v in data.Variables) s.variables[v.id] = v.value;
        foreach (Character c in data.Characters)
        {
            s.affection[c.id] = c.affection;
            if (!c.unknown) s.introduced.Add(c.id);
        }
        return s;
    }

    public OnStage? On(string who) => stage.Find(o => o.who == who);

    public double Variable(string name) => variables.GetValueOrDefault(name);
    public double Ask(string question, string[] about) => question switch
    {
        "has" => items.GetValueOrDefault(about[0]),
        "affection" => affection.GetValueOrDefault(about[0]),
        "quest" => quests.GetValueOrDefault(about[0]),
        "met" => introduced.Contains(about[0]) ? 1 : 0,
        "knows" => about.Length > 1 && facts.Contains(about[0] + "/" + about[1]) ? 1 : 0,
        "seen" => cards.Contains(about[0]) ? 1 : 0,
        "note" => notes.Contains(about[0]) ? 1 : 0,
        "picture" => pictures.Contains(about[0]) ? 1 : 0,
        _ => 0,
    };
}
