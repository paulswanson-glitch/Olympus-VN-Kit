// Plays the story: goes through the cards, does their directions, and rests wherever the player has something to do (read a
// line, choose, answer). Plain logic with no engine in it: the screens show State, and call Next, Choose, Answer or Back.
#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Olympus.Kits.VN;

/// <summary>Something to be seen or heard once, as it happens (never again when a save is loaded).</summary>
public readonly record struct Happening(string Kind, string What = "", float Amount = 0f);

/// <summary>A choice as it is offered: greyed when Allowed is false.</summary>
public readonly record struct Offer(int Index, string Text, bool Allowed);

public sealed class StoryRunner
{
    private const int MostBack = 200, MostHistory = 300;
    private static readonly Regex WithMood = new(@"^([^:.!?<>]{1,40}?)\s*\(([^():]{1,24})\):\s*(.+)$", RegexOptions.Singleline | RegexOptions.CultureInvariant);

    private readonly StoryData _data;
    private readonly List<string> _before = new(); // the state at each rest gone by, for Back

    public StoryState State { get; private set; }
    /// <summary>What has happened since they were last taken: sounds, shakes, things given.</summary>
    public List<Happening> Happened { get; } = new();
    /// <summary>What went wrong in the story's own directions, for whoever is making it.</summary>
    public event Action<string>? Problem;

    public StoryRunner(StoryData data, StoryState state) { _data = data; State = state; }

    public static StoryRunner New(StoryData data, string card = "")
    {
        var runner = new StoryRunner(data, StoryState.New(data));
        runner.Enter(card.Length > 0 ? card : data.FirstCard());
        runner.Go();
        return runner;
    }

    public Card? Card => StoryData.Find(_data.Cards, State.card);
    public bool CanGoBack => _before.Count > 0;
    /// <summary>What this line is called in the record of what has been read.</summary>
    public string LineKey => State.card + "/" + State.page.ToString(CultureInfo.InvariantCulture);

    // --- What the player does --------------------------------------------------------------

    /// <summary>On from a line, a wait, an event done or something read. Does nothing while a choice or an answer is wanted.</summary>
    public void Next()
    {
        if (State.resting is Resting.Choice or Resting.Ask or Resting.End) return;
        Remember();
        Go();
    }

    public bool Choose(int index)
    {
        if (State.resting != Resting.Choice || Card is not { } card || index < 0 || index >= card.choices.Count || !Allowed(card.choices[index])) return false;
        Remember();
        CardChoices choice = card.choices[index];
        AddHistory("", "> " + Words(ChoiceText(choice, out _)));
        Take(choice);
        Go();
        return true;
    }

    /// <summary>What was typed: a name, or a number for a variable. False if it will not do.</summary>
    public bool Answer(string typed)
    {
        typed = typed.Trim();
        if (State.resting != Resting.Ask || typed.Length == 0) return false;
        double number = 0;
        bool name = State.about == "name";
        if (!name && !double.TryParse(typed, NumberStyles.Float, CultureInfo.InvariantCulture, out number)) return false;
        Remember();
        if (name) State.playerName = typed; else State.variables[State.about] = number;
        Go();
        return true;
    }

    /// <summary>Back to the rest before, with everything as it was then: a choice can be made again.</summary>
    public bool Back()
    {
        while (_before.Count > 0)
        {
            StoryState? was = StoryState.FromJson(_before[^1]);
            _before.RemoveAt(_before.Count - 1);
            if (was == null || was.resting is Resting.Wait or Resting.Event) continue; // nothing to see there
            was.played = State.played;
            State = was;
            Happened.Clear();
            return true;
        }
        return false;
    }

    /// <summary>To a card at once, keeping everything else (the editor's Play From Here, or the game's own code).</summary>
    public bool JumpTo(string card)
    {
        if (StoryData.Find(_data.Cards, card) == null) return false;
        Remember();
        State.todo.Clear();
        State.then = "";
        State.lineDue = false;
        Enter(card);
        Go();
        return true;
    }

    /// <summary>The choices to offer now.</summary>
    public List<Offer> Offers()
    {
        var offers = new List<Offer>();
        if (State.resting == Resting.Choice && Card is { } card) Offers(card, offers);
        return offers;
    }

    private void Offers(Card card, List<Offer> offers)
    {
        for (int i = 0; i < card.choices.Count; i++)
        {
            bool allowed = Allowed(card.choices[i]);
            if (allowed || card.choices[i].showLocked) offers.Add(new Offer(i, Words(ChoiceText(card.choices[i], out _)), allowed));
        }
    }

    // --- Going through it ------------------------------------------------------------------

    private void Remember()
    {
        _before.Add(State.ToJson());
        if (_before.Count > MostBack) _before.RemoveAt(0);
    }

    private void Enter(string id)
    {
        State.card = id;
        State.page = -1;
        if (StoryData.Find(_data.Cards, id) is not { } card) { Wrong($"There is no card '{id}'."); return; }
        State.cards.Add(id);
        if (card.background.Length > 0) State.background = card.background;
        if (card.music.Length > 0) State.music = card.music;
    }

    // Until there is something for the player to do.
    private void Go()
    {
        for (int steps = 0; steps < 10_000; steps++)
        {
            if (State.todo.Count > 0)
            {
                string line = State.todo[0];
                State.todo.RemoveAt(0);
                if (Do(line)) return;
                continue;
            }
            if (State.then.Length > 0) { string to = State.then; State.then = ""; Enter(to); continue; }
            if (Card is not { } card) { End(""); return; }
            if (State.lineDue)
            {
                State.lineDue = false;
                Say(card.pages[Math.Clamp(State.page, 0, card.pages.Count - 1)]);
                // The last line and the choices are shown together.
                State.resting = State.page >= card.pages.Count - 1 && Choosing(card) ? Resting.Choice : Resting.Line;
                return;
            }
            if (++State.page < card.pages.Count)
            {
                CardPages page = card.pages[State.page];
                State.todo.AddRange(page.directions);
                if (Direction.Inside(page.text) is { } inside) State.todo.Add(inside);
                else State.lineDue = page.text.Length > 0;
                continue;
            }
            State.page = card.pages.Count;
            if (Choosing(card)) { State.resting = Resting.Choice; return; }
            // One choice with nothing on it is only the way on.
            if (card.choices.Count == 1 && ChoiceText(card.choices[0], out _).Length == 0 && Allowed(card.choices[0])) { if (!Take(card.choices[0])) return; continue; }
            if (card.next.Length > 0) { Enter(card.next); continue; }
            End(card.ending);
            return;
        }
        Wrong($"The story goes round and round at card '{State.card}' with nothing for the player to do.");
        End("");
    }

    // False: it leads nowhere, so the story has ended.
    private bool Take(CardChoices choice)
    {
        State.todo.AddRange(choice.directions);
        State.then = choice.next;
        if (choice.next.Length > 0) return true;
        if (choice.directions.Count > 0) { State.page = Card?.pages.Count ?? 0; State.todo.Add("ending"); return true; }
        if (State.resting == Resting.Choice) { State.todo.Add("ending"); return true; }
        End(Card?.ending ?? "");
        return false;
    }

    private bool Choosing(Card card)
    {
        if (card.choices.Count == 1 && ChoiceText(card.choices[0], out _).Length == 0) return false;
        var offers = new List<Offer>();
        Offers(card, offers);
        return offers.Exists(o => o.Allowed);
    }

    /// <summary>A choice's words, and what must hold for it: its Only If, or "&lt;&lt;if ...&gt;&gt;" written after the words.</summary>
    public static string ChoiceText(CardChoices choice, out string condition)
    {
        string text = choice.text.Trim();
        condition = choice.onlyIf;
        int at = text.LastIndexOf("<<if ", StringComparison.OrdinalIgnoreCase);
        if (at < 0 || !text.EndsWith(">>", StringComparison.Ordinal)) return text;
        string written = text[(at + 5)..^2].Trim();
        condition = condition.Length > 0 ? $"({condition}) and ({written})" : written;
        return text[..at].Trim();
    }

    private bool Allowed(CardChoices choice)
    {
        ChoiceText(choice, out string condition);
        return Holds(condition);
    }

    private bool Holds(string condition)
    {
        try { return Condition.Holds(condition, State); }
        catch (FormatException e) { Wrong(e.Message); return false; }
    }

    private void Say(CardPages page)
    {
        (string speaker, string mood, string text) = Line(page);
        Character? who = _data.Who(speaker);
        if (who != null && mood.Length > 0) Show(who, mood, null);
        State.speaker = who?.id ?? speaker;
        State.text = Words(text);
        State.voice = page.voice;
        if (page.voice.Length > 0) Happened.Add(new Happening("voice", page.voice));
        AddHistory(SpeakerName, State.text);
    }

    /// <summary>Who says a page, how they look, and the words: "Maya (worried): ..." in the text says all three.</summary>
    public (string speaker, string mood, string text) Line(CardPages page)
    {
        if (page.speaker.Length == 0 && WithMood.Match(page.text) is { Success: true } m && _data.Who(m.Groups[1].Value) != null)
            return (m.Groups[1].Value, m.Groups[2].Value.Trim(), m.Groups[3].Value);
        return (page.speaker, page.mood, page.text);
    }

    private void End(string name)
    {
        State.resting = Resting.End;
        State.about = name;
        Happened.Add(new Happening("ending", name.Length > 0 ? name : State.card));
    }

    private void AddHistory(string speaker, string text)
    {
        State.history.Add(new Said { speaker = speaker, text = text });
        if (State.history.Count > MostHistory) State.history.RemoveAt(0);
    }

    private void Wrong(string what) => Problem?.Invoke($"Card '{State.card}', line {State.page + 1}: {what}");

    // --- Words -----------------------------------------------------------------------------

    /// <summary>The name over the line: the character's, the player's own, or ???? before they are introduced.</summary>
    public string SpeakerName => NameOf(State.speaker);

    public string NameOf(string speaker)
    {
        if (_data.Who(speaker) is not { } who) return speaker;
        if (who.player && State.playerName.Length > 0 && State.playerName != _data.Rules.playerName) return State.playerName;
        return State.introduced.Contains(who.id) ? StoryData.NameOf(who.name, who.id) : _data.Rules.messages.unknownName;
    }

    /// <summary>{name} is the player's name; {courage} a variable; {julian} a character's name.</summary>
    public string Words(string text)
    {
        if (!text.Contains('{')) return text;
        var said = new StringBuilder();
        for (int i = 0; i < text.Length; i++)
        {
            int end = text[i] == '{' ? text.IndexOf('}', i) : -1;
            string? value = end > i ? Value(text[(i + 1)..end].Trim()) : null;
            if (value == null) { said.Append(text[i]); continue; }
            said.Append(value);
            i = end;
        }
        return said.ToString();
    }

    private string? Value(string token)
    {
        if (token == "name") return State.playerName;
        if (State.variables.TryGetValue(token, out double number)) return number.ToString("0.##", CultureInfo.InvariantCulture);
        return StoryData.Find(_data.Characters, token) is { } who ? NameOf(who.id) : null;
    }

    // --- Directions ------------------------------------------------------------------------

    // True when the story must rest on it.
    private bool Do(string line)
    {
        Direction d;
        try { d = Direction.Read(line); }
        catch (FormatException e) { Wrong(e.Message); return false; }
        if (d.If.Length > 0 && !Holds(d.If)) return false;
        VnRulesMessages say = _data.Rules.messages;
        Character? who = Direction.KindOf(d.Name)!.Tables is ["Characters" or "Characters|all", ..] ? _data.Who(d.Word(0)) : null;
        if (who == null && d.Name is "show" or "mood" or "affection" or "introduce" or "fact" || (who == null && d.Name == "hide" && d.Word(0) != "all"))
        {
            Wrong($"'{line}': there is no character '{d.Word(0)}'.");
            return false;
        }
        switch (d.Name)
        {
            case "show":
                string mood = "";
                CharacterPlace? place = null;
                for (int i = 1; i < d.Words.Length; i++)
                    if (Place(d.Words[i]) is { } at) place = at; else mood = d.Words[i];
                Show(who!, mood, place);
                break;
            case "mood": Show(who!, d.Word(1), null); break;
            case "hide": State.stage.RemoveAll(o => who == null || o.who == who.id); break;
            case "background":
                State.background = d.Word(0);
                if (d.Word(1) == "cut") Happened.Add(new Happening("cut"));
                break;
            case "picture":
                State.picture = d.Word(0) == "off" ? "" : d.Word(0);
                if (State.picture.Length > 0 && State.pictures.Add(State.picture))
                    Happened.Add(new Happening("picture", State.picture));
                break;
            case "music": State.music = d.Word(0) is "stop" or "off" ? "" : d.Word(0); break;
            case "sound": Happened.Add(new Happening("sound", d.Word(0))); break;
            case "shake": Happened.Add(new Happening("shake", "", Number(d.Word(0), 0.5f))); break;
            case "flash": Happened.Add(new Happening("flash", d.Word(0, "white"))); break;
            case "wait":
                State.resting = Resting.Wait;
                State.seconds = Number(d.Word(0), 1f);
                return true;
            case "set":
                int equals = d.Rest.IndexOf('=');
                string variable = d.Rest[..equals].Trim(), sum = d.Rest[(equals + 1)..];
                bool add = variable.EndsWith('+'), less = variable.EndsWith('-');
                if (add || less) variable = variable[..^1].Trim();
                try
                {
                    double value = Condition.Work(sum, State);
                    State.variables[variable] = add ? State.Variable(variable) + value : less ? State.Variable(variable) - value : value;
                }
                catch (FormatException e) { Wrong(e.Message); }
                break;
            case "affection":
                double change = Number(d.Word(1), 0f);
                State.affection[who!.id] = State.affection.GetValueOrDefault(who.id) + change;
                break;
            case "introduce": State.introduced.Add(who!.id); break;
            case "fact": State.facts.Add(who!.id + "/" + d.Word(1)); break;
            case "give":
                State.items[d.Word(0)] = State.items.GetValueOrDefault(d.Word(0)) + 1;
                Tell(say.gotItem, StoryData.Find(_data.Items, d.Word(0))?.name, d.Word(0));
                Happened.Add(new Happening("item", d.Word(0)));
                break;
            case "take":
                if (State.items.GetValueOrDefault(d.Word(0)) <= 0) break;
                if (--State.items[d.Word(0)] == 0) State.items.Remove(d.Word(0));
                Tell(say.lostItem, StoryData.Find(_data.Items, d.Word(0))?.name, d.Word(0));
                break;
            case "read":
                State.resting = Resting.Read;
                State.about = d.Word(0);
                return true;
            case "quest":
                State.quests[d.Word(0)] = (int)Number(d.Word(1), 1f);
                Tell(say.quest, StoryData.Find(_data.Quests, d.Word(0))?.name, d.Word(0));
                break;
            case "note":
                if (State.notes.Add(d.Word(0))) Tell(say.note, StoryData.Find(_data.Notes, d.Word(0))?.name, d.Word(0));
                break;
            case "ask":
                State.resting = Resting.Ask;
                State.about = d.Word(0);
                State.question = Words(d.Word(1));
                return true;
            case "jump":
                State.todo.Clear();
                State.then = "";
                State.lineDue = false;
                Enter(d.Word(0));
                break;
            case "event":
                State.resting = Resting.Event;
                State.about = d.Rest;
                Happened.Add(new Happening("event", d.Rest));
                return true;
            case "ending":
                State.todo.Clear();
                State.then = "";
                State.lineDue = false;
                End(d.Word(0, Card?.ending ?? ""));
                return true;
        }
        return false;
    }

    private void Tell(string message, string? name, string id) => Happened.Add(new Happening("tell", message.Replace("{0}", StoryData.NameOf(name ?? "", id))));

    private void Show(Character who, string mood, CharacterPlace? place)
    {
        OnStage? on = State.On(who.id);
        if (on == null)
        {
            on = new OnStage { who = who.id, place = place ?? who.place };
            State.stage.Add(on);
        }
        else if (place != null) on.place = place.Value;
        if (mood.Length > 0) on.mood = mood;
    }

    public static CharacterPlace? Place(string word) => word.ToLowerInvariant() switch
    {
        "left" => CharacterPlace.Left,
        "right" => CharacterPlace.Right,
        "center" or "centre" or "middle" => CharacterPlace.Center,
        _ => null,
    };

    private static float Number(string word, float otherwise) => float.TryParse(word, NumberStyles.Float, CultureInfo.InvariantCulture, out float n) ? n : otherwise;
}
