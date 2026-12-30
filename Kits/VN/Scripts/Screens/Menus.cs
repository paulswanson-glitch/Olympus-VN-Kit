// The screens that are not the story: the title, the menu, saving and loading, the options, what was said, who is known,
// what is carried, the journal, the gallery, something to read, and the end. One at a time; mouse, keys or a gamepad.
#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Olympus.UI;

namespace Olympus.Kits.VN;

public enum VnScreen { None, Title, Menu, Save, Load, Options, History, Cast, Items, Journal, Gallery, Picture, Read, End }

internal sealed class Menus
{
    private sealed class Entry { public string Text = ""; public Func<string>? Value; public Action? Chosen; public Action<int>? Changed; public Action? Lit; public Entity Button, Label, Right; }

    private readonly World _world;
    private readonly List<Entry> _entries = new();
    private Entity _root, _words, _picture, _about, _lastLit;
    private VnScreen _back;
    private bool _dirty;
    private int _page, _from;
    private string _which = "";
    private List<string> _lines = new();

    public VnScreen Now { get; private set; } = VnScreen.None;
    public Menus(World world) => _world = world;

    public void Open(VnScreen screen, string which = "")
    {
        if (screen == VnScreen.Read) _page = 0;
        Show(screen, which);
    }

    public void Close() => Show(VnScreen.None, "");

    // What Escape, or a Back entry, does.
    private void GoBack()
    {
        switch (Now)
        {
            case VnScreen.Title or VnScreen.End: return;
            case VnScreen.Picture: Show(VnScreen.Gallery, ""); return;
            case VnScreen.Read when _back == VnScreen.Items: Show(VnScreen.Items, ""); return;
            case VnScreen.Read or VnScreen.Menu: Leave(); return;
            default: if (_back == VnScreen.None) Leave(); else Show(_back, ""); return;
        }
    }

    private void Leave()
    {
        bool reading = Now == VnScreen.Read && VnGame.State?.resting == Resting.Read;
        Close();
        if (reading) VnGame.Runner!.Next();
    }

    public void Update(List<Entity> clicked)
    {
        if (Now == VnScreen.None) return;
        if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.JoystickButton1) || Input.GetMouseButtonDown(1)) { GoBack(); return; }
        if (Now == VnScreen.History)
        {
            float wheel = Input.GetAxis("Mouse ScrollWheel");
            int move = (wheel > 0f ? -3 : wheel < 0f ? 3 : 0) + (Input.GetKeyDown(KeyCode.UpArrow) ? -3 : Input.GetKeyDown(KeyCode.DownArrow) ? 3 : 0);
            if (move != 0) Scroll(move);
        }
        Entity focused = Ui.Focused(_world);
        // On a game's first frame the screen has no size, so no button is in reach and the engine lets the focus go.
        if (focused.isNone && _entries.Count > 0) Ui.Focus(_world, _entries[0].Button);
        int way = (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.DpadRight) ? 1 : 0) - (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.DpadLeft) ? 1 : 0);
        Entry? chosen = null, over = null;
        foreach (Entry entry in _entries)
        {
            bool mouse = _world.Get<Button>(entry.Button).IsHighlighted;
            Ui.Colour(_world, entry.Label, mouse || entry.Button == focused ? Ui.Look.Hot : Ui.Look.Text);
            if (mouse || (entry.Button == focused && over == null)) over = entry;
            if (entry.Button == focused && way != 0 && entry.Changed != null) { entry.Changed(way); _dirty = true; VnOptions.Changed(); }
            if (clicked.Contains(entry.Button)) chosen = entry;
            if (entry.Value != null) Ui.Set(_world, entry.Right, entry.Value());
        }
        if (over?.Lit != null && over.Button != _lastLit) { _lastLit = over.Button; over.Lit(); }
        if (chosen == null) return;
        if (StoryData.Game.Rules.sounds.choose is { Length: > 0 } sound) VnSounds.Play(_world, sound);
        if (chosen.Changed != null) { chosen.Changed(1); _dirty = true; VnOptions.Changed(); }
        chosen.Chosen?.Invoke();
    }

    private void Show(VnScreen screen, string which)
    {
        if (_dirty) { VnOptions.Write(); _dirty = false; }
        Ui.Destroy(_world, _root);
        _root = _words = _picture = _about = _lastLit = Entity.none;
        _entries.Clear();
        VnScreen from = Now;
        Now = screen;
        _which = which;
        if (screen == VnScreen.None) { _back = VnScreen.None; return; }
        if (from is VnScreen.Title or VnScreen.Menu or VnScreen.None or VnScreen.Items) _back = from;
        StoryData data = StoryData.Game;
        VnRules rules = data.Rules;
        StoryState? s = VnGame.State;
        UiLook look = Ui.Look;
        _root = Ui.Fill(_world, Entity.none, "Menu: " + screen, 200);
        bool title = screen == VnScreen.Title;
        Ui.Box(_world, Ui.Fill(_world, _root, "Shade"), title ? new Vector4(0f, 0f, 0f, 0.3f) : screen == VnScreen.Picture ? new Vector4(0f, 0f, 0f, 1f) : look.Shade);
        string heading = screen switch
        {
            VnScreen.Title => rules.title.name, VnScreen.End => rules.messages.end, VnScreen.Menu => "Menu", VnScreen.Picture => "",
            VnScreen.Read => Named(data.Items, which, i => i.name), _ => screen.ToString(),
        };
        Ui.Words(_world, Ui.Piece(_world, _root, "Heading", 0.5f, 1f, 1700f, 130f, 0f, title ? -150f : -50f), heading, title ? look.Title : look.Heading, 1, look.Hot);

        switch (screen)
        {
            case VnScreen.Title:
                Ui.Words(_world, Ui.Piece(_world, _root, "Subtitle", 0.5f, 1f, 1500f, 40f, 0f, -285f), rules.title.subtitle, look.Words, 1, look.Faint);
                string latest = VnGame.Latest();
                if (latest.Length > 0) Add("Continue", () => VnGame.Load(latest));
                Add("New Game", () => VnGame.Play());
                Add("Load", () => Show(VnScreen.Load, ""));
                if (data.Gallery.Count > 0) Add("Gallery", () => Show(VnScreen.Gallery, ""));
                Add("Options", () => Show(VnScreen.Options, ""));
                Add("Quit", Application.Quit);
                Column(-110f, 460f);
                break;
            case VnScreen.Menu:
                Add("Go On", Leave);
                Add("Save", () => Show(VnScreen.Save, ""));
                Add("Load", () => Show(VnScreen.Load, ""));
                Add("History", () => Show(VnScreen.History, ""));
                if (data.Characters.Count > 0) Add("Cast", () => Show(VnScreen.Cast, ""));
                if (data.Items.Count > 0) Add("Items", () => Show(VnScreen.Items, ""));
                if (data.Quests.Count + data.Notes.Count > 0) Add("Journal", () => Show(VnScreen.Journal, ""));
                if (data.Gallery.Count > 0) Add("Gallery", () => Show(VnScreen.Gallery, ""));
                Add("Options", () => Show(VnScreen.Options, ""));
                Add("Quit To Title", VnGame.ToTitle);
                Column(-30f, 520f);
                break;
            case VnScreen.Save:
                foreach (string slot in VnGame.Slots)
                    Add(slot, () => VnGame.Save(slot)).Value = () => VnGame.Describe(slot);
                Add("Back", GoBack);
                Column(0f, 980f);
                break;
            case VnScreen.Load:
                foreach (string slot in VnGame.AllSlots())
                    Add(slot, () => { if (VnGame.Exists(slot)) VnGame.Load(slot); }).Value = () => VnGame.Describe(slot);
                Add("Back", GoBack);
                Column(-20f, 980f);
                break;
            case VnScreen.Options:
                Number("Text speed", () => VnOptions.TextSpeed, v => VnOptions.TextSpeed = v, 0.25f, 4f, 0.25f);
                Number("Text size", () => VnOptions.TextSize, v => VnOptions.TextSize = v, 0.8f, 1.4f, 0.1f);
                Number("Auto waits", () => VnOptions.AutoWait, v => VnOptions.AutoWait = v, 0.5f, 3f, 0.25f);
                Number("Volume", () => VnOptions.Master, v => VnOptions.Master = v, 0f, 1f, 0.1f);
                Number("Music", () => VnOptions.Music, v => VnOptions.Music = v, 0f, 1f, 0.1f);
                Number("Effects", () => VnOptions.Effects, v => VnOptions.Effects = v, 0f, 1f, 0.1f);
                Number("Voices", () => VnOptions.Voices, v => VnOptions.Voices = v, 0f, 1f, 0.1f);
                Switch("Screen shakes", () => VnOptions.Shakes, v => VnOptions.Shakes = v);
                Switch("Screen flashes", () => VnOptions.Flashes, v => VnOptions.Flashes = v);
                Add("Back", GoBack);
                Column(-20f, 980f);
                break;
            case VnScreen.History:
                _lines = new List<string>();
                foreach (Said said in s?.history ?? new List<Said>())
                {
                    _lines.AddRange(TalkView.Broken(said.speaker.Length > 0 ? said.speaker + ":  " + said.text : said.text, 28f, 1400f).Split('\n'));
                    _lines.Add("");
                }
                _words = Ui.Words(_world, Ui.Piece(_world, _root, "Said", 0.5f, 1f, 1420f, 780f, 0f, -170f), "", 28f, 0, null, false, 0);
                Ui.Words(_world, Ui.Piece(_world, _root, "Help", 0.5f, 0f, 1200f, 40f, 0f, 90f), "Wheel, or up and down", look.Small, 1, look.Faint);
                _from = int.MaxValue / 2;
                Scroll(0);
                Add("Back", GoBack);
                Column(-485f, 300f);
                break;
            case VnScreen.Cast:
                foreach (Character c in data.Characters)
                {
                    if (s == null || !(s.introduced.Contains(c.id) && (c.about.Length > 0 || c.showAffection || c.player))) continue;
                    double feels = s.affection.GetValueOrDefault(c.id);
                    string about = c.about;
                    if (!c.player && c.showAffection) about = $"{data.AffectionStage(feels)}  ({feels:0.#})".Trim() + (about.Length > 0 ? "\n\n" + about : "");
                    foreach (CharacterFacts fact in c.facts) if (s.facts.Contains(c.id + "/" + fact.id)) about += "\n\n- " + fact.text;
                    Pick(VnGame.Runner!.NameOf(c.id), about, c.looks.Count > 0 ? c.looks[0].picture : "", c.shape, null);
                }
                Browser("Nobody yet.");
                break;
            case VnScreen.Items:
                foreach (Item i in data.Items)
                {
                    int count = s?.items.GetValueOrDefault(i.id) ?? 0;
                    if (count == 0) continue;
                    string id = i.id;
                    Pick(StoryData.NameOf(i.name, i.id) + (count > 1 ? $"  x{count}" : ""), i.about + (i.pages.Count > 0 ? "\n\nChoose it to read it." : ""), i.picture, 1f, i.pages.Count > 0 ? () => Open(VnScreen.Read, id) : null);
                }
                Browser("Nothing yet.");
                break;
            case VnScreen.Journal:
                foreach (Quest q in data.Quests)
                {
                    int stage = s?.quests.GetValueOrDefault(q.id) ?? 0;
                    if (stage > 0) Pick(StoryData.NameOf(q.name, q.id), string.Join("\n\n", q.stages.Take(stage).Reverse()), "", 1f, null);
                }
                foreach (Note n in data.Notes) if (s?.notes.Contains(n.id) == true) Pick(StoryData.NameOf(n.name, n.id), n.text, "", 1f, null);
                Browser("Nothing yet.");
                break;
            case VnScreen.Gallery:
                foreach (GalleryPicture g in data.Gallery)
                {
                    bool seen = VnKept.Pictures.Contains(g.id);
                    string id = g.id;
                    Pick(seen ? StoryData.NameOf(g.name, g.id) : "Not seen yet", "", seen ? g.picture : "", 16f / 9f, seen ? () => Show(VnScreen.Picture, id) : null);
                }
                Browser("");
                break;
            case VnScreen.Picture:
                float wide = Math.Min(StageView.ScreenWidth, 1920f);
                Entity shown = Ui.Box(_world, Ui.Piece(_world, _root, "Picture", 0.5f, 0.5f, wide, wide * 9f / 16f), new Vector4(1f, 1f, 1f, 1f));
                _world.Get<Image>(shown).texture = Assets.FindTexture(StoryData.Find(data.Gallery, which)?.picture ?? "");
                Add("Back", GoBack);
                Column(-480f, 240f);
                break;
            case VnScreen.Read:
                List<string> pages = StoryData.Find(data.Items, which)?.pages ?? new List<string>();
                if (pages.Count > 0) Ui.Words(_world, Ui.Piece(_world, _root, "Page", 0.5f, 1f, 1100f, 720f, 0f, -190f), pages[Math.Clamp(_page, 0, pages.Count - 1)], 32f, 0, null, true, 0);
                if (_page + 1 < pages.Count) Add($"Next Page  ({_page + 1} of {pages.Count})", () => { _page++; Show(VnScreen.Read, which); });
                if (_page > 0) Add("Page Before", () => { _page--; Show(VnScreen.Read, which); });
                Add("Close", GoBack);
                Column(-420f, 420f);
                break;
            case VnScreen.End:
                string ending = s?.about ?? "";
                Ui.Words(_world, Ui.Piece(_world, _root, "Ending", 0.5f, 0.5f, 1400f, 80f, 0f, 120f), ending, look.Heading, 1);
                int all = data.Cards.Count(c => c.ending.Length > 0);
                if (all > 1) Ui.Words(_world, Ui.Piece(_world, _root, "Endings", 0.5f, 0.5f, 1400f, 50f, 0f, 50f), $"Endings found: {data.Cards.Count(c => c.ending.Length > 0 && VnKept.Endings.Contains(c.ending))} of {all}", look.Words, 1, look.Faint);
                if (VnGame.Runner?.CanGoBack == true) Add("Step Back", VnGame.Back);
                Add("To The Title", VnGame.ToTitle);
                Column(-160f, 460f);
                break;
        }
    }

    private static string Named<T>(Olympus.Data.DataTable<T> table, string id, Func<T, string> name) where T : class => StoryData.Find(table, id) is { } row ? StoryData.NameOf(name(row), id) : id;

    private Entry Add(string text, Action? chosen)
    {
        var entry = new Entry { Text = text, Chosen = chosen };
        _entries.Add(entry);
        return entry;
    }

    // An entry in a list whose words and picture are shown beside it.
    private void Pick(string text, string about, string picture, float shape, Action? chosen) => Add(text, chosen).Lit = () =>
    {
        Ui.Set(_world, _about, about);
        bool any = picture.Length > 0;
        ref Image image = ref _world.Get<Image>(_picture);
        image.texture = Assets.FindTexture(picture);
        image.color = any ? new Vector4(1f, 1f, 1f, 1f) : Vector4.zero;
        float high = Math.Min(shape > 1.2f ? 560f : 420f, 880f / shape);
        _world.Get<RectTransform>(_picture).sizeDelta = new Vector2(high * shape, high);
        _world.Get<RectTransform>(_about).anchoredPosition = new Vector2(230f, any ? -190f - high - 24f : -190f);
    };

    private void Browser(string none)
    {
        _picture = Ui.Box(_world, Ui.Piece(_world, _root, "Picture", 0.5f, 1f, 420f, 420f, 230f, -190f), Vector4.zero);
        _about = Ui.Words(_world, Ui.Piece(_world, _root, "About", 0.5f, 1f, 880f, 400f, 230f, -190f), _entries.Count == 0 ? none : "", 28f, 0, null, true, 0);
        Add("Back", GoBack);
        Column(0f, 420f, -470f);
    }

    private void Scroll(int move)
    {
        const int Fit = 20;
        _from = Math.Clamp(_from + move, 0, Math.Max(0, _lines.Count - Fit));
        Ui.Set(_world, _words, string.Join('\n', _lines.Skip(_from).Take(Fit)));
    }

    private void Switch(string text, Func<bool> get, Action<bool> set)
    {
        Entry e = Add(text, null);
        e.Value = () => get() ? "On" : "Off";
        e.Changed = _ => set(!get());
    }

    private void Number(string text, Func<float> get, Action<float> set, float least, float most, float step)
    {
        Entry e = Add(text, null);
        e.Value = () => (get() * 100f).ToString("0") + "%";
        e.Changed = way =>
        {
            float next = MathF.Round((get() + way * step) / step) * step;
            set(next > most + 0.001f ? least : Mathf.Clamp(next, least, most)); // a click on the last goes round to the first
        };
    }

    private void Column(float middle, float wide, float x = 0f)
    {
        UiLook look = Ui.Look;
        const float High = 54f, Gap = 8f;
        float top = middle + (_entries.Count * (High + Gap) - Gap) * 0.5f;
        for (int i = 0; i < _entries.Count; i++)
        {
            Entry entry = _entries[i];
            entry.Button = Ui.Box(_world, Ui.Piece(_world, _root, "Button: " + entry.Text, 0.5f, 0.5f, wide, High, x, top - High * 0.5f - i * (High + Gap)), new Vector4(1f, 1f, 1f, 1f));
            _world.Add(entry.Button, new Button { normalColor = look.Button, highlightedColor = look.ButtonChosen, pressedColor = look.ButtonChosen, interactable = true });
            bool two = entry.Value != null;
            entry.Label = Ui.Words(_world, Ui.Piece(_world, entry.Button, "Words", 0.5f, 0.5f, wide - 40f, High), entry.Text, look.Words, two ? 0 : 1);
            if (two) entry.Right = Ui.Words(_world, Ui.Piece(_world, entry.Button, "Value", 0.5f, 0.5f, wide - 40f, High), entry.Value!(), look.Words, 2, look.Faint);
        }
        if (_entries.Count > 0) Ui.Focus(_world, _entries[0].Button);
    }
}
