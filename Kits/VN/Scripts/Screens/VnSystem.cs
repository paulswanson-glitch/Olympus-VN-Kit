// Runs the visual novel each frame: hears the player, moves the story on, and keeps the stage, the words and the menus to it.
#nullable enable
using System.Collections.Generic;
using Olympus.UI;

namespace Olympus.Kits.VN;

public sealed class VnSystem : GameSystem
{
    private StageView? _stage;
    private TalkView? _talk;
    private Menus? _menus;
    private readonly List<Entity> _clicked = new();
    private StoryRunner? _runner;
    private string _shown = "";
    private int _jumps = -1;
    private bool _skip, _auto;
    private float _waited, _skipWait;

    public override Phase Phase => Phase.Input;
    public override int Order => -90;

    public override void OnStart()
    {
        VnGame.Forget();
        VnSounds.Forget();
        VnOptions.Read();
        VnKept.Read();
        _stage = null; _talk = null; _menus = null; _runner = null;
        _shown = ""; _jumps = -1; _skip = _auto = false;
        _clicked.Clear();
        World.Listen<ButtonClicked>(c => _clicked.Add(c.button));
    }

    public override void OnUpdate(float deltaTime)
    {
        bool here = false, showTitle = true;
        string card = "";
        World.Each((Entity e, ref VisualNovel v) => { here = true; showTitle = v.showTitle; card = v.card.ToString(); });
        if (!here && VnGame.Runner == null) { TakeAway(); return; }
        float dt = System.Math.Min(Time.unscaledDeltaTime, 0.1f);
        bool first = _stage == null;
        _stage ??= new StageView(World);
        _talk ??= new TalkView(World);
        _menus ??= new Menus(World);
        VnOptions.Apply(World);
        VnSounds.Tidy(World);
        if (first && here && VnGame.Runner == null)
        {
            string from = VnGame.PlayFrom; // VN Studio's Play From Here
            if (StoryData.Find(StoryData.Game.Cards, from) != null) VnGame.Play(from);
            else if (!showTitle) VnGame.Play(card);
        }

        bool jumped = VnGame.Jumps != _jumps || VnGame.Runner != _runner;
        if (jumped)
        {
            _jumps = VnGame.Jumps;
            _runner = VnGame.Runner;
            _shown = "";
            _skip = _auto = false;
            if (_runner == null) { if (here) _menus.Open(VnScreen.Title); else { TakeAway(); return; } }
            else _menus.Close();
        }
        if (_runner == null)
        {
            VnRules rules = StoryData.Game.Rules;
            VnSounds.Music(World, rules.title.music);
            _stage.Update(null, rules.title.background, dt, first);
            _talk.Update(dt, false, false, false);
            _menus.Update(_clicked);
            _clicked.Clear();
            return;
        }

        // The menu, or the story under it: whichever is up hears the player.
        bool menu = _menus.Now != VnScreen.None;
        if (!menu) _talk.KeepFocusOffBar();
        if (menu) _menus.Update(_clicked); else Hear(dt);
        _clicked.Clear();
        if (VnGame.Runner != _runner || VnGame.Jumps != _jumps) return; // a load, a step back, the title: next frame

        // Everything that happened since, and what is to be shown now.
        bool cut = false;
        foreach (Happening h in _runner.Happened.ToArray())
        {
            switch (h.Kind)
            {
                case "sound": VnSounds.Play(World, h.What); break;
                case "voice": if (!_skip) VnSounds.Play(World, h.What, voice: true); break;
                case "item": VnSounds.Play(World, StoryData.Game.Rules.sounds.item); break;
                case "tell": _talk.Say(h.What); break;
                case "shake": _stage.Shake(h.Amount); break;
                case "flash": _stage.Flash(h.What); break;
                case "cut": cut = true; break;
                case "picture": _talk.Say(StoryData.Game.Rules.messages.picture.Replace("{0}", StoryData.NameOf(StoryData.Find(StoryData.Game.Gallery, h.What)?.name ?? "", h.What))); break;
            }
        }
        List<Happening> all = new(_runner.Happened);
        _runner.Happened.Clear();
        foreach (Happening h in all) VnGame.Tell(h); // may move the story on

        StoryState s = _runner.State;
        string now = _runner.LineKey + "/" + s.resting + "/" + s.about + "/" + s.history.Count;
        if (now != _shown)
        {
            _shown = now;
            _waited = 0f;
            _talk.Show(_runner, jumped);
            if (s.resting == Resting.Choice) _skip = false;
            else Ui.Focus(World, Entity.none);
            if (s.resting == Resting.Read) _menus.Open(VnScreen.Read, s.about);
            if (s.resting == Resting.End) _menus.Open(VnScreen.End);
        }
        VnSounds.Music(World, s.music);
        _stage.Update(_runner, s.background, dt, jumped || cut);
        bool words = s.resting is Resting.Line or Resting.Choice or Resting.Ask && s.text.Length > 0 || s.resting is Resting.Choice or Resting.Ask;
        _talk.Update(_menus.Now == VnScreen.None ? dt : 0f, _skip, _auto, words && _menus.Now is VnScreen.None);
        if (!menu) s.played += dt;
    }

    private void Hear(float dt)
    {
        StoryRunner runner = _runner!;
        StoryState s = runner.State;
        if (s.resting == Resting.Ask)
        {
            if (Input.GetKeyDown(KeyCode.Escape)) { _menus!.Open(VnScreen.Menu); return; }
            if (_talk!.Type(Input.inputString, out string answer)) runner.Answer(answer);
            return;
        }
        switch (_talk!.BarClicked(_clicked))
        {
            case "Back": VnGame.Back(); return;
            case "History": _menus!.Open(VnScreen.History); return;
            case "Skip": _skip = !_skip; _auto = false; return;
            case "Auto": _auto = !_auto; _skip = false; return;
            case "Quick Save": QuickSave(); return;
            case "Quick Load": VnGame.Load(VnGame.Quick); return;
            case "Menu": _menus!.Open(VnScreen.Menu); return;
        }
        if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.JoystickButton7)) { _menus!.Open(VnScreen.Menu); return; }
        if (Input.GetKeyDown(KeyCode.F5)) { QuickSave(); return; }
        if (Input.GetKeyDown(KeyCode.F9)) { VnGame.Load(VnGame.Quick); return; }
        if (Input.GetKeyDown(KeyCode.H)) { _menus!.Open(VnScreen.History); return; }
        if (Input.GetMouseButtonDown(1)) { _talk.Hidden = !_talk.Hidden; return; } // the picture without the words
        float wheel = Input.GetAxis("Mouse ScrollWheel");
        if (wheel > 0f || Input.GetKeyDown(KeyCode.Backspace) || Input.GetKeyDown(KeyCode.JoystickButton4)) { VnGame.Back(); return; }
        if (Input.GetKeyDown(KeyCode.S)) { _skip = !_skip; _auto = false; }
        if (Input.GetKeyDown(KeyCode.A)) { _auto = !_auto; _skip = false; }

        bool click = Input.GetMouseButtonDown(0) && !_talk.OnButton();
        bool on = click || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.JoystickButton0) || wheel < 0f;
        if (on && _talk.Hidden) { _talk.Hidden = false; return; }

        if (s.resting == Resting.Choice)
        {
            if (on && _talk.Typing) { _talk.Finish(); return; }
            int chosen = _talk.Chosen(_clicked);
            for (int i = 0; i < 9 && chosen < 0; i++) if (Input.GetKeyDown(KeyCode.Alpha1 + i)) chosen = _talk.Nth(i);
            if (chosen < 0) return;
            VnSounds.Play(World, StoryData.Game.Rules.sounds.choose);
            runner.Choose(chosen);
            VnGame.Save(VnGame.Auto); // so what was chosen is not lost
            return;
        }
        if (s.resting == Resting.Wait)
        {
            _waited += dt;
            if (_waited >= s.seconds || on || _skip) runner.Next();
            return;
        }
        if (s.resting != Resting.Line) return;

        bool read = VnKept.Lines.Contains(runner.LineKey);
        if (_skip || Input.GetKey(KeyCode.LeftControl))
        {
            if (!read && !StoryData.Game.Rules.text.skipUnread) _skip = false; // a line never read: skipping stops there
            else { _skipWait += dt; if (_skipWait > 0.06f) { _skipWait = 0f; _talk.Finish(); Leave(runner); } return; }
        }
        if (_auto && !_talk.Typing && !VnSounds.VoiceGoing(World) && _talk.DoneFor > (StoryData.Game.Rules.text.autoWait + _talk.Length * 0.035f) * VnOptions.AutoWait) { Leave(runner); return; }
        if (!on) return;
        if (_talk.Typing) _talk.Finish(); else Leave(runner);
    }

    // On from a line: it has now been read.
    private static void Leave(StoryRunner runner)
    {
        if (VnKept.Lines.Add(runner.LineKey) && VnKept.Lines.Count % 20 == 0) VnKept.Write();
        runner.Next();
    }

    private void QuickSave() { if (VnGame.Save(VnGame.Quick)) _talk!.Say(StoryData.Game.Rules.messages.saved); }

    private void TakeAway()
    {
        _stage?.Destroy(); _talk?.Destroy(); _menus?.Close();
        _stage = null; _talk = null; _menus = null; _runner = null; _shown = "";
        _clicked.Clear();
    }
}
