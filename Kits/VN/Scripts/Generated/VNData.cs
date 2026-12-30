// Made by the Olympus editor from the VN kit's schemas (Kits/VN/Schema). Do not edit:
// change the schema (or the data, in the Data Editor) instead; this file is written again.
#nullable enable
using System.Collections.Generic;
using Olympus.Data;

namespace Olympus.Kits.VN;

/// <summary>The title screen.</summary>
public sealed class VnRulesTitle
{
    public string name = "";
    public string subtitle = "";
    /// <summary>(an id in Backgrounds)</summary>
    public string background = "";
    /// <summary>(an id in Sounds)</summary>
    public string music = "";
}

/// <summary>How words are shown.</summary>
public sealed class VnRulesText
{
    /// <summary>Letters a second, at the middle of the player's own setting.</summary>
    public float speed = 45.0f;
    /// <summary>At the player's Text Size of 100%.</summary>
    public float size = 34.0f;
    /// <summary>Seconds Auto waits after a line, before what its length adds.</summary>
    public float autoWait = 1.2f;
    /// <summary>Skip also goes through lines never read before.</summary>
    public bool skipUnread = false;
}

/// <summary>Colours.</summary>
public sealed class VnRulesLook
{
    /// <summary>Behind the words.</summary>
    public float[] box = new float[] { 0.03f, 0.04f, 0.08f, 0.86f };
    public float[] words = new float[] { 0.95f, 0.95f, 0.97f, 1.0f };
    /// <summary>What is chosen, and headings.</summary>
    public float[] accent = new float[] { 0.98f, 0.78f, 0.42f, 1.0f };
    public float[] faint = new float[] { 0.62f, 0.66f, 0.75f, 1.0f };
    /// <summary>How bright characters are while someone else speaks. 1: no change.</summary>
    public float notSpeaking = 0.55f;
}

/// <summary>VnRules.affectionStages</summary>
public sealed class VnRulesAffectionStages
{
    public string name = "";
    /// <summary>Affection at which it begins.</summary>
    public float from = 0.0f;
}

/// <summary>The game's own sounds.</summary>
public sealed class VnRulesSounds
{
    /// <summary>(an id in Sounds)</summary>
    public string choose = "";
    /// <summary>(an id in Sounds)</summary>
    public string item = "";
}

/// <summary>What the game says. {0} is the thing's name.</summary>
public sealed class VnRulesMessages
{
    public string gotItem = "Received: {0}";
    public string lostItem = "Gave away: {0}";
    public string quest = "Journal: {0}";
    public string note = "New entry: {0}";
    public string picture = "Added to the gallery: {0}";
    public string saved = "Saved";
    /// <summary>Whoever has not been introduced.</summary>
    public string unknownName = "????";
    public string end = "The End";
}

/// <summary>Card.pages</summary>
public sealed class CardPages
{
    /// <summary>A character's id or name. Empty: narration.</summary>
    public string speaker = "";
    /// <summary>(shown exactly as written)</summary>
    public string text = "";
    /// <summary>The look the speaker takes for this line and keeps after.</summary>
    public string mood = "";
    /// <summary>(an id in Sounds)</summary>
    public string voice = "";
    /// <summary>What happens as the line begins, one a row: show maya worried left; music rain; give coffee. The manual lists them all.</summary>
    public List<string> directions = new();
}

/// <summary>Card.choices</summary>
public sealed class CardChoices
{
    /// <summary>Empty, and the only one: the story goes on to it by itself.</summary>
    public string text = "";
    /// <summary>(an id in Cards)</summary>
    public string next = "";
    /// <summary>Offered only when this holds: affection(julian) >= 5 and has(coffee).</summary>
    public string onlyIf = "";
    /// <summary>Shown greyed when it does not hold, rather than left out.</summary>
    public bool showLocked = false;
    /// <summary>What choosing it does: affection julian +2.</summary>
    public List<string> directions = new();
}

/// <summary>The choices of Character.place.</summary>
public enum CharacterPlace
{
    Right,
    Left,
    Center,
}

/// <summary>Character.looks</summary>
public sealed class CharacterLooks
{
    public string mood = "";
    public string picture = "";
}

/// <summary>Character.facts</summary>
public sealed class CharacterFacts
{
    public string id = "";
    public string text = "";
}

/// <summary>The game as a whole: its title, how words are shown, and what it says.</summary>
public sealed class VnRules
{
    /// <summary>Its id, unique in Rules: what references to it say.</summary>
    public string id = "";
    /// <summary>The title screen.</summary>
    public VnRulesTitle title = new();
    /// <summary>The card a new game begins at. Empty: the story's own first card. (an id in Cards)</summary>
    public string start = "";
    /// <summary>What {name} says until the player is asked.</summary>
    public string playerName = "You";
    /// <summary>How words are shown.</summary>
    public VnRulesText text = new();
    /// <summary>Colours.</summary>
    public VnRulesLook look = new();
    /// <summary>What an affection is called, lowest first.</summary>
    public List<VnRulesAffectionStages> affectionStages = new();
    /// <summary>The game's own sounds.</summary>
    public VnRulesSounds sounds = new();
    /// <summary>What the game says. {0} is the thing's name.</summary>
    public VnRulesMessages messages = new();
}

/// <summary>The story: each card is a run of lines, then its choices or the card that follows.</summary>
public sealed class Card
{
    /// <summary>Its id, unique in Cards: what references to it say.</summary>
    public string id = "";
    public string name = "";
    /// <summary>Where the story begins.</summary>
    public bool start = false;
    /// <summary>Shown as the card begins. Empty: whatever is showing stays. (an id in Backgrounds)</summary>
    public string background = "";
    /// <summary>Played as the card begins. Empty: whatever is playing goes on. (an id in Sounds)</summary>
    public string music = "";
    /// <summary>The lines, in order.</summary>
    public List<CardPages> pages = new();
    public List<CardChoices> choices = new();
    /// <summary>Follows on, if there are no choices to make. (an id in Cards)</summary>
    public string next = "";
    /// <summary>A card nothing follows is an ending: its name, kept in the player's record.</summary>
    public string ending = "";
    public float mapX = 0.0f;
    public float mapY = 0.0f;
    /// <summary>The story this card was written in (a .twt or .yarn in Assets). Change its words there. Empty: written here.</summary>
    public string source = "";
    /// <summary>Which passage of that story it is.</summary>
    public string passage = "";
}

/// <summary>Numbers the story remembers.</summary>
public sealed class Variable
{
    /// <summary>Its id, unique in Variables: what references to it say.</summary>
    public string id = "";
    public string name = "";
    /// <summary>At the start.</summary>
    public float value = 0.0f;
}

/// <summary>Who is in the story, and their looks.</summary>
public sealed class Character
{
    /// <summary>Its id, unique in Characters: what references to it say.</summary>
    public string id = "";
    public string name = "";
    /// <summary>Their name's colour.</summary>
    public float[] color = new float[] { 1.0f, 1.0f, 1.0f, 1.0f };
    /// <summary>The one the player is: called by the name the player typed, if they were asked for one.</summary>
    public bool player = false;
    /// <summary>Shown as ???? until the direction 'introduce'.</summary>
    public bool unknown = false;
    /// <summary>Where they stand unless a direction says.</summary>
    public CharacterPlace place = CharacterPlace.Right;
    /// <summary>How tall their picture is, against the screen's height.</summary>
    public float height = 0.9f;
    /// <summary>Their picture's width against its height.</summary>
    public float shape = 0.5f;
    /// <summary>The first is how they usually look. No picture: a plain figure stands in.</summary>
    public List<CharacterLooks> looks = new();
    /// <summary>What they feel at the start.</summary>
    public float affection = 0.0f;
    /// <summary>On the Cast screen.</summary>
    public bool showAffection = true;
    /// <summary>What the player reads on the Cast screen. (shown exactly as written)</summary>
    public string about = "";
    /// <summary>Added to the Cast screen by the direction 'fact'.</summary>
    public List<CharacterFacts> facts = new();
    /// <summary>From the story file, for whoever is making the game. Never shown to the player. (shown exactly as written)</summary>
    public string writersNotes = "";
    /// <summary>The story this came from (a .twt in Assets). Empty: made here.</summary>
    public string source = "";
    /// <summary>Which card of that story it is.</summary>
    public string sourceKey = "";
}

/// <summary>Places, as pictures.</summary>
public sealed class Background
{
    /// <summary>Its id, unique in Backgrounds: what references to it say.</summary>
    public string id = "";
    public string name = "";
    public string picture = "";
    /// <summary>Shown when there is no picture.</summary>
    public float[] color = new float[] { 0.12f, 0.14f, 0.2f, 1.0f };
    /// <summary>The story this came from (a .twt in Assets). Empty: made here.</summary>
    public string source = "";
    /// <summary>Which card of that story it is.</summary>
    public string sourceKey = "";
}

/// <summary>Music, effects and voices.</summary>
public sealed class Sound
{
    /// <summary>Its id, unique in Sounds: what references to it say.</summary>
    public string id = "";
    public string name = "";
    public string clip = "";
    public float volume = 1.0f;
}

/// <summary>What can be given to the player.</summary>
public sealed class Item
{
    /// <summary>Its id, unique in Items: what references to it say.</summary>
    public string id = "";
    public string name = "";
    public string picture = "";
    /// <summary>(shown exactly as written)</summary>
    public string about = "";
    /// <summary>Something to read: a letter, a book.</summary>
    public List<string> pages = new();
    /// <summary>From the story file, for whoever is making the game. Never shown to the player. (shown exactly as written)</summary>
    public string writersNotes = "";
    /// <summary>The story this came from (a .twt in Assets). Empty: made here.</summary>
    public string source = "";
    /// <summary>Which card of that story it is.</summary>
    public string sourceKey = "";
}

/// <summary>The Journal's threads.</summary>
public sealed class Quest
{
    /// <summary>Its id, unique in Quests: what references to it say.</summary>
    public string id = "";
    public string name = "";
    /// <summary>What the Journal says at stage 1, 2, 3...</summary>
    public List<string> stages = new();
}

/// <summary>The Journal's entries about the world.</summary>
public sealed class Note
{
    /// <summary>Its id, unique in Notes: what references to it say.</summary>
    public string id = "";
    public string name = "";
    /// <summary>(shown exactly as written)</summary>
    public string text = "";
}

/// <summary>Full-screen pictures, kept in the gallery once seen.</summary>
public sealed class GalleryPicture
{
    /// <summary>Its id, unique in Gallery: what references to it say.</summary>
    public string id = "";
    public string name = "";
    public string picture = "";
}

/// <summary>Every VN table, read from the project's Data folder when first used, and again whenever
/// the data changes (saved in the Data Editor).</summary>
public static class VNData
{
    /// <summary>Rules (one row).</summary>
    public static VnRules Rules => DataFiles.Single(ref _Rules, "VN/Rules.json");
    private static DataFiles.Cached<VnRules>? _Rules;
    /// <summary>Cards, by id: VNData.Cards["some_id"].</summary>
    public static DataTable<Card> Cards => DataFiles.Table(ref _Cards, "VN/Cards.json", row => row.id);
    private static DataFiles.Cached<Card>? _Cards;
    /// <summary>Variables, by id: VNData.Variables["some_id"].</summary>
    public static DataTable<Variable> Variables => DataFiles.Table(ref _Variables, "VN/Variables.json", row => row.id);
    private static DataFiles.Cached<Variable>? _Variables;
    /// <summary>Characters, by id: VNData.Characters["some_id"].</summary>
    public static DataTable<Character> Characters => DataFiles.Table(ref _Characters, "VN/Characters.json", row => row.id);
    private static DataFiles.Cached<Character>? _Characters;
    /// <summary>Backgrounds, by id: VNData.Backgrounds["some_id"].</summary>
    public static DataTable<Background> Backgrounds => DataFiles.Table(ref _Backgrounds, "VN/Backgrounds.json", row => row.id);
    private static DataFiles.Cached<Background>? _Backgrounds;
    /// <summary>Sounds, by id: VNData.Sounds["some_id"].</summary>
    public static DataTable<Sound> Sounds => DataFiles.Table(ref _Sounds, "VN/Sounds.json", row => row.id);
    private static DataFiles.Cached<Sound>? _Sounds;
    /// <summary>Items, by id: VNData.Items["some_id"].</summary>
    public static DataTable<Item> Items => DataFiles.Table(ref _Items, "VN/Items.json", row => row.id);
    private static DataFiles.Cached<Item>? _Items;
    /// <summary>Quests, by id: VNData.Quests["some_id"].</summary>
    public static DataTable<Quest> Quests => DataFiles.Table(ref _Quests, "VN/Quests.json", row => row.id);
    private static DataFiles.Cached<Quest>? _Quests;
    /// <summary>Notes, by id: VNData.Notes["some_id"].</summary>
    public static DataTable<Note> Notes => DataFiles.Table(ref _Notes, "VN/Notes.json", row => row.id);
    private static DataFiles.Cached<Note>? _Notes;
    /// <summary>Gallery, by id: VNData.Gallery["some_id"].</summary>
    public static DataTable<GalleryPicture> Gallery => DataFiles.Table(ref _Gallery, "VN/Gallery.json", row => row.id);
    private static DataFiles.Cached<GalleryPicture>? _Gallery;
}
