using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Gravo;
using GravoApp.Localization;
using GravoApp.Services;

namespace GravoApp.ViewModels;

/// <summary>
/// Behavior and model for the input dialog to add words to the dictionary. One sub entry after the other is added
/// to the dictionary.
/// </summary>
/// <remarks>
/// Missing main entries are created after confirmation. If direct add is set to on new words are also added to the
/// selected sub group automatically. The main entry text is copied into the word box until the word is edited.
/// </remarks>
public sealed partial class WordInputViewModel : ViewModelBase
{
    private readonly IDictionaryDao _dictionary;
    private readonly IGroupsDao _groups;
    private readonly IGroupDao _group;
    private readonly IDialogService _dialogs;
    private readonly SubEntryAdder _adder;
    private readonly TaskCompletionSource _opened = new(); // Potentially open dialog task to be waited upon
    private bool _wordEdited;
    private bool _syncing;
    private Task _messages = Task.CompletedTask;

    [ObservableProperty] private string? _selectedLanguage;
    [ObservableProperty] private string? _selectedMainLanguage;
    [ObservableProperty] private bool _newLanguages;
    [ObservableProperty] private string _languageText = "";
    [ObservableProperty] private string _mainLanguageText = "";
    [ObservableProperty] private int _selectedWordTypeIndex;
    [ObservableProperty] private string _mainEntry = "";
    [ObservableProperty] private string _word = "";
    [ObservableProperty] private string _pre = "";
    [ObservableProperty] private string _post = "";
    [ObservableProperty] private string _meaning = "";
    [ObservableProperty] private string _additionalInfo = "";
    [ObservableProperty] private string _reading = "";
    [ObservableProperty] private int _selectedKanaScriptIndex;
    [ObservableProperty] private bool _irregular;
    [ObservableProperty] private bool _marked;
    [ObservableProperty] private bool _directAdd;
    [ObservableProperty] private string? _selectedGroup;
    [ObservableProperty] private string? _selectedSubGroup;

    /// <summary>
    /// Initializes the data model to add words. Loads the languages, word types and groups and preselects the first
    /// of each.
    /// </summary>
    /// <exception cref="DataInvalidException">If the word types stored in the database are invalid.</exception>
    public WordInputViewModel(VocabularyDatabase vocabulary, IPropertiesDao properties, UiTexts texts,
        IDialogService dialogs, string mainLanguage)
    {
        _dictionary = vocabulary.Dictionary;
        _groups = vocabulary.Groups;
        _group = vocabulary.Group;
        _dialogs = dialogs;
        Texts = texts;
        _adder = new SubEntryAdder(vocabulary, dialogs, texts);
        Title = texts.Get(localization.MAIN_MENU_VOCABULARY_ENLARGE_DICTIONARY);
        Limits = properties.LoadProperties();
        // Throws DataInvalidException for a database without all known word types.
        properties.LoadWordTypes();
        WordTypeDisplays = WordTypeValues.Select(texts.DisplayWordType).ToList();
        KanaScriptDisplays = KanaScriptValues.Select(script => script == KanaScript.Hiragana
            ? texts.Get(localization.WORDS_KANA_HIRAGANA)
            : texts.Get(localization.WORDS_KANA_KATAKANA)).ToList();

        Languages = new ObservableCollection<string>(_dictionary.DictionaryLanguages(mainLanguage));
        SelectedLanguage = Languages.FirstOrDefault();
        MainLanguages = new ObservableCollection<string>(_dictionary.DictionaryMainLanguages());
        SelectedMainLanguage = MainLanguages.FirstOrDefault();
        Groups = new ObservableCollection<string>(_groups.GetGroups());
        SelectedGroup = Groups.FirstOrDefault();
    }

    public UiTexts Texts { get; }

    /// <summary>An event raised when the main entry box should get the focus with its text selected.</summary>
    /// <remarks>It is raised after each add attempt that got past the group checks including failed.</remarks>
    public event Action? SelectMainEntryRequested;

    /// <summary>The maximum lengths of the input boxes.</summary>
    public Properties Limits { get; }

    public ObservableCollection<string> Languages { get; }

    public ObservableCollection<string> MainLanguages { get; }

    /// <summary>The language of the new entry, filled automatically when <see cref="NewLanguages"/> is on.</summary>
    public string Language => NewLanguages ? LanguageText : SelectedLanguage ?? "";

    /// <summary>
    /// The main language of the new entry, filled automatically when <see cref="NewLanguages"/> is on.
    /// </summary>
    public string MainLanguage => NewLanguages ? MainLanguageText : SelectedMainLanguage ?? "";

    /// <summary>The word types in the order of the selection lists.</summary>
    public IReadOnlyList<WordType> WordTypeValues { get; } = Enum.GetValues<WordType>();

    /// <summary>The localized word type names in the order of <see cref="WordTypeValues"/>.</summary>
    public IReadOnlyList<string> WordTypeDisplays { get; }

    /// <summary>The kana scripts the reading box can live-convert into, in the order of the script switch.</summary>
    public IReadOnlyList<KanaScript> KanaScriptValues { get; } = Enum.GetValues<KanaScript>();

    /// <summary>The localized kana script names in the order of <see cref="KanaScriptValues"/>.</summary>
    public IReadOnlyList<string> KanaScriptDisplays { get; }

    /// <summary>The kana script newly typed romaji is converted to in the reading box (hiragana by default).</summary>
    public KanaScript SelectedKanaScript => KanaScriptValues[SelectedKanaScriptIndex];

    /// <summary>Whether the currently selected language is Japanese (the kana script switch is only shown then).</summary>
    public bool IsJapaneseSelected => Gravo.Languages.IsJapanese(Language);

    public WordType SelectedWordType => WordTypeValues[SelectedWordTypeIndex];

    public ObservableCollection<string> Groups { get; }

    /// <summary>Direct add is only possible when there is at least one group.</summary>
    public bool CanDirectAdd => Groups.Count > 0;

    public ObservableCollection<string> SubGroups { get; } = new();

    /// <summary>The group entry of the selected sub group, or <c>null</c> if no sub group is selected.</summary>
    public GroupEntry? SelectedGroupEntry { get; private set; }

    partial void OnMainEntryChanged(string value)
    {
        if (_wordEdited)
        {
            return;
        }
        _syncing = true;
        Word = value;
        _syncing = false;
    }

    partial void OnWordChanged(string value)
    {
        if (!_syncing)
        {
            _wordEdited = true;
        }
    }

    partial void OnSelectedKanaScriptIndexChanged(int value) => OnPropertyChanged(nameof(SelectedKanaScript));

    partial void OnSelectedLanguageChanged(string? value) => OnPropertyChanged(nameof(IsJapaneseSelected));

    partial void OnLanguageTextChanged(string value) => OnPropertyChanged(nameof(IsJapaneseSelected));

    /// <summary>Prefills the language boxes with the selected languages when new languages are switched on.</summary>
    partial void OnNewLanguagesChanged(bool value)
    {
        if (value)
        {
            LanguageText = SelectedLanguage ?? "";
            MainLanguageText = SelectedMainLanguage ?? "";
        }
        OnPropertyChanged(nameof(IsJapaneseSelected));
    }

    partial void OnSelectedGroupChanged(string? value)
    {
        SelectedSubGroup = null;
        SubGroups.Clear();
        if (value is null)
        {
            return;
        }
        foreach (var entry in _groups.GetSubGroups(value))
        {
            SubGroups.Add(entry.SubGroup);
        }
        SelectedSubGroup = SubGroups.FirstOrDefault();
    }

    /// <summary>
    /// Selects the languages of the chosen sub group if the group uses only one of each, target and test language.
    /// </summary>
    /// <remarks>
    /// When errors occur during the selection while the dialog is still opening, error messages are queued and
    /// displayed once the dialog is open.
    /// </remarks>
    partial void OnSelectedSubGroupChanged(string? value)
    {
        if (value is null || SelectedGroup is null)
        {
            SelectedGroupEntry = null;
            return;
        }
        var entry = _groups.GetGroup(SelectedGroup, value);
        SelectedGroupEntry = entry;
        try
        {
            var language = _group.GetUniqueLanguage(entry);
            if (Languages.Contains(language))
            {
                SelectedLanguage = language;
            }
        }
        catch (LanguageException)
        {
            QueueMessage(Texts.Get(localization.WORD_INPUT_LANGUAGE_NOT_AUTO));
        }
        try
        {
            var mainLanguage = _group.GetUniqueMainLanguage(entry);
            if (MainLanguages.Contains(mainLanguage))
            {
                SelectedMainLanguage = mainLanguage;
            }
        }
        catch (LanguageException)
        {
            QueueMessage(Texts.Get(localization.WORD_INPUT_MAIN_LANGUAGE_NOT_AUTO));
        }
    }

    /// <summary>Releases the messages queued while the dialog was opening.</summary>
    public override Task OnOpenedAsync()
    {
        _opened.TrySetResult();
        return _messages;
    }

    /// <summary>Shows <paramref name="message"/> once the dialog is open and the earlier messages are closed.</summary>
    private void QueueMessage(string message) => _messages = ShowAfterAsync(_messages, message);

    private async Task ShowAfterAsync(Task previous, string message)
    {
        await _opened.Task;
        await previous;
        await _dialogs.ShowMessageAsync(Texts.Get(localization.HINT_TITLE), message);
    }

    /// <summary>Adds the word as a sub entry and, if direct add is enabled, also to the selected group.</summary>
    /// <remarks>
    /// With direct add enabled, confirmation is needed when the group has no words yet or uses another language.
    /// </remarks>
    [RelayCommand]
    private async Task AddSubEntryAsync()
    {
        if (DirectAdd && SelectedGroupEntry is null)
        {
            await _dialogs.ShowMessageAsync(Texts.Get(localization.WARNING_TITLE),
                Texts.Get(localization.WORD_INPUT_SELECT_EXISTING_GROUP));
            return;
        }
        if (DirectAdd && !await ConfirmGroupLanguagesAsync(SelectedGroupEntry!))
        {
            return;
        }

        var entry = new WordEntry(Word, Pre, Post, SelectedWordType, Meaning, AdditionalInfo, Irregular, Reading);
        var trimmedMainEntry = MainEntry.Trim();
        await _adder.AddAsync(entry, trimmedMainEntry, Language, MainLanguage,
            Texts.Format(localization.WORD_INPUT_MAIN_ENTRY_MISSING, trimmedMainEntry),
            DirectAdd ? SelectedGroupEntry : null, Marked);
        _wordEdited = false;
        SelectMainEntryRequested?.Invoke();
    }

    private async Task<bool> ConfirmGroupLanguagesAsync(GroupEntry selected)
    {
        var languageCount = _group.GetLanguages(selected).Count;
        var mainLanguageCount = _group.GetMainLanguages(selected).Count;
        if (languageCount == 0 || mainLanguageCount == 0)
        {
            return await _dialogs.ConfirmAsync(
                Texts.Get(localization.WORD_INPUT_NEW_LANGUAGE_TITLE),
                Texts.Format(localization.WORD_INPUT_NO_ENTRY_IN_GROUP_YET, Language, MainLanguage));
        }
        if (languageCount == 1 && mainLanguageCount == 1
            && (_group.GetUniqueLanguage(selected) != Language
                || _group.GetUniqueMainLanguage(selected) != MainLanguage))
        {
            return await _dialogs.ConfirmAsync(
                Texts.Get(localization.WORD_INPUT_NEW_LANGUAGE_TITLE),
                Texts.Format(localization.WORD_INPUT_SECOND_LANGUAGE, Language, MainLanguage));
        }
        return true;
    }

    [RelayCommand]
    private void Close() => RequestClose(false);
}
