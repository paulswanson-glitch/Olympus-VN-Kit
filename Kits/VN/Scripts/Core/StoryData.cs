// The kit's tables as the story reads them: the project's own (VNData), or a test's.
#nullable enable
using System;
using System.Collections.Generic;
using Olympus.Data;

namespace Olympus.Kits.VN;

public class StoryData
{
    /// <summary>The project's tables as they are now: saved in the editor in the middle of a game, they change in it.</summary>
    public static StoryData Game { get; } = new();

    public virtual VnRules Rules => VNData.Rules;
    public virtual DataTable<Card> Cards => VNData.Cards;
    public virtual DataTable<Character> Characters => VNData.Characters;
    public virtual DataTable<Background> Backgrounds => VNData.Backgrounds;
    public virtual DataTable<Sound> Sounds => VNData.Sounds;
    public virtual DataTable<Item> Items => VNData.Items;
    public virtual DataTable<Quest> Quests => VNData.Quests;
    public virtual DataTable<Note> Notes => VNData.Notes;
    public virtual DataTable<GalleryPicture> Gallery => VNData.Gallery;
    public virtual DataTable<Variable> Variables => VNData.Variables;

    /// <summary>A row by its id, or null.</summary>
    public static T? Find<T>(DataTable<T> table, string? id) where T : class => !string.IsNullOrEmpty(id) && table.TryGet(id, out T row) ? row : null;

    /// <summary>A character by id, or by name as a writer writes it ("Maya").</summary>
    public Character? Who(string? speaker)
    {
        if (string.IsNullOrWhiteSpace(speaker)) return null;
        if (Find(Characters, speaker) is { } byId) return byId;
        foreach (Character c in Characters)
            if (string.Equals(c.name, speaker, StringComparison.OrdinalIgnoreCase) || string.Equals(c.id, speaker, StringComparison.OrdinalIgnoreCase)) return c;
        return null;
    }

    /// <summary>The card a new game begins at: the Rules', the one marked Start, or the first.</summary>
    public string FirstCard()
    {
        if (Find(Cards, Rules.start) != null) return Rules.start;
        foreach (Card c in Cards) if (c.start) return c.id;
        return Cards.Count > 0 ? Cards[0].id : "";
    }

    public string AffectionStage(double affection)
    {
        string name = "";
        foreach (VnRulesAffectionStages stage in Rules.affectionStages) if (affection >= stage.from) name = stage.name;
        return name;
    }

    /// <summary>A colour as the tables keep it.</summary>
    public static Vector4 Colour(float[] c) => c.Length >= 4 ? new Vector4(c[0], c[1], c[2], c[3]) : new Vector4(1f, 1f, 1f, 1f);

    /// <summary>A thing's name to show: its own, or its id tidied.</summary>
    public static string NameOf(string name, string id) => name.Length > 0 ? name : id.Replace('_', ' ');
}
