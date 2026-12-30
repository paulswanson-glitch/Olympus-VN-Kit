// What is behind the words: the background, whoever is on, a full-screen picture, the shake and the flash. It follows the
// story's state: fading from what is shown to what should be.
#nullable enable
using System;
using System.Collections.Generic;
using Olympus.UI;

namespace Olympus.Kits.VN;

internal sealed class StageView
{
    private sealed class Figure { public Entity Root, Body, Head; public string Picture = "?"; public float Alpha, X, Light = 1f; public bool Leaving; }

    private const float FadeSeconds = 0.8f, FigureSeconds = 0.3f;
    private readonly World _world;
    private readonly Entity _root, _backs, _cast, _pictureShade, _picture, _flash;
    private readonly Dictionary<string, Figure> _figures = new();
    private Entity _back, _old;
    private string _background = "\n", _shown = "";
    private float _backAlpha = 1f, _pictureAlpha, _shake, _flashLeft;
    private Vector4 _flashColour;

    public StageView(World world)
    {
        _world = world;
        _root = Ui.Fill(world, Entity.none, "Stage", 0);
        _backs = Ui.Fill(world, _root, "Backgrounds");
        _cast = Ui.Fill(world, _root, "Cast");
        _pictureShade = Ui.Box(world, Ui.Fill(world, _root, "Picture shade"), Vector4.zero);
        _picture = Ui.Box(world, Ui.Piece(world, _root, "Picture", 0.5f, 0.5f, 1920f, 1080f), Vector4.zero);
        _flash = Ui.Box(world, Ui.Fill(world, Entity.none, "Flash", 150), Vector4.zero);
    }

    public void Destroy() { Ui.Destroy(_world, _root); Ui.Destroy(_world, _flash); }

    public static float ScreenWidth => 1080f * Math.Max(1, Screen.width) / Math.Max(1, Screen.height);

    public void Shake(float seconds) { if (VnOptions.Shakes) _shake = Math.Max(_shake, seconds); }
    public void Flash(string colour)
    {
        if (!VnOptions.Flashes) return;
        _flashLeft = 0.45f;
        _flashColour = colour switch { "red" => new(0.9f, 0.1f, 0.05f, 1f), "black" => new(0f, 0f, 0f, 1f), _ => new(1f, 1f, 1f, 1f) };
    }

    /// <summary>Moves on by a frame. At once: no fading (a save loaded, a step back, a cut).</summary>
    public void Update(StoryRunner? runner, string background, float dt, bool atOnce)
    {
        StoryData data = StoryData.Game;
        ShowBackground(background, dt, atOnce);

        // Who is on.
        float wide = ScreenWidth;
        var here = new HashSet<string>();
        if (runner != null)
        {
            var places = new Dictionary<CharacterPlace, int>();
            foreach (OnStage on in runner.State.stage)
            {
                if (StoryData.Find(data.Characters, on.who) is not { } who) continue;
                here.Add(on.who);
                int before = places.GetValueOrDefault(on.place);
                places[on.place] = before + 1;
                float x = on.place switch { CharacterPlace.Left => -0.26f, CharacterPlace.Right => 0.26f, _ => 0f } * wide + before * (on.place == CharacterPlace.Right ? -190f : 190f);
                ShowFigure(who, on, x, runner.State.speaker, dt, atOnce);
            }
        }
        foreach ((string id, Figure f) in new List<KeyValuePair<string, Figure>>(_figures))
        {
            if (here.Contains(id)) continue;
            f.Alpha -= atOnce ? 1f : dt / FigureSeconds;
            if (f.Alpha > 0f) { Tint(f); continue; }
            Ui.Destroy(_world, f.Root);
            _figures.Remove(id);
        }

        // A full-screen picture.
        string picture = runner?.State.picture ?? "";
        if (picture.Length > 0 && picture != _shown)
        {
            _shown = picture;
            _pictureAlpha = 0f;
            ref Image image = ref _world.Get<Image>(_picture);
            image.texture = Assets.FindTexture(StoryData.Find(data.Gallery, picture)?.picture ?? "");
        }
        _pictureAlpha = Toward(_pictureAlpha, picture.Length > 0 ? 1f : 0f, atOnce ? 1f : dt / FadeSeconds);
        if (picture.Length == 0 && _pictureAlpha <= 0f) _shown = "";
        Cover(_picture);
        Ui.Colour(_world, _picture, new Vector4(1f, 1f, 1f, _pictureAlpha));
        Ui.Colour(_world, _pictureShade, new Vector4(0f, 0f, 0f, _pictureAlpha));

        _shake = atOnce ? 0f : Math.Max(0f, _shake - dt);
        float strength = Math.Min(1f, _shake * 3f) * 16f;
        _world.Get<RectTransform>(_root).anchoredPosition = new Vector2(Random.Range(-strength, strength), Random.Range(-strength, strength));
        _flashLeft = atOnce ? 0f : Math.Max(0f, _flashLeft - dt);
        Ui.Colour(_world, _flash, new Vector4(_flashColour.x, _flashColour.y, _flashColour.z, _flashLeft / 0.45f));
    }

    private void ShowBackground(string id, float dt, bool atOnce)
    {
        if (id != _background)
        {
            Ui.Destroy(_world, _old);
            _old = _back;
            _background = id;
            _backAlpha = 0f;
            _back = Ui.Box(_world, Ui.Piece(_world, _backs, "Background: " + id, 0.5f, 0.5f, 1920f, 1080f), Vector4.zero);
            if (StoryData.Find(StoryData.Game.Backgrounds, id)?.picture is { Length: > 0 } path) _world.Get<Image>(_back).texture = Assets.FindTexture(path);
        }
        _backAlpha = atOnce ? 1f : Math.Min(1f, _backAlpha + dt / FadeSeconds);
        if (_backAlpha >= 1f && !_old.isNone) { Ui.Destroy(_world, _old); _old = Entity.none; }
        Background? row = StoryData.Find(StoryData.Game.Backgrounds, id);
        Vector4 tint = row == null ? new Vector4(0f, 0f, 0f, 1f) : row.picture.Length > 0 ? new Vector4(1f, 1f, 1f, 1f) : StoryData.Colour(row.color);
        Ui.Colour(_world, _back, new Vector4(tint.x, tint.y, tint.z, _backAlpha));
        Cover(_back);
        if (!_old.isNone) Cover(_old);
    }

    // A 16:9 picture made to fill the screen whatever its shape, a little over so a shake shows no edge.
    private void Cover(Entity piece)
    {
        float wide = Math.Max(ScreenWidth, 1920f) + 60f;
        _world.Get<RectTransform>(piece).sizeDelta = new Vector2(wide, wide * 9f / 16f);
    }

    private void ShowFigure(Character who, OnStage on, float x, string speaker, float dt, bool atOnce)
    {
        CharacterLooks? look = who.looks.Find(l => string.Equals(l.mood, on.mood, StringComparison.OrdinalIgnoreCase)) ?? (who.looks.Count > 0 ? who.looks[0] : null);
        string picture = look?.picture ?? "";
        float high = 1080f * who.height, wide = high * who.shape;
        if (!_figures.TryGetValue(who.id, out Figure? f))
        {
            f = new Figure { X = x, Root = Ui.Piece(_world, _cast, "Character: " + who.id, 0.5f, 0f, wide, high) };
            f.Body = Ui.Box(_world, Ui.Fill(_world, f.Root, "Body"), Vector4.zero);
            _figures[who.id] = f;
        }
        if (picture != f.Picture)
        {
            f.Picture = picture;
            ref Image image = ref _world.Get<Image>(f.Body);
            image.texture = Assets.FindTexture(picture);
            Ui.Destroy(_world, f.Head);
            f.Head = Entity.none;
            ref RectTransform body = ref _world.Get<RectTransform>(f.Body);
            // No picture yet: a plain figure, shoulders and a head, in the colour of their name.
            body.anchorMin = picture.Length > 0 ? Vector2.zero : new Vector2(0.18f, 0f);
            body.anchorMax = picture.Length > 0 ? Vector2.one : new Vector2(0.82f, 0.66f);
            if (picture.Length == 0)
            {
                f.Head = Ui.Box(_world, Ui.Piece(_world, f.Root, "Head", 0.5f, 0.86f, high * 0.2f, high * 0.2f), Vector4.zero);
                _world.Get<Image>(f.Head).round = true;
            }
        }
        f.Alpha = atOnce ? 1f : Math.Min(1f, f.Alpha + dt / FigureSeconds);
        f.X = atOnce ? x : Mathf.Lerp(f.X, x, 1f - MathF.Exp(-9f * dt));
        bool quiet = speaker.Length > 0 && speaker != who.id;
        f.Light = Toward(f.Light, quiet ? StoryData.Game.Rules.look.notSpeaking : 1f, atOnce ? 1f : dt * 4f);
        ref RectTransform place = ref _world.Get<RectTransform>(f.Root);
        place.anchoredPosition = new Vector2(f.X, (f.Alpha - 1f) * 24f);
        place.sizeDelta = new Vector2(wide, high);
        Tint(f, StoryData.Colour(who.color));
    }

    private void Tint(Figure f, Vector4? plain = null)
    {
        float light = f.Light;
        Vector4 now = _world.Get<Image>(f.Body).color;
        Vector4 c = f.Picture.Length > 0 ? new Vector4(light, light, light, f.Alpha)
            : plain is { } p ? new Vector4(p.x * light * 0.6f, p.y * light * 0.6f, p.z * light * 0.6f, f.Alpha) : new Vector4(now.x, now.y, now.z, f.Alpha);
        Ui.Colour(_world, f.Body, c);
        if (!f.Head.isNone) Ui.Colour(_world, f.Head, c);
    }

    private static float Toward(float now, float to, float step) => now < to ? Math.Min(to, now + step) : Math.Max(to, now - step);
}
