// Music that changes with the story, and sounds and voices heard once.
#nullable enable
using System.Collections.Generic;
using Olympus.Audio;

namespace Olympus.Kits.VN;

public static class VnSounds
{
    private static Entity _music, _voice;
    private static string _playing = "";
    private static readonly List<(Entity what, double until)> Going = new();

    internal static void Forget() { _music = _voice = Entity.none; _playing = ""; Going.Clear(); }

    /// <summary>This music, or none, from now on. Asked again each frame: only a change does anything.</summary>
    public static void Music(World world, string id)
    {
        if (_playing == id) return;
        _playing = id;
        if (world.IsAlive(_music)) world.DestroyEntity(_music);
        if (StoryData.Find(StoryData.Game.Sounds, id) is not { } sound || sound.clip.Length == 0) return;
        _music = Thing(world, "Music: " + id);
        world.Add(_music, new MusicZone { clip = Assets.FindSound(sound.clip), volume = sound.volume, everywhere = true, loop = true });
    }

    public static void Play(World world, string id, bool voice = false)
    {
        if (voice && world.IsAlive(_voice)) world.DestroyEntity(_voice);
        if (StoryData.Find(StoryData.Game.Sounds, id) is not { } sound || sound.clip.Length == 0) return;
        AudioClipRef clip = Assets.FindSound(sound.clip);
        if (clip.id.isNone) return;
        Entity e = Thing(world, (voice ? "Voice: " : "Sound: ") + id);
        var source = new AudioSource { clip = clip, playOnAwake = false, volume = sound.volume, spatialBlend = 0f, group = voice ? 3 : 0 };
        source.Play();
        world.Add(e, source);
        if (voice) _voice = e;
        Going.Add((e, Time.realtimeSinceStartupAsDouble + 1.0));
    }

    public static bool VoiceGoing(World world) => world.IsAlive(_voice) && world.Get<AudioSource>(_voice).isPlaying;

    internal static void Tidy(World world)
    {
        for (int i = Going.Count - 1; i >= 0; i--)
        {
            (Entity what, double until) = Going[i];
            if (world.IsAlive(what) && (Time.realtimeSinceStartupAsDouble < until || world.Get<AudioSource>(what).isPlaying)) continue;
            if (world.IsAlive(what)) world.DestroyEntity(what);
            Going.RemoveAt(i);
        }
    }

    private static Entity Thing(World world, string name)
    {
        Entity e = world.CreateEntity();
        world.SetName(e, name);
        world.Add(e, new DontSave());
        world.Add(e, new Transform());
        return e;
    }
}
