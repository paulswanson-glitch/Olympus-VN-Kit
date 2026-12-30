// Small sums and conditions a story asks: "courage + 1", "affection(julian) >= 5 and not has(coffee)".
#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;

namespace Olympus.Kits.VN;

/// <summary>What a condition can ask of the game.</summary>
public interface IStoryFacts
{
    double Variable(string name);
    /// <summary>has(item), affection(character), quest(id), met(character), knows(character fact), seen(card), note(id), picture(id).</summary>
    double Ask(string question, string[] about);
}

public static class Condition
{
    public static readonly string[] Questions = { "has", "affection", "quest", "met", "knows", "seen", "note", "picture" };

    /// <summary>True when it holds. An empty one always does. One that cannot be read throws a FormatException saying why.</summary>
    public static bool Holds(string? condition, IStoryFacts facts) => string.IsNullOrWhiteSpace(condition) || Work(condition, facts) != 0;

    public static double Work(string sum, IStoryFacts facts)
    {
        var reader = new Reader(sum, facts);
        double value = reader.Or();
        reader.End();
        return value;
    }

    private sealed class Reader
    {
        private readonly List<string> _words = new();
        private readonly IStoryFacts _facts;
        private readonly string _all;
        private int _at;

        public Reader(string text, IStoryFacts facts)
        {
            _facts = facts;
            _all = text;
            for (int i = 0; i < text.Length;)
            {
                char c = text[i];
                if (char.IsWhiteSpace(c)) { i++; continue; }
                int from = i;
                if (char.IsLetter(c) || c == '_') while (i < text.Length && (char.IsLetterOrDigit(text[i]) || text[i] == '_')) i++;
                else if (char.IsDigit(c) || c == '.') while (i < text.Length && (char.IsDigit(text[i]) || text[i] == '.')) i++;
                else if (i + 1 < text.Length && text.Substring(i, 2) is ">=" or "<=" or "==" or "!=" or "&&" or "||") i += 2;
                else if ("<>+-*/()!=,".Contains(c)) i++;
                else throw new FormatException($"'{c}' cannot be read in: {text}");
                _words.Add(text[from..i]);
            }
        }

        private string Now => _at < _words.Count ? _words[_at] : "";
        private bool Take(params string[] any)
        {
            foreach (string word in any)
                if (string.Equals(Now, word, StringComparison.OrdinalIgnoreCase)) { _at++; return true; }
            return false;
        }
        private FormatException Wrong(string wanted) => new($"{wanted} expected {(Now.Length > 0 ? $"before '{Now}'" : "at the end")} in: {_all}");
        public void End() { if (_at < _words.Count) throw Wrong("and, or, or nothing"); }

        // Both sides are always read, so a mistake after an "or" is found too.
        public double Or() { double a = And(); while (Take("or", "||")) { double b = And(); a = a != 0 || b != 0 ? 1 : 0; } return a; }
        private double And() { double a = Not(); while (Take("and", "&&")) { double b = Not(); a = a != 0 && b != 0 ? 1 : 0; } return a; }
        private double Not() => Take("not", "!") ? (Not() != 0 ? 0 : 1) : Compare();

        private double Compare()
        {
            double a = Sum();
            if (Take(">=")) return a >= Sum() ? 1 : 0;
            if (Take("<=")) return a <= Sum() ? 1 : 0;
            if (Take("==", "=", "is")) return a == Sum() ? 1 : 0;
            if (Take("!=")) return a != Sum() ? 1 : 0;
            if (Take(">")) return a > Sum() ? 1 : 0;
            if (Take("<")) return a < Sum() ? 1 : 0;
            return a;
        }

        private double Sum() { double a = Times(); while (true) { if (Take("+")) a += Times(); else if (Take("-")) a -= Times(); else return a; } }
        private double Times()
        {
            double a = One();
            while (true)
            {
                if (Take("*")) a *= One();
                else if (Take("/")) { double b = One(); a = b == 0 ? 0 : a / b; }
                else return a;
            }
        }

        private double One()
        {
            if (Take("-")) return -One();
            if (Take("(")) { double inside = Or(); if (!Take(")")) throw Wrong("')'"); return inside; }
            string word = Now;
            if (word.Length == 0) throw Wrong("a number or a name");
            if (char.IsDigit(word[0]) || word[0] == '.')
            {
                if (!double.TryParse(word, NumberStyles.Float, CultureInfo.InvariantCulture, out double number)) throw Wrong("a number");
                _at++;
                return number;
            }
            if (!char.IsLetter(word[0]) && word[0] != '_') throw Wrong("a number or a name");
            _at++;
            if (Take("true")) return 1;
            if (!Take("(")) return word.ToLowerInvariant() switch { "true" => 1, "false" => 0, _ => _facts.Variable(word) };
            if (Array.IndexOf(Questions, word.ToLowerInvariant()) < 0) throw new FormatException($"'{word}' is not something to ask ({string.Join(", ", Questions)}) in: {_all}");
            var about = new List<string>();
            while (!Take(")"))
            {
                if (Now.Length == 0) throw Wrong("')'");
                if (!Take(",")) about.Add(_words[_at++]);
            }
            if (about.Count == 0) throw new FormatException($"{word}( ) needs a name in it: {_all}");
            return _facts.Ask(word.ToLowerInvariant(), about.ToArray());
        }
    }
}
