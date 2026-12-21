using CommunityToolkit.Mvvm.ComponentModel;
using Gravo;
using GravoApp.Localization;

namespace GravoApp.ViewModels;

/// <summary>
/// A component managing the kana script selection for text input box allowing live-conversion of romaji into kana. It
/// holds the available scripts, their localized display names and the currently selected one. Newly typed romaji will
/// be converted into the selected script (hiragana by default).
/// </summary>
public sealed partial class KanaScriptSelection : ObservableObject
{
    [ObservableProperty] private int _selectedIndex;

    public KanaScriptSelection(UiTexts texts)
    {
        Displays = Values.Select(script => script == KanaScript.Hiragana
            ? texts.Get(localization.WORDS_KANA_HIRAGANA)
            : texts.Get(localization.WORDS_KANA_KATAKANA)).ToList();
    }

    /// <summary>The supported kana scripts for live-conversion, in the order of the script switch.</summary>
    public IReadOnlyList<KanaScript> Values { get; } = Enum.GetValues<KanaScript>();

    /// <summary>The localized kana script names in the order of their <see cref="Values"/>.</summary>
    public IReadOnlyList<string> Displays { get; }

    /// <summary>
    /// The currently selected kana script into which newly typed romaji is converted to. Defaults to hiragana.
    /// </summary>
    public KanaScript SelectedScript => Values[SelectedIndex];

    partial void OnSelectedIndexChanged(int value) => OnPropertyChanged(nameof(SelectedScript));
}
