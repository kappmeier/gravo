using CommunityToolkit.Mvvm.ComponentModel;
using Gravo;
using GravoApp.Localization;

namespace GravoApp.ViewModels.Explorer;

/// <summary>Behavior and model of the word panel in the vocabulary explorer.</summary>
/// <remarks>
/// The panel shows the selected word and is the input for adding and changing words. The commands live in
/// <c>ExplorerViewModel</c>. The word types are listed in the order of <see cref="WordTypeValues"/>.
/// </remarks>
public sealed partial class WordEditorViewModel : ObservableObject
{
    private readonly UiTexts _texts;

    [ObservableProperty] private string _mainEntry = "";
    [ObservableProperty] private string _word = "";
    [ObservableProperty] private string _pre = "";
    [ObservableProperty] private string _post = "";
    [ObservableProperty] private string _meaning = "";
    [ObservableProperty] private string _additionalInfo = "";
    [ObservableProperty] private string _reading = "";
    [ObservableProperty] private int _selectedKanaScriptIndex;
    [ObservableProperty] private string _language = "";
    [ObservableProperty] private string _mainLanguage = "";
    [ObservableProperty] private int _wordTypeIndex;
    [ObservableProperty] private bool _irregular;
    [ObservableProperty] private bool _marked;
    [ObservableProperty] private bool _addToGroup;
    [ObservableProperty] private IReadOnlyList<string> _wordTypeDisplays = [];

    public WordEditorViewModel(UiTexts texts, Properties limits)
    {
        _texts = texts;
        Limits = limits;
        KanaScriptDisplays = KanaScriptValues.Select(script => script == KanaScript.Hiragana
            ? texts.Get(localization.WORDS_KANA_HIRAGANA)
            : texts.Get(localization.WORDS_KANA_KATAKANA)).ToList();
        RefreshTexts();
    }

    /// <summary>The word types in the order of the selection lists.</summary>
    public IReadOnlyList<WordType> WordTypeValues { get; } = Enum.GetValues<WordType>();

    /// <summary>The kana scripts the reading box can live-convert into, in the order of the script switch.</summary>
    public IReadOnlyList<KanaScript> KanaScriptValues { get; } = Enum.GetValues<KanaScript>();

    /// <summary>The localized kana script names in the order of <see cref="KanaScriptValues"/>.</summary>
    public IReadOnlyList<string> KanaScriptDisplays { get; private set; } = [];

    /// <summary>The kana script newly typed romaji is converted to in the reading box (hiragana by default).</summary>
    public KanaScript SelectedKanaScript => KanaScriptValues[SelectedKanaScriptIndex];

    /// <summary>Whether the shown word's language is Japanese (the kana script switch is only shown then).</summary>
    public bool IsJapanese => Gravo.Languages.IsJapanese(Language);

    /// <summary>The maximum lengths of the input boxes.</summary>
    public Properties Limits { get; }

    partial void OnSelectedKanaScriptIndexChanged(int value) => OnPropertyChanged(nameof(SelectedKanaScript));

    partial void OnLanguageChanged(string value) => OnPropertyChanged(nameof(IsJapanese));

    /// <summary>Fills the panel with a dictionary word and its main entry.</summary>
    /// <remarks>
    /// <see cref="Marked"/> and <see cref="AddToGroup"/> keep their values. A word type that is not in
    /// <see cref="WordTypeValues"/> leaves no selected type.
    /// </remarks>
    public void Show(WordEntry entry, MainEntry main)
    {
        MainEntry = main.Word;
        Pre = entry.Pre;
        Word = entry.Word;
        Post = entry.Post;
        AdditionalInfo = entry.AdditionalTargetLangInfo;
        Meaning = entry.Meaning;
        WordTypeIndex = WordTypeValues.ToList().IndexOf(entry.WordType);
        Irregular = entry.Irregular;
        Reading = entry.Reading;
        Language = main.Language;
        MainLanguage = main.MainLanguage;
    }

    /// <summary>Fills the panel with a group word and its main entry.</summary>
    /// <remarks><see cref="Marked"/> is only set when <paramref name="showMarked"/> is <c>true</c>.</remarks>
    public void Show(TestWord word, MainEntry main, bool showMarked)
    {
        Show(word.WordEntry, main);
        if (showMarked)
        {
            Marked = word.Marked;
        }
    }

    /// <summary>Returns the selected word type, or the first one when none is selected.</summary>
    public WordType SelectedWordType => WordTypeValues[Math.Max(WordTypeIndex, 0)];

    /// <summary>Returns the changes for every field of the dictionary word.</summary>
    /// <remarks>Without a selected word type the stored type stays unchanged.</remarks>
    public IDictionaryDao.UpdateData ToUpdateData()
    {
        var data = new IDictionaryDao.UpdateData
        {
            Word = Word,
            Pre = Pre,
            Post = Post,
            Meaning = Meaning,
            AdditionalTargetLangInfo = AdditionalInfo,
            Irregular = Irregular,
            Reading = Reading,
        };
        if (WordTypeIndex >= 0)
        {
            data.WordType = SelectedWordType;
        }
        return data;
    }

    /// <summary>Reloads the localized word type names and keeps the selected type.</summary>
    public void RefreshTexts()
    {
        var index = WordTypeIndex;
        WordTypeDisplays = WordTypeValues.Select(_texts.DisplayWordType).ToList();
        WordTypeIndex = index;
    }
}
