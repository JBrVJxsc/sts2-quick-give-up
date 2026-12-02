using System.Collections.Generic;
using System.Linq;
using MegaCrit.Sts2.Core.Localization;
using QuickGiveUp;
using Xunit;

namespace QuickGiveUp.Tests;

public class StringsTests
{
    // Mirrors LocManager._supportedLanguages in the game.
    private static readonly string[] GameLanguages =
    {
        "eng", "ara", "zhs", "zht", "deu", "esp", "fra", "ind", "ita",
        "jpn", "kor", "pol", "ptb", "rus", "spa", "tha", "tur",
    };

    private static readonly string[] RequiredKeys = { Strings.ButtonKey, Strings.HeaderKey, Strings.BodyKey };

    public static IEnumerable<object[]> AllLanguages() => GameLanguages.Select(l => new object[] { l });

    [Fact]
    public void Covers_exactly_the_games_supported_languages()
    {
        Assert.Equal(GameLanguages.OrderBy(l => l), Strings.Languages.OrderBy(l => l));
    }

    [Theory]
    [MemberData(nameof(AllLanguages))]
    public void Every_language_defines_every_key_and_nothing_else(string language)
    {
        Assert.Equal(RequiredKeys.OrderBy(k => k), Strings.KeysFor(language).OrderBy(k => k));
    }

    [Theory]
    [MemberData(nameof(AllLanguages))]
    public void Every_entry_is_non_blank(string language)
    {
        foreach (var key in RequiredKeys)
        {
            Assert.False(string.IsNullOrWhiteSpace(Strings.Get(language, key)), $"{language}/{key} is blank");
        }
    }

    [Theory]
    [MemberData(nameof(AllLanguages))]
    public void No_entry_has_format_placeholders_or_markup(string language)
    {
        // Text is shown verbatim through SetText(string, string); braces or brackets would render literally.
        foreach (var key in RequiredKeys)
        {
            var text = Strings.Get(language, key);
            Assert.DoesNotContain("{", text);
            Assert.DoesNotContain("[", text);
        }
    }

    [Theory]
    [MemberData(nameof(AllLanguages))]
    public void Body_states_both_consequences_on_separate_lines(string language)
    {
        // Line 1: what happens now. Line 2: the run is deleted and not recorded. Every translation keeps both.
        Assert.Equal(2, Strings.Get(language, Strings.BodyKey).Split('\n').Length);
    }

    [Theory]
    [MemberData(nameof(AllLanguages))]
    public void Button_and_header_are_single_line(string language)
    {
        Assert.DoesNotContain("\n", Strings.Get(language, Strings.ButtonKey));
        Assert.DoesNotContain("\n", Strings.Get(language, Strings.HeaderKey));
    }

    [Fact]
    public void Unknown_language_falls_back_to_english()
    {
        Assert.Equal("Quick Give Up", Strings.Get("xx-not-a-language", Strings.ButtonKey));
    }

    [Fact]
    public void Follows_the_current_game_language()
    {
        LocManager.Instance = new LocManager { Language = "zhs" };
        try
        {
            Assert.Equal("快速放弃", Strings.Get(Strings.ButtonKey));
        }
        finally
        {
            LocManager.Instance = null;
        }
    }
}
