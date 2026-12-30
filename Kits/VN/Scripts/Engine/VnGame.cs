// The game as a whole: the title or the story, starting it, saving it, and what is kept between playings. Everything else
// asks here. The game's own code may too: VnGame.Play("card"), VnGame.Event, VnGame.EventDone().
#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.Json;
using Olympus.Audio;
using Olympus.Data;
using Olympus.Saving;

namespace Olympus.Kits.VN;

/// <summary>One in the scene: the visual novel is shown there.</summary>
[Component]
public struct VisualNovel
{
    public VisualNovel() { }
    public bool showTitle = true;       // off: the story begins at once (a talk inside another game: see VnGame.Play)
    public ShortText card;              // where it then begins; empty: Rules, Start
}

public static class VnGame
{
    public static readonly string[] Slots = { "Slot 1", "Slot 2", "Slot 3", "Slot 4", "Slot 5", "Slot 6" };
    public const string Quick = "Quick save", Auto = "Autosave";

    public static StoryData Data => StoryData.Game;
    /// <summary>The story under way; null on the title.</summary>
    public static StoryRunner? Runner { get; private set; }
    public static StoryState? State => Runner?.State;
    /// <summary>Goes up when the story moves in a way the screens must not animate: a save loaded, a step back.</summary>
    public static int Jumps { get; private set; }

    /// <summary>The direction "event ..." was reached: start the minigame of that name, then call EventDone.</summary>
    public static event Action<string>? Event;
    /// <summary>The story ended (the ending's name).</summary>
    public static event Action<string>? Ended;

    /// <summary>Begins a new playing, at a card or at the story's start.</summary>
    public static void Play(string card = "")
    {
        if (Data.Cards.Count == 0) { Debug.LogError("The story has no cards: put a .twt story in Assets, or make one in Tools > VN Studio."); return; }
        Begin(StoryRunner.New(Data, card));
    }

    private static void Begin(StoryRunner runner)
    {
        runner.Problem += what => Debug.LogWarning("Story: " + what);
        Runner = runner;
        Jumps++;
    }

    public static void ToTitle() { Runner = null; Jumps++; }

    public static void EventDone() { if (State?.resting == Resting.Event) Runner!.Next(); }

    public static void Back() { if (Runner?.Back() == true) Jumps++; }

    internal static void Tell(Happening h)
    {
        if (h.Kind == "event")
        {
            if (Event != null) Event(h.What);
            else { Debug.Log($"Story: event '{h.What}' (no game code listens to VnGame.Event, so the story goes on)."); EventDone(); }
        }
        else if (h.Kind == "ending") { VnKept.Endings.Add(h.What); VnKept.Write(); Ended?.Invoke(h.What); }
        else if (h.Kind == "picture") { VnKept.Pictures.Add(h.What); VnKept.Write(); }
    }

    internal static void Forget() { Runner = null; Event = null; Ended = null; Jumps = 0; }

    // --- Saving ----------------------------------------------------------------------------

    public static bool CanSave => State is { resting: not Resting.End };
    public static bool Exists(string slot) => PlayerPrefs.GetString("VN/" + slot).Length > 0;

    public static bool Save(string slot)
    {
        if (!CanSave) return false;
        PlayerPrefs.SetString("VN/" + slot, State!.ToJson());
        PlayerPrefs.SetString("VN/" + slot + "/when", DateTime.Now.ToString("s", CultureInfo.InvariantCulture));
        PlayerPrefs.Save();
        return true;
    }

    public static bool Load(string slot)
    {
        if (StoryState.FromJson(PlayerPrefs.GetString("VN/" + slot)) is not { } state) return false;
        if (StoryData.Find(Data.Cards, state.card) == null) { Debug.LogWarning($"The save is at card '{state.card}', which is no longer in the story."); return false; }
        Begin(new StoryRunner(Data, state));
        return true;
    }

    /// <summary>"The Midnight Platform, 30 Dec 18:30".</summary>
    public static string Describe(string slot)
    {
        if (StoryState.FromJson(PlayerPrefs.GetString("VN/" + slot)) is not { } s) return "Empty";
        string card = StoryData.NameOf(StoryData.Find(Data.Cards, s.card)?.name ?? "", s.card);
        return DateTime.TryParse(PlayerPrefs.GetString("VN/" + slot + "/when"), CultureInfo.InvariantCulture, out DateTime when) ? $"{card}, {when:d MMM HH:mm}" : card;
    }

    public static IEnumerable<string> AllSlots() { yield return Auto; yield return Quick; foreach (string s in Slots) yield return s; }

    public static string Latest()
    {
        string best = "", bestWhen = "";
        foreach (string slot in AllSlots())
        {
            string when = PlayerPrefs.GetString("VN/" + slot + "/when");
            if (Exists(slot) && string.CompareOrdinal(when, bestWhen) > 0) { best = slot; bestWhen = when; }
        }
        return best;
    }

    // --- Play From Here --------------------------------------------------------------------

    /// <summary>The card VN Studio asked Play to begin at, kept in the project's Library (never in a built game).</summary>
    public static string PlayFrom
    {
        get { try { return File.Exists(PlayFromFile) ? File.ReadAllText(PlayFromFile).Trim() : ""; } catch (IOException) { return ""; } }
        set
        {
            Directory.CreateDirectory(Path.GetDirectoryName(PlayFromFile)!);
            if (value.Length > 0) File.WriteAllText(PlayFromFile, value); else File.Delete(PlayFromFile);
        }
    }
    private static string PlayFromFile => Path.Combine(Path.GetDirectoryName(DataFiles.Folder.TrimEnd('/', '\\')) ?? "", "Library", "VnPlayFrom.txt");
}

/// <summary>What is kept whatever is loaded or begun again: lines read, pictures seen, endings reached.</summary>
public static class VnKept
{
    private sealed class Kept { public HashSet<string> lines = new(), pictures = new(), endings = new(); }
    private static Kept _kept = new();
    private static readonly JsonSerializerOptions Options = new() { IncludeFields = true };

    public static HashSet<string> Lines => _kept.lines;
    public static HashSet<string> Pictures => _kept.pictures;
    public static HashSet<string> Endings => _kept.endings;

    public static void Read()
    {
        try { _kept = JsonSerializer.Deserialize<Kept>(PlayerPrefs.GetString("VN/kept", "{}"), Options) ?? new Kept(); }
        catch (JsonException) { _kept = new Kept(); }
    }
    public static void Write() { PlayerPrefs.SetString("VN/kept", JsonSerializer.Serialize(_kept, Options)); PlayerPrefs.Save(); }
}

/// <summary>The player's own settings, kept between runs.</summary>
public static class VnOptions
{
    public static float TextSpeed = 1f, TextSize = 1f, AutoWait = 1f, Master = 1f, Music = 0.8f, Effects = 1f, Voices = 1f;
    public static bool Shakes = true, Flashes = true;
    private static bool _changed;
    private static Entity _mixer;

    public static void Read()
    {
        TextSpeed = PlayerPrefs.GetFloat("VN/textSpeed", 1f); TextSize = PlayerPrefs.GetFloat("VN/textSize", 1f); AutoWait = PlayerPrefs.GetFloat("VN/autoWait", 1f);
        Master = PlayerPrefs.GetFloat("VN/master", 1f); Music = PlayerPrefs.GetFloat("VN/music", 0.8f); Effects = PlayerPrefs.GetFloat("VN/effects", 1f); Voices = PlayerPrefs.GetFloat("VN/voices", 1f);
        Shakes = PlayerPrefs.GetInt("VN/shakes", 1) != 0; Flashes = PlayerPrefs.GetInt("VN/flashes", 1) != 0;
        _changed = true;
    }

    public static void Write()
    {
        PlayerPrefs.SetFloat("VN/textSpeed", TextSpeed); PlayerPrefs.SetFloat("VN/textSize", TextSize); PlayerPrefs.SetFloat("VN/autoWait", AutoWait);
        PlayerPrefs.SetFloat("VN/master", Master); PlayerPrefs.SetFloat("VN/music", Music); PlayerPrefs.SetFloat("VN/effects", Effects); PlayerPrefs.SetFloat("VN/voices", Voices);
        PlayerPrefs.SetInt("VN/shakes", Shakes ? 1 : 0); PlayerPrefs.SetInt("VN/flashes", Flashes ? 1 : 0);
        PlayerPrefs.Save();
        _changed = true;
    }

    public static void Changed() => _changed = true;

    internal static void Apply(World world)
    {
        if (!_changed && world.IsAlive(_mixer)) return;
        _mixer = Entity.none;
        world.Each((Entity e, ref AudioSettings s) => _mixer = e);
        if (_mixer.isNone)
        {
            _mixer = world.CreateEntity();
            world.SetName(_mixer, "Volumes");
            world.Add(_mixer, new DontSave());
            world.Add(_mixer, new AudioSettings());
        }
        ref AudioSettings now = ref world.Get<AudioSettings>(_mixer);
        now.masterVolume = Master; now.effectsVolume = Effects; now.musicVolume = Music; now.voiceVolume = Voices;
        _changed = false;
    }
}
