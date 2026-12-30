// The few pieces the kit's screens are made of: boxes, words and buttons, in one look (Ui.Look) a game can change.
#nullable enable
using System.Collections.Generic;
using Olympus.UI;

namespace Olympus.Kits.VN;

/// <summary>The engine's drawing order for UI pieces with the same parent (lower first). Not yet among the C# components: found by its name.</summary>
public struct SiblingIndex
{
    public int index;
}

/// <summary>The colours of every screen of the kit: those of Rules, Look, and a few made from them.</summary>
public sealed class UiLook
{
    public Vector4 Text => StoryData.Colour(StoryData.Game.Rules.look.words);
    public Vector4 Hot => StoryData.Colour(StoryData.Game.Rules.look.accent);
    public Vector4 Faint => StoryData.Colour(StoryData.Game.Rules.look.faint);
    public Vector4 Box => StoryData.Colour(StoryData.Game.Rules.look.box);
    public Vector4 Shade => new(Box.x, Box.y, Box.z, 0.9f);
    public Vector4 Button => new(Box.x + 0.05f, Box.y + 0.06f, Box.z + 0.08f, 0.88f);
    public Vector4 ButtonChosen => new(Hot.x * 0.42f, Hot.y * 0.42f, Hot.z * 0.42f, 0.96f);
    public float Title = 96f, Heading = 50f, Words = 30f, Small = 22f;
}

public static class Ui
{
    public static UiLook Look = new();
    private static int _made;
    private static readonly Dictionary<Entity, string> Shown = new();

    /// <summary>A piece: its pivot at a point of its parent (0,0 bottom left; 1,1 top right), moved by an offset. No parent: of the screen, drawn at `order`.</summary>
    public static Entity Piece(World world, Entity parent, string name, float anchorX, float anchorY, float width, float height, float x = 0f, float y = 0f, int order = 0)
    {
        var anchor = new Vector2(anchorX, anchorY);
        return Piece(world, parent, name, new RectTransform { anchorMin = anchor, anchorMax = anchor, pivot = anchor, anchoredPosition = new Vector2(x, y), sizeDelta = new Vector2(width, height) }, order);
    }

    /// <summary>A piece that fills its parent.</summary>
    public static Entity Fill(World world, Entity parent, string name, int order = 0) =>
        Piece(world, parent, name, new RectTransform { anchorMin = Vector2.zero, anchorMax = Vector2.one, pivot = new Vector2(0.5f, 0.5f), anchoredPosition = Vector2.zero, sizeDelta = Vector2.zero }, order);

    private static Entity Piece(World world, Entity parent, string name, RectTransform place, int order)
    {
        Entity e = world.CreateEntity();
        world.SetName(e, name);
        world.Add(e, place);
        world.Add(e, new DontSave());
        if (!parent.isNone) world.Add(e, new Parent { parent = parent });
        world.Add(e, new SiblingIndex { index = parent.isNone ? order : 1000 + _made++ % 1_000_000 });
        return e;
    }

    public static Entity Box(World world, Entity piece, Vector4 colour)
    {
        world.Add(piece, new Image { color = colour, fillAmount = 1f });
        return piece;
    }

    /// <summary>Words. Alignment 0 left, 1 centre, 2 right.</summary>
    public static Entity Words(World world, Entity piece, string text, float size, int alignment = 0, Vector4? colour = null, bool wrap = false, int vertical = 1)
    {
        world.Add(piece, new Text { fontSize = size, color = colour ?? Look.Text, alignment = alignment, verticalAlignment = vertical, wrap = wrap });
        Shown.Remove(piece);
        Set(world, piece, text);
        return piece;
    }

    /// <summary>Changes what a label says (nothing is done if it says it already).</summary>
    public static void Set(World world, Entity label, string text)
    {
        if (!world.IsAlive(label) || !world.Has<Text>(label) || (Shown.TryGetValue(label, out string? now) && now == text)) return;
        if (Shown.Count > 400) Shown.Clear();
        Shown[label] = text;
        // Short words fit in the component; longer ones are kept beside it.
        bool fits = System.Text.Encoding.UTF8.GetByteCount(text) <= 63;
        world.Get<Text>(label).Value = fits ? text : "";
        UIText.Set(label, fits ? "" : text);
    }

    public static void Colour(World world, Entity e, Vector4 colour)
    {
        if (!world.IsAlive(e)) return;
        if (world.Has<Text>(e)) world.Get<Text>(e).color = colour;
        else if (world.Has<Image>(e)) world.Get<Image>(e).color = colour;
    }

    /// <summary>Takes a screen away: the piece and everything under it.</summary>
    public static void Destroy(World world, Entity root)
    {
        if (!world.IsAlive(root)) return;
        foreach (Entity child in world.GetChildren(root)) Destroy(world, child);
        world.DestroyEntity(root);
    }

    /// <summary>Gives a button the keyboard and gamepad focus.</summary>
    public static void Focus(World world, Entity button)
    {
        Entity navigator = Entity.none;
        world.Each((Entity e, ref UINavigation n) => navigator = e);
        if (navigator.isNone)
        {
            navigator = world.CreateEntity();
            world.SetName(navigator, "UI Navigation");
            world.Add(navigator, new DontSave());
            world.Add(navigator, new UINavigation { wrapAround = true, stickMoves = true });
        }
        world.Get<UINavigation>(navigator).focused = button;
    }

    public static Entity Focused(World world)
    {
        Entity focused = Entity.none;
        world.Each((Entity e, ref UINavigation n) => focused = n.focused);
        return focused;
    }
}
