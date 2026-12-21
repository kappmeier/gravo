using AwesomeAssertions;
using Gravo;
using GravoApp.Localization;
using GravoApp.Tests.Support;
using GravoApp.ViewModels;
using GravoApp.ViewModels.Explorer;
using NUnit.Framework;

namespace GravoApp.Tests.ViewModels.Explorer;

public class WordEditorViewModelTests
{
    private static WordEditorViewModel Create() => new(Fakes.Texts(), Fakes.Properties().Object.LoadProperties());

    [Test]
    public void KanaScript_DefaultsToHiragana_WithLocalizedDisplays()
    {
        var editor = Create();

        editor.KanaScriptSelection.SelectedScript.Should().Be(KanaScript.Hiragana);
        editor.KanaScriptSelection.SelectedIndex.Should().Be(0);
        editor.KanaScriptSelection.Values.Should().Equal(KanaScript.Hiragana, KanaScript.Katakana);
        editor.KanaScriptSelection.Displays.Should().Equal("T" + localization.WORDS_KANA_HIRAGANA,
            "T" + localization.WORDS_KANA_KATAKANA);
    }

    [Test]
    public void KanaScript_SelectionChange_RaisesPropertyChanged()
    {
        var editor = Create();
        var changed = new List<string?>();
        editor.KanaScriptSelection.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        editor.KanaScriptSelection.SelectedIndex = 1;

        editor.KanaScriptSelection.SelectedScript.Should().Be(KanaScript.Katakana);
        changed.Should().Contain(nameof(KanaScriptSelection.SelectedScript));
    }

    [Test]
    public void Show_JapaneseMainEntry_IsJapaneseTrue()
    {
        var editor = Create();
        var entry = new WordEntry("食べる", "", "", WordType.Verb, "essen", "", false, "たべる");
        var main = new MainEntry("食べる", "japanese", "german");

        editor.Show(entry, main);

        editor.IsJapanese.Should().BeTrue();
        editor.Reading.Should().Be("たべる");
    }

    [Test]
    public void Show_EnglishMainEntry_IsJapaneseFalse()
    {
        var editor = Create();
        var entry = new WordEntry("house", "", "", WordType.Substantive, "Haus", "", false);
        var main = new MainEntry("house", "english", "german");

        editor.Show(entry, main);

        editor.IsJapanese.Should().BeFalse();
    }

    [Test]
    public void LanguageChange_RaisesIsJapaneseChanged()
    {
        var editor = Create();
        var changed = new List<string?>();
        editor.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        editor.Language = "japanese";

        editor.IsJapanese.Should().BeTrue();
        changed.Should().Contain(nameof(WordEditorViewModel.IsJapanese));
    }
}
