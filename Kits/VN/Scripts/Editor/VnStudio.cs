// Tools > VN Studio: the story as a map of cards, the chosen card's lines, staging and choices beside it, and what is wrong
// with any of it. It works on Data/VN/Cards.json, which the game and the Data Editor read as well; the other tables
// (characters, places, sounds...) are filled in in the Data Editor.
#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using Olympus.Data;
using Olympus.Editor;

namespace Olympus.Kits.VN;

[EditorWindow("Tools/VN Studio", width = 1320f, height = 780f)]
public sealed class VnStudio : EditorWindow
{
    private const string None = "(none)";
    private static readonly JsonSerializerOptions Written = new() { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    private JsonArray _cards = new();
    private readonly List<string> _undo = new();
    private string _asRead = "", _chosen = "", _status = "";
    private DateTime _fileTime;
    private double _changedAt = -1, _undoAt = -100;
    private float _mapWidth = 44f;
    private List<StoryProblem> _problems = new();
    private long _checkedAt = -1;
    private int _new;

    private static string FilePath => Path.Combine(DataFiles.Folder, "VN", "Cards.json");
    private static double Now => Time.realtimeSinceStartupAsDouble;

    public override void OnEnable() => ReadFile();

    // --- The file --------------------------------------------------------------------------

    private void ReadFile()
    {
        _cards = new JsonArray();
        _changedAt = -1;
        if (File.Exists(FilePath))
        {
            try
            {
                _fileTime = File.GetLastWriteTimeUtc(FilePath);
                if (JsonNode.Parse(File.ReadAllText(FilePath)) is JsonObject file && file["rows"] is JsonArray rows) { file.Remove("rows"); _cards = rows; }
            }
            catch (Exception e) when (e is IOException or JsonException) { _status = "Cards.json could not be read: " + e.Message; }
        }
        _asRead = _cards.ToJsonString();
        if (Find(_chosen) == null) _chosen = _cards.Count > 0 ? Text(_cards[0]!, "id") : "";
    }

    private void Save()
    {
        _changedAt = -1;
        if (File.Exists(FilePath) && File.GetLastWriteTimeUtc(FilePath) != _fileTime)
        {
            _status = "The cards were changed elsewhere (the story came in again, or the Data Editor), so they have been read again; your last change was not kept.";
            ReadFile();
            return;
        }
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            File.WriteAllText(FilePath, new JsonObject { ["rows"] = _cards.DeepClone() }.ToJsonString(Written) + "\n");
            _fileTime = File.GetLastWriteTimeUtc(FilePath);
            _asRead = _cards.ToJsonString();
            _status = "";
        }
        catch (IOException e) { _status = "Not saved yet: " + e.Message; _changedAt = Now; }
    }

    // Something was changed: kept for Undo (what is typed in one go is one step), and saved in a moment.
    private void Changed()
    {
        if (Now - _undoAt > 1.5 || _undo.Count == 0) { _undo.Add(_asRead); if (_undo.Count > 60) _undo.RemoveAt(0); }
        _undoAt = _changedAt = Now;
    }

    private void Undo()
    {
        if (_undo.Count == 0) return;
        _cards = (JsonArray)JsonNode.Parse(_undo[^1])!;
        _undo.RemoveAt(_undo.Count - 1);
        Save();
        _undoAt = -100;
    }

    // --- Small readers ---------------------------------------------------------------------

    private static string Text(JsonNode node, string field) => node[field] is JsonValue v && v.TryGetValue(out string? s) ? s : "";
    // A number read from the file gives itself as any kind; one set here, only as the kind it was set as.
    private static float Number(JsonNode node, string field) => node[field] is not JsonValue v ? 0f : v.TryGetValue(out float f) ? f : v.TryGetValue(out double d) ? (float)d : v.TryGetValue(out int i) ? i : 0f;
    private static bool Flag(JsonNode node, string field) => node[field] is JsonValue v && v.TryGetValue(out bool b) && b;
    private static JsonArray List(JsonNode node, string field)
    {
        if (node[field] is JsonArray list) return list;
        var made = new JsonArray();
        node[field] = made;
        return made;
    }
    private JsonObject? Find(string id) => _cards.OfType<JsonObject>().FirstOrDefault(c => Text(c, "id") == id);
    private static string Shown(JsonNode card) => StoryData.NameOf(Text(card, "name"), Text(card, "id"));

    // --- The window ------------------------------------------------------------------------

    public override void OnGUI()
    {
        if (_changedAt >= 0 && Now - _changedAt > 0.8) Save();
        else if (_changedAt < 0 && File.Exists(FilePath) && File.GetLastWriteTimeUtc(FilePath) != _fileTime) ReadFile();
        if (DataFiles.Revision != _checkedAt) { _checkedAt = DataFiles.Revision; _problems = StoryCheck.Look(StoryData.Game); }

        if (GUI.Button("New Card")) NewCard();
        GUI.Tooltip("A card written here, in Olympus. Cards from a .twt story come in by themselves.");
        GUI.SameLine();
        GUI.BeginDisabled(_undo.Count == 0);
        if (GUI.Button("Undo")) Undo();
        GUI.EndDisabled();
        GUI.SameLine();
        JsonObject? card = Find(_chosen);
        GUI.BeginDisabled(card == null);
        if (EditorApplication.isPlaying)
        {
            if (GUI.Button("Go There Now") && card != null) { if (VnGame.Runner == null) VnGame.Play(_chosen); else VnGame.Runner.JumpTo(_chosen); }
            GUI.Tooltip("The game goes to the chosen card, keeping everything else as it is.");
        }
        else
        {
            bool from = card != null && VnGame.PlayFrom == _chosen;
            if (GUI.Button(from ? "Play Starts Here (Turn Off)" : "Start Play Here") && card != null) VnGame.PlayFrom = from ? "" : _chosen;
            GUI.Tooltip("Play begins at this card instead of the title, until turned off. Only in the editor.");
        }
        GUI.EndDisabled();
        int serious = _problems.Count(p => p.Serious);
        GUI.SameLine();
        GUI.Label($"{_cards.Count} cards.  {(_problems.Count == 0 ? "Nothing wrong found." : $"{serious} to fix, {_problems.Count - serious} to know.")}  {(_changedAt >= 0 ? "Saving..." : "Saved.")}");
        if (_status.Length > 0) GUI.HelpBox(_status, GUI.MessageType.Warning);
        if (VnGame.PlayFrom.Length > 0) GUI.HelpBox($"Play starts at '{VnGame.PlayFrom}', not at the title.");
        if (_problems.Count > 0 && GUI.BeginFoldout("What is wrong", serious > 0))
        {
            GUI.BeginPanel("problems", 0f, 7f);
            for (int i = 0; i < _problems.Count; i++)
            {
                StoryProblem p = _problems[i];
                if (GUI.Selectable($"{(p.Serious ? "FIX" : "note")}   {(p.Card.Length > 0 ? p.Card + (p.Line > 0 ? $", line {p.Line}" : "") + ": " : "")}{p.What}##{i}") && p.Card.Length > 0) _chosen = p.Card;
            }
            GUI.EndPanel();
            GUI.EndFoldout();
        }
        _mapWidth = GUI.Slider("Map width", _mapWidth, 15f, 90f);

        GUI.BeginPanel("map", _mapWidth);
        Map();
        GUI.EndPanel();
        GUI.SameLine();
        GUI.BeginPanel("card");
        if (Find(_chosen) is { } now) Card(now);
        else GUI.Label("Choose a card on the map: click it. Drag a card to move it, the ground to look about, the wheel to zoom.");
        GUI.EndPanel();
    }

    private void Map()
    {
        var rows = _cards.OfType<JsonObject>().ToList();
        var at = new Dictionary<string, int>();
        for (int i = 0; i < rows.Count; i++) at.TryAdd(Text(rows[i], "id"), i);
        var links = new List<MapLink>();
        var nodes = new MapNode[rows.Count];
        for (int i = 0; i < rows.Count; i++)
        {
            JsonObject row = rows[i];
            string id = Text(row, "id");
            JsonArray choices = List(row, "choices");
            bool ends = Text(row, "next").Length == 0 && choices.Count == 0;
            void Lead(string to, string words) { if (at.TryGetValue(to, out int where)) links.Add(new MapLink { from = i, to = where, text = words.Length > 28 ? words[..27] + "..." : words }); }
            foreach (JsonNode? choice in choices) if (choice != null) Lead(Text(choice, "next"), Text(choice, "text"));
            if (choices.Count == 0) Lead(Text(row, "next"), "");
            bool wrong = _problems.Exists(p => p.Card == id && p.Serious);
            nodes[i] = new MapNode
            {
                title = Shown(row),
                note = $"{(wrong ? "! " : "")}{List(row, "pages").Count} lines{(choices.Count > 1 ? $", {choices.Count} choices" : "")}{(Flag(row, "start") ? ", start" : ends ? ", ending" : "")}",
                position = new Vector2(Number(row, "mapX"), Number(row, "mapY")),
                color = wrong ? new Color(0.95f, 0.35f, 0.3f) : Flag(row, "start") ? new Color(0.4f, 0.85f, 0.5f) : ends ? new Color(0.8f, 0.5f, 0.9f) : new Color(0.4f, 0.6f, 0.9f),
            };
        }
        int chosen = at.GetValueOrDefault(_chosen, -1), before = chosen;
        if (!GUI.NodeMap("story map", nodes, links.ToArray(), ref chosen, out _)) return;
        if (chosen != before && chosen >= 0) _chosen = Text(rows[chosen], "id");
        for (int i = 0; i < nodes.Length; i++)
        {
            if (MathF.Abs(nodes[i].position.x - Number(rows[i], "mapX")) < 0.01f && MathF.Abs(nodes[i].position.y - Number(rows[i], "mapY")) < 0.01f) continue;
            rows[i]["mapX"] = MathF.Round(nodes[i].position.x, 1);
            rows[i]["mapY"] = MathF.Round(nodes[i].position.y, 1);
            Changed();
        }
    }

    private void NewCard()
    {
        string id;
        do id = "card_" + ++_new; while (Find(id) != null);
        JsonObject? beside = Find(_chosen);
        _cards.Add(new JsonObject
        {
            ["id"] = id, ["name"] = "New card", ["start"] = _cards.Count == 0,
            ["pages"] = new JsonArray(NewLine()), ["choices"] = new JsonArray(), ["next"] = "",
            ["mapX"] = beside == null ? 0f : Number(beside, "mapX") + 40f, ["mapY"] = beside == null ? 0f : Number(beside, "mapY") + 110f,
        });
        _chosen = id;
        Changed();
    }

    private static JsonObject NewLine() => new() { ["speaker"] = "", ["text"] = "", ["mood"] = "", ["voice"] = "", ["directions"] = new JsonArray() };

    // --- A card ----------------------------------------------------------------------------

    private void Card(JsonObject card)
    {
        StoryData data = StoryData.Game;
        string id = Text(card, "id"), source = Text(card, "source");
        bool story = source.Length > 0;
        GUI.BeginGroup("card " + id);
        GUI.Header(Shown(card));
        if (story) GUI.HelpBox($"Its words are written in {source}, and come in again when that file is saved. The staging here (looks, directions, voices) is kept with them.");
        foreach (StoryProblem p in _problems.Where(p => p.Card == id)) GUI.HelpBox((p.Line > 0 ? $"Line {p.Line}: " : "") + p.What, p.Serious ? GUI.MessageType.Error : GUI.MessageType.Warning);

        GUI.LabelField("Id", id);
        GUI.BeginDisabled(story);
        Field(card, "name", "Name");
        bool start = GUI.Toggle("The story starts here", Flag(card, "start"));
        if (start != Flag(card, "start")) { foreach (JsonObject c in _cards.OfType<JsonObject>()) c["start"] = false; card["start"] = start; Changed(); }
        GUI.EndDisabled();
        Row(card, "background", "Background", data.Backgrounds.Select(b => b.id));
        Row(card, "music", "Music", data.Sounds.Select(b => b.id));

        JsonArray pages = List(card, "pages");
        GUI.Header("Lines");
        for (int i = 0; i < pages.Count; i++)
        {
            if (pages[i] is not JsonObject page) continue;
            GUI.BeginGroup("line " + i);
            int directions = List(page, "directions").Count;
            string words = Text(page, "text"), who = Text(page, "speaker");
            string head = $"{i + 1}.  {(who.Length > 0 ? who + ": " : "")}{(words.Length > 46 ? words[..45].Replace('\n', ' ') + "..." : words.Replace('\n', ' '))}{(directions > 0 ? $"   [{directions}]" : "")}###head";
            if (GUI.BeginFoldout(head, false))
            {
                GUI.BeginDisabled(story);
                Row(page, "speaker", "Speaker", data.Characters.Select(c => c.name.Length > 0 ? c.name : c.id));
                string said = GUI.TextArea("##words", words, 3);
                if (said != words) { page["text"] = said; Changed(); }
                GUI.EndDisabled();
                if (data.Who(who) is { } speaker) Row(page, "mood", "Look", speaker.looks.Select(l => l.mood).Where(m => m.Length > 0));
                Row(page, "voice", "Voice", data.Sounds.Select(s => s.id));
                Directions(page, "As the line begins");
                GUI.BeginDisabled(story);
                if (GUI.Button("Add A Line Below")) { pages.Insert(i + 1, NewLine()); Changed(); }
                GUI.SameLine();
                GUI.BeginDisabled(i == 0);
                if (GUI.Button("Up")) Move(pages, i, i - 1);
                GUI.EndDisabled();
                GUI.SameLine();
                GUI.BeginDisabled(i == pages.Count - 1);
                if (GUI.Button("Down")) Move(pages, i, i + 1);
                GUI.EndDisabled();
                GUI.SameLine();
                if (GUI.Button("Delete Line")) { pages.RemoveAt(i); Changed(); }
                GUI.EndDisabled();
                GUI.EndFoldout();
            }
            GUI.EndGroup();
        }
        GUI.BeginDisabled(story);
        if (GUI.Button("Add A Line")) { pages.Add(NewLine()); Changed(); }
        GUI.EndDisabled();

        JsonArray choices = List(card, "choices");
        GUI.Header("Choices");
        string[] cards = _cards.OfType<JsonObject>().Select(c => Text(c, "id")).ToArray();
        for (int i = 0; i < choices.Count; i++)
        {
            if (choices[i] is not JsonObject choice) continue;
            GUI.BeginGroup("choice " + i);
            string words = Text(choice, "text");
            if (GUI.BeginFoldout($"{(words.Length > 0 ? words : "(goes on by itself)")}  ->  {(Text(choice, "next") is { Length: > 0 } to ? to : "nowhere")}###head", true))
            {
                GUI.BeginDisabled(story);
                Field(choice, "text", "Words");
                Row(choice, "next", "Leads to", cards);
                GUI.EndDisabled();
                Field(choice, "onlyIf", "Only if");
                GUI.Tooltip("Such as: affection(julian) >= 5 and has(coffee). Also quest( ), met( ), knows( ), seen( ), note( ), picture( ), and any variable by its id.");
                bool locked = GUI.Toggle("Greyed when it does not hold", Flag(choice, "showLocked"));
                if (locked != Flag(choice, "showLocked")) { choice["showLocked"] = locked; Changed(); }
                Directions(choice, "When it is chosen");
                GUI.BeginDisabled(story);
                if (GUI.Button("Delete Choice")) { choices.RemoveAt(i); Changed(); }
                GUI.EndDisabled();
                GUI.EndFoldout();
            }
            GUI.EndGroup();
        }
        GUI.BeginDisabled(story);
        if (GUI.Button("Add A Choice")) { choices.Add(new JsonObject { ["text"] = "", ["next"] = "", ["onlyIf"] = "", ["showLocked"] = false, ["directions"] = new JsonArray() }); Changed(); }
        if (choices.Count == 0) Row(card, "next", "Then goes on to", cards);
        GUI.EndDisabled();
        if (choices.Count == 0 && Text(card, "next").Length == 0) Field(card, "ending", "Name of this ending");

        if (!story)
        {
            GUI.Separator();
            if (GUI.Button("Delete Card")) { _cards.Remove(card); _chosen = ""; Changed(); }
        }
        GUI.EndGroup();
    }

    private void Move(JsonArray list, int from, int to)
    {
        JsonNode? moved = list[from];
        list.RemoveAt(from);
        list.Insert(to, moved);
        Changed();
    }

    private void Field(JsonObject row, string field, string label)
    {
        string now = Text(row, field), typed = GUI.TextField(label, now);
        if (typed != now) { row[field] = typed; Changed(); }
    }

    // One of a table's rows; what is there now is kept in the list even when it is not a row.
    private void Row(JsonObject row, string field, string label, IEnumerable<string> ids)
    {
        string now = Text(row, field);
        var options = new List<string> { None };
        options.AddRange(ids.Distinct());
        if (now.Length > 0 && !options.Contains(now)) options.Add(now);
        int at = now.Length == 0 ? 0 : options.IndexOf(now), picked = GUI.Popup(label, at, options.ToArray());
        if (picked != at) { row[field] = picked == 0 ? "" : options[picked]; Changed(); }
    }

    private void Directions(JsonObject row, string label)
    {
        JsonArray list = List(row, "directions");
        for (int i = 0; i < list.Count; i++)
        {
            GUI.BeginGroup("direction " + i);
            string now = list[i]?.GetValue<string>() ?? "", typed = GUI.TextField(i == 0 ? label : " ", now);
            if (typed != now) { list[i] = typed; Changed(); }
            string help;
            try { help = Direction.KindOf(Direction.Read(typed).Name)!.About; } catch (FormatException e) { help = e.Message; }
            GUI.Tooltip(help);
            GUI.EndGroup();
        }
        string[] kinds = new[] { "Add a direction..." }.Concat(Direction.Kinds.Select(k => $"{k.Form}   -  {k.About}")).ToArray();
        int picked = GUI.Popup(list.Count == 0 ? label : "  ", 0, kinds);
        if (picked > 0) { list.Add(Example(Direction.Kinds[picked - 1])); Changed(); }
        if (list.Count == 0) return;
        if (GUI.Button("Take Away The Last Direction")) { list.RemoveAt(list.Count - 1); Changed(); }
    }

    // A direction to start from, with real names in it.
    private static string Example(Direction.Kind kind)
    {
        StoryData data = StoryData.Game;
        string First<T>(DataTable<T> table, Func<T, string> id, string otherwise) where T : class => table.Count > 0 ? id(table[0]) : otherwise;
        string who = First(data.Characters, c => c.id, "who");
        return kind.Name switch
        {
            "show" or "hide" or "introduce" => kind.Name + " " + who,
            "mood" => $"mood {who} " + (data.Who(who)?.looks.FirstOrDefault()?.mood ?? "happy"),
            "affection" => $"affection {who} +1",
            "fact" => $"fact {who} " + (data.Who(who)?.facts.FirstOrDefault()?.id ?? "which"),
            "background" => "background " + First(data.Backgrounds, b => b.id, "place"),
            "picture" => "picture " + First(data.Gallery, g => g.id, "which"),
            "music" or "sound" => kind.Name + " " + First(data.Sounds, s => s.id, "which"),
            "give" or "take" or "read" => kind.Name + " " + First(data.Items, i => i.id, "item"),
            "quest" => "quest " + First(data.Quests, q => q.id, "which") + " 1",
            "note" => "note " + First(data.Notes, n => n.id, "which"),
            "set" => "set " + First(data.Variables, v => v.id, "variable") + " = 1",
            "ask" => "ask name \"What is your name?\"",
            "jump" => "jump " + First(data.Cards, c => c.id, "card"),
            "event" => "event minigame",
            "ending" => "ending \"The End\"",
            "wait" => "wait 1", "shake" => "shake 0.5", "flash" => "flash white",
            _ => kind.Name,
        };
    }
}
