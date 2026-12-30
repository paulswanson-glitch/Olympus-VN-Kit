// The words: the box, whose line it is, letters coming out one by one, the choices, a question to answer, the row of small
// buttons, and the notices that come and go in the corner.
#nullable enable
using System;
using System.Collections.Generic;
using System.Text;
using Olympus.UI;

namespace Olympus.Kits.VN;

internal sealed class TalkView
{
    private readonly World _world;
    private readonly Entity _root, _box, _nameBox, _name, _text, _more, _notices;
    private readonly List<(Entity button, string does)> _bar = new();
    private readonly List<(Entity button, Entity words, Offer offer)> _choices = new();
    private readonly List<(Entity box, double until)> _said = new();
    private Entity _ask, _typed;
    private string _full = "", _key = "";
    private float _letters, _autoFor, _barLit;
    private string _answer = "";

    public bool Hidden;
    public bool Typing => _letters < _full.Length;
    private float _wide;
    private Entity _lastChoice = Entity.none;
    private string _line = ""; // the line as written, before it is broken to fit
    public bool Asking => !_ask.isNone;
    public float DoneFor { get; private set; }
    public int Length => _full.Length;

    public TalkView(World world)
    {
        _world = world;
        UiLook look = Ui.Look;
        _root = Ui.Fill(world, Entity.none, "Talk", 50);
        float wide = _wide = Wide;
        _box = Ui.Box(world, Ui.Piece(world, _root, "Box", 0.5f, 0f, wide, 270f, 0f, 34f), look.Box);
        _nameBox = Ui.Box(world, Ui.Piece(world, _box, "Name box", 0f, 1f, 300f, 54f, 28f, 46f), look.Box);
        _name = Ui.Words(world, Ui.Piece(world, _nameBox, "Name", 0.5f, 0.5f, 280f, 54f), "", 32f, 1);
        _text = Ui.Words(world, Ui.Piece(world, _box, "Words", 0.5f, 1f, wide - 90f, 180f, 0f, -28f), "", 34f, 0, null, false, 0);
        _more = Ui.Box(world, Ui.Piece(world, _box, "More", 1f, 0f, 14f, 14f, -34f, 58f), look.Hot);
        _world.Get<Image>(_more).round = true;
        _notices = Ui.Fill(world, Entity.none, "Notices", 160);
        string[] bar = { "Back", "History", "Skip", "Auto", "Quick Save", "Quick Load", "Menu" };
        for (int i = 0; i < bar.Length; i++)
        {
            Entity b = Ui.Box(world, Ui.Piece(world, _box, "Bar: " + bar[i], 0.5f, 0f, 142f, 34f, (i - (bar.Length - 1) * 0.5f) * 150f, 8f), new Vector4(1f, 1f, 1f, 1f));
            world.Add(b, new Button { normalColor = new Vector4(0f, 0f, 0f, 0f), highlightedColor = look.ButtonChosen, pressedColor = look.ButtonChosen, interactable = true });
            Ui.Words(world, Ui.Piece(world, b, "Words", 0.5f, 0.5f, 142f, 34f), bar[i], 20f, 1, look.Faint);
            _bar.Add((b, bar[i]));
        }
    }

    private static float Wide => Math.Min(StageView.ScreenWidth - 120f, 1500f);

    /// <summary>The box follows the screen's width: the window is resized, and the first frame of a game does not know its size yet.</summary>
    private void Fit()
    {
        float wide = Wide;
        if (MathF.Abs(wide - _wide) < 1f) return;
        _wide = wide;
        _world.Get<RectTransform>(_box).sizeDelta = new Vector2(wide, 270f);
        _world.Get<RectTransform>(_text).sizeDelta = new Vector2(wide - 90f, 180f);
        bool whole = !Typing;
        _full = Broken(_line, _world.Get<Text>(_text).fontSize, wide - 90f);
        if (whole) _letters = _full.Length;
    }

    public void Destroy() { Ui.Destroy(_world, _root); Ui.Destroy(_world, _notices); }

    /// <summary>Shows what the story rests on. Called when it moves.</summary>
    public void Show(StoryRunner runner, bool atOnce)
    {
        StoryState s = runner.State;
        string key = s.speaker + "\n" + s.text + "\n" + runner.LineKey;
        if (key != _key)
        {
            _key = key;
            Character? who = StoryData.Game.Who(s.speaker);
            string name = runner.SpeakerName;
            float wide = Math.Max(200f, UIText.Size(name, 32f).x + 60f);
            _world.Get<RectTransform>(_nameBox).sizeDelta = new Vector2(wide, 54f);
            Ui.Set(_world, _name, name);
            Ui.Colour(_world, _name, who != null ? StoryData.Colour(who.color) : Ui.Look.Text);
            Ui.Colour(_world, _nameBox, name.Length > 0 ? Ui.Look.Box : Vector4.zero);
            float size = StoryData.Game.Rules.text.size * VnOptions.TextSize;
            _world.Get<Text>(_text).fontSize = size;
            _line = s.text;
            _full = Broken(s.text, size, Wide - 90f);
            _letters = 0f;
            DoneFor = 0f;
        }
        if (atOnce) Finish();
        ClearChoices();
        if (s.resting == Resting.Choice)
        {
            List<Offer> offers = runner.Offers();
            for (int i = 0; i < offers.Count; i++)
            {
                const float High = 66f, Gap = 14f;
                float y = 190f + ((offers.Count - 1) * 0.5f - i) * (High + Gap);
                float across = Math.Min(StageView.ScreenWidth - 200f, 980f);
                Entity b = Ui.Box(_world, Ui.Piece(_world, _root, "Choice " + (i + 1), 0.5f, 0.5f, across, High, 0f, y), new Vector4(1f, 1f, 1f, 1f));
                _world.Add(b, new Button { normalColor = Ui.Look.Button, highlightedColor = Ui.Look.ButtonChosen, pressedColor = Ui.Look.ButtonChosen, interactable = offers[i].Allowed });
                Entity words = Ui.Words(_world, Ui.Piece(_world, b, "Words", 0.5f, 0.5f, across - 40f, High), offers[i].Text, 30f, 1, offers[i].Allowed ? Ui.Look.Text : Ui.Look.Faint);
                _choices.Add((b, words, offers[i]));
            }
        }
        Ui.Destroy(_world, _ask);
        _ask = Entity.none;
        if (s.resting == Resting.Ask)
        {
            _answer = "";
            _ask = Ui.Box(_world, Ui.Piece(_world, _root, "Question", 0.5f, 0.5f, 860f, 230f, 0f, 170f), Ui.Look.Shade);
            Ui.Words(_world, Ui.Piece(_world, _ask, "Asked", 0.5f, 1f, 800f, 70f, 0f, -16f), s.question, 32f, 1);
            Entity line = Ui.Box(_world, Ui.Piece(_world, _ask, "Line", 0.5f, 0.5f, 620f, 62f, 0f, -8f), Ui.Look.Button);
            _typed = Ui.Words(_world, Ui.Piece(_world, line, "Typed", 0.5f, 0.5f, 590f, 62f), "", 32f, 1, Ui.Look.Hot);
            Ui.Words(_world, Ui.Piece(_world, _ask, "Help", 0.5f, 0f, 800f, 40f, 0f, 12f), "Type, then press Enter", Ui.Look.Small, 1, Ui.Look.Faint);
        }
    }

    private void ClearChoices()
    {
        foreach ((Entity b, _, _) in _choices) Ui.Destroy(_world, b);
        _choices.Clear();
    }

    public void Finish() => _letters = _full.Length;

    /// <summary>A frame. Skipping: letters come at once.</summary>
    public void Update(float dt, bool skipping, bool auto, bool shown)
    {
        shown &= !Hidden;
        _world.SetActive(_root, shown);
        foreach ((Entity box, double until) in _said.ToArray())
        {
            if (Time.realtimeSinceStartupAsDouble < until) continue;
            Ui.Destroy(_world, box);
            _said.RemoveAll(x => x.box == box);
        }
        for (int i = 0; i < _said.Count; i++) _world.Get<RectTransform>(_said[i].box).anchoredPosition = new Vector2(-30f, -30f - i * 66f);
        if (!shown) return;
        Fit();

        _letters = skipping ? _full.Length : Math.Min(_full.Length, _letters + dt * StoryData.Game.Rules.text.speed * VnOptions.TextSpeed);
        int count = (int)_letters;
        if (count > 0 && count < _full.Length && char.IsHighSurrogate(_full[count - 1])) count++;
        Ui.Set(_world, _text, _full[..count]);
        if (!Typing) DoneFor += dt;
        _autoFor += dt;
        bool more = !Typing && _choices.Count == 0 && _ask.isNone;
        Ui.Colour(_world, _more, more ? new Vector4(Ui.Look.Hot.x, Ui.Look.Hot.y, Ui.Look.Hot.z, 0.55f + 0.45f * MathF.Sin(_autoFor * 5f)) : Vector4.zero);
        foreach ((Entity b, string does) in _bar)
        {
            bool on = (does == "Skip" && skipping) || (does == "Auto" && auto);
            foreach (Entity words in _world.GetChildren(b)) Ui.Colour(_world, words, on ? Ui.Look.Hot : Ui.Look.Faint);
        }
        foreach ((Entity b, Entity _, Offer offer) in _choices) _world.SetActive(b, !Typing);
        if (_choices.Count > 0 && !Typing && _barLit == 0f) { _barLit = 1f; int first = _choices.FindIndex(c => c.offer.Allowed); if (first >= 0) Ui.Focus(_world, _choices[first].button); }
        if (_choices.Count == 0) _barLit = 0f;
    }

    /// <summary>What was typed this frame, for a question. True when Enter was pressed.</summary>
    public bool Type(string typed, out string answer)
    {
        bool enter = false;
        foreach (char c in typed)
        {
            if (c == '\b') { if (_answer.Length > 0) _answer = _answer[..^1]; }
            else if (c is '\n' or '\r') enter = true;
            else if (!char.IsControl(c) && _answer.Length < 24) _answer += c;
        }
        Ui.Set(_world, _typed, _answer + (Time.realtimeSinceStartupAsDouble % 1.0 < 0.5 ? "|" : " "));
        answer = _answer;
        return enter;
    }

    /// <summary>The choice clicked, or -1.</summary>
    public int Chosen(List<Entity> clicked)
    {
        foreach ((Entity b, _, Offer offer) in _choices) if (offer.Allowed && !Typing && clicked.Contains(b)) return offer.Index;
        return -1;
    }

    /// <summary>The nth choice on the screen (the number keys), or -1.</summary>
    public int Nth(int n) => n < _choices.Count && _choices[n].offer.Allowed && !Typing ? _choices[n].offer.Index : -1;

    public string BarClicked(List<Entity> clicked)
    {
        foreach ((Entity b, string does) in _bar) if (clicked.Contains(b)) return does;
        return "";
    }

    /// <summary>
    /// The bar's buttons are for the mouse, and never keep the focus. The engine leaves it on whatever the mouse last passed
    /// over, and a button in focus is lit like one under the mouse: every click after that would seem to be the button's.
    /// </summary>
    public void KeepFocusOffBar()
    {
        Entity focused = Ui.Focused(_world);
        if (focused.isNone) return;
        if (_choices.Exists(c => c.button == focused)) { _lastChoice = focused; return; }
        if (!_bar.Exists(b => b.Item1 == focused)) return;
        Ui.Focus(_world, _choices.Exists(c => c.button == _lastChoice) ? _lastChoice : Entity.none);
    }

    /// <summary>The mouse is on one of the buttons: a click is that button's, not the story's.</summary>
    public bool OnButton()
    {
        foreach ((Entity b, _) in _bar) if (Lit(b)) return true;
        foreach ((Entity b, _, _) in _choices) if (Lit(b)) return true;
        return false;
    }
    private bool Lit(Entity b) => _world.Get<Button>(b) is { IsHighlighted: true } or { IsPressed: true };

    public void Say(string text)
    {
        float wide = UIText.Size(text, 26f).x + 50f;
        Entity box = Ui.Box(_world, Ui.Piece(_world, _notices, "Notice", 1f, 1f, wide, 56f, -30f, -30f), Ui.Look.Shade);
        Ui.Words(_world, Ui.Piece(_world, box, "Words", 0.5f, 0.5f, wide, 56f), text, 26f, 1, Ui.Look.Hot);
        _said.Add((box, Time.realtimeSinceStartupAsDouble + 3.0));
    }

    /// <summary>Line breaks put where the words will wrap, so none jumps to the next line as it is being written.</summary>
    public static string Broken(string text, float size, float width)
    {
        var all = new StringBuilder();
        foreach (string line in text.Replace("\r", "").Split('\n'))
        {
            if (all.Length > 0) all.Append('\n');
            string now = "";
            foreach (string word in line.Split(' '))
            {
                string longer = now.Length == 0 ? word : now + " " + word;
                if (now.Length > 0 && UIText.Size(longer, size).x > width) { all.Append(now).Append('\n'); now = word; }
                else now = longer;
            }
            all.Append(now);
        }
        return all.ToString();
    }
}
