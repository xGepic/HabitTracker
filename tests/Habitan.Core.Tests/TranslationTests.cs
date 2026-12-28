using System.Text.RegularExpressions;

namespace Habitan.Core.Tests;

/// <summary>Every text the app shows goes through T("…") (or is a Core validation message); each needs German.</summary>
public partial class TranslationTests
{
    static readonly string Root = FindRoot();

    static string FindRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(dir!.FullName, "Habitan.slnx"))) dir = dir.Parent;
        return dir.FullName;
    }

    [GeneratedRegex(@"\bT\(""((?:[^""\\]|\\.)*)""")] private static partial Regex UiText();
    [GeneratedRegex(@"Exception\(""((?:[^""\\]|\\.)*)""\)")] private static partial Regex CoreMessage();
    [GeneratedRegex(@"\{\d+\}")] private static partial Regex Hole();

    static IEnumerable<string> Texts() =>
        Directory.EnumerateFiles(Path.Combine(Root, "src", "Habitan.App", "Components"), "*.*", SearchOption.AllDirectories)
            .Where(f => f.EndsWith(".razor") || f.EndsWith(".cs"))
            .SelectMany(f => UiText().Matches(File.ReadAllText(f)))
            .Concat(Directory.EnumerateFiles(Path.Combine(Root, "src", "Habitan.Core"), "*.cs")
                .SelectMany(f => CoreMessage().Matches(File.ReadAllText(f))))
            .Select(m => Regex.Unescape(m.Groups[1].Value))
            .Distinct();

    [Fact]
    public void Every_text_has_a_german_translation()
    {
        var texts = Texts().ToList();
        Assert.True(texts.Count > 100, $"only {texts.Count} texts found; is the scan still pointing at the right files?");
        var missing = texts.Where(t => !German.Texts.ContainsKey(t)).ToList();
        Assert.True(missing.Count == 0, "No German for:\n" + string.Join("\n", missing));
    }

    [Fact]
    public void Translations_keep_every_placeholder()
    {
        static string Holes(string s) => string.Join(",", Hole().Matches(s).Select(m => m.Value).Order());
        Assert.Empty(German.Texts.Where(kv => Holes(kv.Key) != Holes(kv.Value)).Select(kv => kv.Key));
    }
}
