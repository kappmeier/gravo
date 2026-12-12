using System.Collections.ObjectModel;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Gravo;
using GravoApp.Localization;
using GravoApp.Services;

namespace GravoApp.ViewModels.Explorer;

/// <summary>Panels in the edit-side of the vocabulary explorer. Panels are shown below the lists of words.</summary>
/// <remarks>
/// <see cref="Default"/> shows the word panel for one selected row and the multi edit panel for several.
/// <see cref="Search"/> shows no panel.
/// </remarks>
public enum PanelMode
{
    Default,
    Input,
    Search,
    Multi,
}

/// <summary>
/// Behavior and model of the vocabulary explorer, which allows browsing the dictionary and the groups in a tree and a
/// list. The tree is organized by latin dictionary letters, main entries, and group words.
/// </summary>
/// <remarks>
/// The tree loads the letters, main entries and group words of a node on its first expand. The leaf nodes show their
/// content as a list in one of the <see cref="ListStyle"/> layouts. On a language node the selected main entry shows
/// its words in a second list. The word panel below the lists shows the selected word and adds and changes words.
/// The multi edit panel changes the enabled fields of all selected words at once.
/// </remarks>
public sealed partial class ExplorerViewModel : ViewModelBase
{
    private static readonly string[] Letters =
        "ABCDEFGHIJKLMNOPQRSTUVWXYZ".Select(c => new string(c, 1)).ToArray();

    private readonly VocabularyDatabase _vocabulary;
    private readonly IDialogService _dialogs;
    private readonly SubEntryAdder _adder;
    private readonly string _mainLanguage;
    private bool _showSubRows;
    private bool _keepEditor;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowEditor), nameof(ShowGroupFields))]
    private ExplorerNode? _selectedNode;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowEditor), nameof(ShowMultiEditor))]
    [NotifyPropertyChangedFor(nameof(IsDefaultPanel), nameof(IsInputPanel))]
    [NotifyPropertyChangedFor(nameof(IsSearchPanel), nameof(IsMultiPanel))]
    private PanelMode _panel;

    [ObservableProperty] private ExplorerRow? _selectedRow;
    [ObservableProperty] private ExplorerRow? _selectedSubRow;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowWordColumns), nameof(ShowMarkedColumn), nameof(ShowSubGroupColumn))]
    [NotifyPropertyChangedFor(nameof(ShowDictionaryColumns), nameof(ShowMainLanguageColumn))]
    [NotifyPropertyChangedFor(nameof(ShowGroupsColumns), nameof(ShowWordOnly))]
    private ListStyle _style;

    private IDictionaryDao Dictionary => _vocabulary.Dictionary;

    private IGroupsDao Groups => _vocabulary.Groups;

    private IGroupDao Group => _vocabulary.Group;

    /// <summary>
    /// Initializes the view model. Loads the word types, sets up the tree and selects the dictionary root node.
    /// </summary>
    /// <remarks>
    /// <paramref name="mainLanguage"/> is the target language of new main entries when a word moves to another main
    /// entry.
    /// </remarks>
    /// <exception cref="DataInvalidException">The database holds invalid word types.</exception>
    public ExplorerViewModel(VocabularyDatabase vocabulary, IPropertiesDao properties, UiTexts texts,
        IDialogService dialogs, string mainLanguage)
    {
        _vocabulary = vocabulary;
        _dialogs = dialogs;
        _mainLanguage = mainLanguage;
        // Throws DataInvalidException for a database without all known word types.
        properties.LoadWordTypes();
        Texts = texts;
        _adder = new SubEntryAdder(vocabulary, dialogs, texts);
        Editor = new WordEditorViewModel(texts, properties.LoadProperties());
        Multi = new MultiEditViewModel(texts);
        Title = texts.Get(localization.EXPLORER_TITLE);
        SelectedRows.CollectionChanged += (_, _) => NotifyPanels();
        LoadTree();
        texts.PropertyChanged += OnTextsChanged;
    }

    public UiTexts Texts { get; }

    /// <summary>The fields of the word panel.</summary>
    public WordEditorViewModel Editor { get; }

    /// <summary>The fields of the multi edit panel.</summary>
    public MultiEditViewModel Multi { get; }

    /// <summary>Occurs when a word was added. Enables putting the focus back into the word panel.</summary>
    public event Action? WordAdded;

    /// <summary>Occurs multiple selected rows are replaced by their new versions (in multi edit mode).</summary>
    /// <remarks>
    /// The argument holds the new selection, already contained in <see cref="SelectedRows"/>. The view selects
    /// these rows in the list again.
    /// </remarks>
    public event Action<IReadOnlyList<ExplorerRow>>? RowsReplaced;

    /// <summary>The two tree roots, the dictionary and the groups.</summary>
    public ObservableCollection<ExplorerNode> Roots { get; } = new();

    /// <summary>The rows of the list for the selected node.</summary>
    public ObservableCollection<ExplorerRow> Rows { get; } = new();

    /// <summary>All selected rows of the list, which the view keeps in sync.</summary>
    public ObservableCollection<ExplorerRow> SelectedRows { get; } = new();

    /// <summary>The words of the main entry that is selected on a language node.</summary>
    public ObservableCollection<ExplorerRow> SubRows { get; } = new();

    /// <summary>Decides whether the second list with the words of the selected main entry is visible.</summary>
    public bool ShowSubRows
    {
        get => _showSubRows;
        private set => SetProperty(ref _showSubRows, value);
    }

    public bool ShowWordColumns =>
        Style is ListStyle.WordEntry or ListStyle.WordEntryGroup or ListStyle.WordEntrySubGroup;

    public bool ShowMarkedColumn => Style is ListStyle.WordEntryGroup or ListStyle.WordEntrySubGroup;

    public bool ShowSubGroupColumn => Style == ListStyle.WordEntryGroup;

    public bool ShowDictionaryColumns => Style is ListStyle.Dictionary or ListStyle.MainLanguage;

    public bool ShowMainLanguageColumn => Style == ListStyle.Dictionary;

    public bool ShowGroupsColumns => Style == ListStyle.Groups;

    public bool ShowWordOnly => Style == ListStyle.Language;

    /// <summary>Decides whether the word panel is visible.</summary>
    /// <remarks>
    /// The panel needs a node below a language or a group to be selected. In the default mode it is replaced by the
    /// multi edit panel while several rows are selected.
    /// </remarks>
    public bool ShowEditor => Panel switch
    {
        PanelMode.Input => EditorAllowed,
        PanelMode.Default => SelectedRows.Count <= 1 && EditorAllowed,
        _ => false,
    };

    /// <summary>Decides whether the multi edit panel is visible.</summary>
    /// <remarks>
    /// The multi edit panel is visible when the mode is explicitly enabled, or multiple rows are selected.
    /// </remarks>
    public bool ShowMultiEditor => Panel == PanelMode.Multi || (Panel == PanelMode.Default && SelectedRows.Count > 1);

    /// <summary>Decides whether the group check boxes of the word panel are visible.</summary>
    /// <remarks>They are visible on a sub group and its words only.</remarks>
    public bool ShowGroupFields => IsSubGroupNode(SelectedNode);

    /// <summary>Decides whether the default panel is visible.</summary>
    public bool IsDefaultPanel
    {
        get => Panel == PanelMode.Default;
        set => SelectPanel(PanelMode.Default, value);
    }

    /// <summary>Decides whether the input panel is visible.</summary>
    public bool IsInputPanel
    {
        get => Panel == PanelMode.Input;
        set => SelectPanel(PanelMode.Input, value);
    }

    /// <summary>Decides whether the search panel is visible.</summary>
    public bool IsSearchPanel
    {
        get => Panel == PanelMode.Search;
        set => SelectPanel(PanelMode.Search, value);
    }

    /// <summary>Decides whether the multi edit panel is visible.</summary>
    /// <remarks>
    /// Explicitly sets the multi edit panel mode to active. Showing the multi edit-panel while multiple rows are
    /// selected is independent from this property.
    /// </remarks>
    public bool IsMultiPanel
    {
        get => Panel == PanelMode.Multi;
        set => SelectPanel(PanelMode.Multi, value);
    }

    private bool EditorAllowed => SelectedNode?.Kind is NodeKind.Language or NodeKind.Letter or NodeKind.MainEntry
        or NodeKind.Group or NodeKind.SubGroup or NodeKind.GroupWord;

    /// <summary>Rebuilds the tree from the database and selects the dictionary root.</summary>
    /// <remarks>The previous selection and the expanded nodes are not restored.</remarks>
    public void Reload() => LoadTree();

    partial void OnSelectedNodeChanged(ExplorerNode? value) => LoadList();

    partial void OnSelectedRowChanged(ExplorerRow? value)
    {
        SelectedSubRow = null;
        SubRows.Clear();
        var node = SelectedNode;
        ShowSubRows = value is not null && node?.Kind == NodeKind.Language;
        if (!ShowSubRows)
        {
            ShowInEditor(value);
            return;
        }
        foreach (var entry in Dictionary.GetWordsAndSubWords(value!.Word, node!.Title, node.MainLanguage!))
        {
            SubRows.Add(EntryRow(entry, entry));
        }
        SelectedSubRow = SubRows.FirstOrDefault();
    }

    partial void OnSelectedSubRowChanged(ExplorerRow? value) => ShowInEditor(value);

    /// <summary>
    /// Adds the word of the word panel to the dictionary and, if requested, to the selected sub group.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A letter or main entry node gives the languages. On a sub group or one of its words the languages come from
    /// the words in the group, or from the panel when the group is empty. An empty main entry or one of whitespace
    /// only is replaced by the word itself before the question is posed. A missing main entry is created after
    /// confirmation. A word that is already in the dictionary is not added twice, but it can still go into the group.
    /// </para>
    /// <para>
    /// After the dictionary or group is updated, the node is loaded again, so a new main entry or group word shows up
    /// in the tree, and the new word is selected in the list.
    /// </para>
    /// </remarks>
    [RelayCommand]
    private async Task AddWordAsync()
    {
        var node = SelectedNode;
        if (node is null)
        {
            return;
        }
        string language;
        string mainLanguage;
        GroupEntry? groupEntry = null;
        if (node.Kind is NodeKind.Letter or NodeKind.MainEntry)
        {
            language = node.Language!;
            mainLanguage = node.MainLanguage!;
        }
        else if (IsSubGroupNode(node))
        {
            var group = Groups.GetGroup(node.Group!, node.SubGroup!);
            groupEntry = group;
            if (Group.GetLanguages(group).Count > 1)
            {
                await _dialogs.ShowMessageAsync(Texts.Get(localization.WARNING_TITLE),
                    Texts.Get(localization.EXPLORER_TOO_MANY_LANGUAGES));
                return;
            }
            if (Group.GetMainLanguages(group).Count > 1)
            {
                await _dialogs.ShowMessageAsync(Texts.Get(localization.WARNING_TITLE),
                    Texts.Get(localization.EXPLORER_TOO_MANY_MAIN_LANGUAGES));
                return;
            }
            language = Group.GetUniqueLanguage(group);
            mainLanguage = Group.GetUniqueMainLanguage(group);
            if (language.Length == 0)
            {
                language = Editor.Language;
            }
            if (mainLanguage.Length == 0)
            {
                mainLanguage = Editor.MainLanguage;
            }
        }
        else
        {
            await _dialogs.ShowMessageAsync(Texts.Get(localization.ERROR_TITLE),
                Texts.Get(localization.EXPLORER_CANNOT_ADD_HERE));
            return;
        }

        if (Editor.MainEntry.Trim().Length == 0)
        {
            Editor.MainEntry = Editor.Word.Trim();
        }
        if (language.Length == 0 || mainLanguage.Length == 0)
        {
            await _dialogs.ShowMessageAsync(Texts.Get(localization.ERROR_TITLE),
                Texts.Get(localization.EXPLORER_LANGUAGE_REQUIRED));
            return;
        }

        var mainEntry = Editor.MainEntry.Trim();
        var entry = new WordEntry(Editor.Word, Editor.Pre, Editor.Post, Editor.SelectedWordType,
            Editor.Meaning, Editor.AdditionalInfo, Editor.Irregular);
        var word = await _adder.AddAsync(entry, mainEntry, language, mainLanguage,
            Texts.Format(localization.EXPLORER_MAIN_ENTRY_MISSING, mainEntry, mainLanguage, language),
            groupEntry is not null && Editor.AddToGroup ? groupEntry : null, Editor.Marked);
        if (word is null)
        {
            return;
        }
        ReloadAfterAdd(node, word);
        WordAdded?.Invoke();
    }

    /// <summary>Writes back changes made in the word panel to the selected word and updates its row.</summary>
    /// <remarks>
    /// On a sub group the marked flag of the group word is written as well. A changed main entry moves the word to
    /// that main entry, which is created when it is missing.
    /// </remarks>
    [RelayCommand]
    private async Task ChangeWordAsync()
    {
        if (SelectedRows.Count > 1)
        {
            await _dialogs.ShowMessageAsync(AppServices.ProductName, Texts.Get(localization.EXPLORER_SELECT_ONLY_ONE));
            return;
        }
        var row = ShowSubRows ? SelectedSubRow : SelectedRow;
        if (SelectedRow is null || row?.Entry is not { } entry)
        {
            await _dialogs.ShowMessageAsync(AppServices.ProductName, Texts.Get(localization.EXPLORER_SELECT_ONE));
            return;
        }
        var node = SelectedNode!;
        try
        {
            var groupChanged = IsSubGroupNode(node);
            var group = groupChanged ? Groups.GetGroup(node.Group!, node.SubGroup!) : null;
            var updated = _vocabulary.ChangeWord(entry, Editor.ToUpdateData(), Editor.MainEntry.Trim(),
                node.Language ?? Dictionary.GetMainEntry(entry).Language, _mainLanguage, group, Editor.Marked);
            ReplaceRow(row, ChangedRow(row, updated, groupChanged ? Editor.Marked : null));
        }
        catch (InputException ex)
        {
            await _dialogs.ShowMessageAsync(Texts.Get(localization.INVALID_INPUT_TITLE), ex.Message);
        }
        catch (EntryExistsException)
        {
            await _dialogs.ShowMessageAsync(AppServices.ProductName,
                Texts.Format(localization.ENTRY_EXISTS, Editor.Word));
        }
    }

    /// <summary>
    /// Updates rows for all selected words with content from the enabled fields of the multi edit panel.
    /// </summary>
    /// <remarks>
    /// <para>
    /// An enabled main entry is assigned to every word and created with the first changed one when it does not exist.
    /// Its language is taken from the node or from the first selected word for group nodes.
    /// </para>
    /// <para>
    /// When marked is enabled on a sub group it is written to the group as well. Invalid input stops the change at
    /// the first word with one message, since every word gets the same values. A word whose new text exists already
    /// is reported and the remaining words are still changed. Rows without a word, such as main entries on a
    /// language node, are skipped.
    /// </para>
    /// </remarks>
    [RelayCommand]
    private async Task ChangeSelectedAsync()
    {
        var node = SelectedNode;
        var selection = SelectedRows.ToList();
        var first = selection.Select(row => row.Entry).FirstOrDefault(entry => entry is not null);
        if (node is null || first is null)
        {
            return;
        }
        string? newMain = null;
        string? language = null;
        if (Multi.EnableMainEntry && !HasOneLanguage(node, selection))
        {
            await _dialogs.ShowMessageAsync(Texts.Get(localization.WARNING_TITLE),
                Texts.Get(localization.EXPLORER_MAIN_ENTRY_ONE_LANGUAGE));
        }
        else if (Multi.EnableMainEntry)
        {
            language = node.Language ?? Dictionary.GetMainEntry(first).Language;
            var typed = Multi.MainEntry.Trim();
            newMain = Dictionary.GetMainEntries(language, _mainLanguage)
                .FirstOrDefault(m => string.Equals(m.Word, typed, StringComparison.OrdinalIgnoreCase))?.Word ?? typed;
        }

        var groupChanged = IsSubGroupNode(node) && Multi.EnableMarked;
        var group = groupChanged ? Groups.GetGroup(node.Group!, node.SubGroup!) : null;
        for (var i = 0; i < selection.Count; i++)
        {
            var row = selection[i];
            if (row.Entry is not { } entry)
            {
                continue;
            }
            try
            {
                var updated = _vocabulary.ChangeWord(entry, Multi.ToUpdateData(), newMain, language,
                    _mainLanguage, group, Multi.Marked);
                selection[i] = ChangedRow(row, updated, groupChanged ? Multi.Marked : null);
                Rows[Rows.IndexOf(row)] = selection[i];
            }
            catch (InputException ex)
            {
                await _dialogs.ShowMessageAsync(Texts.Get(localization.INVALID_INPUT_TITLE), ex.Message);
                return;
            }
            catch (EntryExistsException)
            {
                await _dialogs.ShowMessageAsync(AppServices.ProductName,
                    Texts.Format(localization.ENTRY_EXISTS, Multi.Word));
            }
        }

        SelectedRows.Clear();
        foreach (var row in selection)
        {
            SelectedRows.Add(row);
        }
        RowsReplaced?.Invoke(selection);
    }

    /// <summary>Renames a tree node to a user entered name.</summary>
    /// <remarks>
    /// <para>
    /// Main entries, groups, sub groups and group words can be renamed. Together with a main entry also equal words
    /// receive the new name. Letters keep their name without a message. The roots, main languages and languages show
    /// a warning.
    /// </para>
    /// <para>
    /// An empty or unchanged name does nothing. A failed rename shows the error and leaves the tree unchanged. After
    /// a rename the list is loaded again.
    /// </para>
    /// </remarks>
    [RelayCommand]
    private async Task RenameNodeAsync(ExplorerNode? node)
    {
        if (node is null)
        {
            return;
        }
        var newName = (await _dialogs.PromptAsync(Texts.Get(localization.EXPLORER_RENAME_TITLE),
            Texts.Get(localization.EXPLORER_NEW_NAME), node.Title))?.Trim();
        if (string.IsNullOrEmpty(newName) || newName == node.Title)
        {
            return;
        }
        switch (node.Kind)
        {
            case NodeKind.MainEntry:
                await RenameMainEntryAsync(node, newName);
                break;
            case NodeKind.Group or NodeKind.SubGroup:
                await RenameGroupAsync(node, newName);
                break;
            case NodeKind.GroupWord:
                await RenameGroupWordAsync(node, newName);
                break;
            case NodeKind.Letter or NodeKind.Placeholder:
                break;
            default:
                await _dialogs.ShowMessageAsync(Texts.Get(localization.WARNING_TITLE),
                    Texts.Get(localization.EXPLORER_CHANGES_NOT_APPLIED));
                break;
        }
    }

    private async Task RenameMainEntryAsync(ExplorerNode node, string newName)
    {
        var oldName = node.Title;
        var main = Dictionary.GetMainEntry(oldName, node.Language!, node.MainLanguage!);
        try
        {
            Dictionary.ChangeMainEntry(main, newName);
        }
        catch (Exception ex)
        {
            await _dialogs.ShowMessageAsync(Texts.Format(localization.EXPLORER_COULD_NOT_RENAME, oldName), ex.Message);
            return;
        }
        node.Title = newName;
        LoadList();
    }

    private async Task RenameGroupAsync(ExplorerNode node, string newName)
    {
        try
        {
            if (node.Kind == NodeKind.Group)
            {
                Groups.EditGroup(node.Title, newName);
            }
            else
            {
                Groups.EditSubGroup(node.Group!, node.Title, newName);
            }
        }
        catch (InputException ex)
        {
            await _dialogs.ShowMessageAsync(Texts.Get(localization.INVALID_INPUT_TITLE), ex.Message);
            return;
        }
        catch (Exception ex) when (ex is EntryExistsException or EntryNotFoundException)
        {
            await _dialogs.ShowMessageAsync(Texts.Get(localization.ERROR_TITLE), ex.Message);
            return;
        }
        node.Title = newName;
        LoadList();
    }

    /// <summary>Renames the dictionary entry word of a group word and replaces its node.</summary>
    /// <remarks>The new node holds the changed word. It is selected when the old node was selected.</remarks>
    private async Task RenameGroupWordAsync(ExplorerNode node, string newName)
    {
        var word = (TestWord)node.Payload!;
        var entry = word.WordEntry;
        WordEntry updated;
        try
        {
            updated = Dictionary.ChangeEntry(entry, new IDictionaryDao.UpdateData { Word = newName });
        }
        catch (InputException ex)
        {
            await _dialogs.ShowMessageAsync(Texts.Get(localization.INVALID_INPUT_TITLE), ex.Message);
            return;
        }
        catch (EntryExistsException)
        {
            await _dialogs.ShowMessageAsync(AppServices.ProductName, Texts.Get(localization.ENTRY_ALREADY_EXISTS));
            return;
        }
        var parent = node.Parent!;
        var replacement = CreateNode(NodeKind.GroupWord, updated.Word, parent,
            payload: new TestWord(updated, word.Marked, word.Example));
        var selected = SelectedNode == node;
        parent.Children[parent.Children.IndexOf(node)] = replacement;
        if (selected)
        {
            SelectedNode = replacement;
        }
        else
        {
            LoadList();
        }
    }

    /// <summary>Builds the dictionary root with its main languages and languages and the groups root.</summary>
    /// <remarks>
    /// Every further main language is nested as the last child of the previous one.
    /// Languages always get a placeholder. A sub group gets a placeholder only if it contains words.
    /// </remarks>
    private void LoadTree()
    {
        var dictionary = CreateNode(NodeKind.DictionaryRoot, Texts.Get(localization.TREE_DICTIONARY), null);
        var parent = dictionary;
        var children = new List<ExplorerNode>();
        foreach (var mainLanguage in Dictionary.DictionaryMainLanguages())
        {
            var node = CreateNode(NodeKind.MainLanguage, mainLanguage, parent);
            children.Add(node);
            parent.SetChildren(children);
            parent = node;
            children = Dictionary.DictionaryLanguages(mainLanguage)
                .Select(language => CreateNode(NodeKind.Language, language, node, hasChildren: true)).ToList();
        }
        parent.SetChildren(children);

        var groups = CreateNode(NodeKind.GroupsRoot, Texts.Get(localization.TREE_GROUPS), null);
        var groupNodes = new List<ExplorerNode>();
        foreach (var name in Groups.GetGroups())
        {
            var node = CreateNode(NodeKind.Group, name, groups);
            node.SetChildren(Groups.GetSubGroups(name)
                .Select(sub => CreateNode(NodeKind.SubGroup, sub.SubGroup, node, Load(sub).WordCount > 0)).ToList());
            groupNodes.Add(node);
        }
        groups.SetChildren(groupNodes);

        Roots.Clear();
        Roots.Add(dictionary);
        Roots.Add(groups);
        SelectedNode = dictionary;
    }

    /// <summary>Loads the children of an expanded node.</summary>
    /// <remarks>
    /// A language gets its letters assigned, A to Z for Latin languages, or the 46 base kana of the gojūon table for
    /// Japanese. A kana/letter with main entries or words gets a placeholder. A letter gets the main entries sorting
    /// under it plus the main entries of its words, so the expansion covers the word list of the letter node, and a
    /// sub group gets its words.
    /// </remarks>
    private void LoadChildren(ExplorerNode node)
    {
        switch (node.Kind)
        {
            case NodeKind.Language:
                node.SetChildren(LanguageChildren(node));
                break;
            case NodeKind.Letter:
                node.SetChildren(MainEntryChildren(node));
                break;
            case NodeKind.SubGroup:
                node.SetChildren(LoadSubGroup(node).Entries
                    .Select(word => CreateNode(NodeKind.GroupWord, word.Word, node, payload: word)).ToList());
                break;
        }
    }

    /// <summary>Builds the letter nodes of a language: A to Z, or the 46 base kana for Japanese.</summary>
    /// <remarks>
    /// Japanese main entries are sorted by gojūon, with dakuten, handakuten, small kana and katakana entries under
    /// their base kana.
    /// </remarks>
    private List<ExplorerNode> LanguageChildren(ExplorerNode node) =>
        Gojuon.IsJapaneseLanguage(node.Title) ? KanaChildren(node) : LetterChildren(node);

    private List<ExplorerNode> LetterChildren(ExplorerNode node) =>
        Letters.Select(letter => CreateNode(NodeKind.Letter, letter, node,
            Dictionary.WordCount(node.Title, node.MainLanguage!, letter) > 0)).ToList();

    private List<ExplorerNode> KanaChildren(ExplorerNode node)
    {
        var kanaWithContent = KanaWithContent(node);
        return Gojuon.Kana
            .Select(kana => CreateNode(NodeKind.Letter, kana, node, kanaWithContent.Contains(kana)))
            .ToList();
    }

    /// <summary>
    /// Returns the base kana that have main entries or words, so a kana node gets an expander exactly when its list is
    /// not empty.
    /// </summary>
    private HashSet<string> KanaWithContent(ExplorerNode node)
    {
        var keys = Dictionary.GetMainEntries(node.Title, node.MainLanguage!)
            .Select(entry => Gojuon.BaseKanaOf(SortKey(entry)))
            .Concat(Dictionary.GetWords(node.Title, node.MainLanguage!)
                .Select(word => Gojuon.BaseKanaOf(SortKey(word))));
        return keys.Where(kana => kana is not null).Select(kana => kana!).ToHashSet();
    }

    /// <summary>
    /// Builds the distinct main entry nodes of a letter: the entries sorting under it plus the main entries of its words.
    /// </summary>
    private List<ExplorerNode> MainEntryChildren(ExplorerNode node) =>
        MainEntriesOf(node).Select(entry => entry.Word).Distinct()
            .Select(word => CreateNode(NodeKind.MainEntry, word, node)).ToList();

    private IEnumerable<MainEntry> MainEntriesOf(ExplorerNode node) =>
        Gojuon.IsJapaneseLanguage(node.Language!)
            ? Dictionary.GetMainEntries(node.Language!, node.MainLanguage!)
                .Where(entry => Gojuon.BaseKanaOf(SortKey(entry)) == node.Title)
                .Union(Dictionary.GetWords(node.Language!, node.MainLanguage!)
                    .Where(word => Gojuon.BaseKanaOf(SortKey(word)) == node.Title)
                    .Select(word => Dictionary.GetMainEntry(word)))
                .DistinctBy(entry => entry.Word)
                .OrderBy(SortKey, Gojuon.Instance)
            : Dictionary.GetMainEntries(node.Language!, node.MainLanguage!, node.Title);

    private static string SortKey(MainEntry entry) => Gojuon.SortText(entry.Word, entry.Reading);

    private static string SortKey(WordEntry entry) => Gojuon.SortText(entry.Word, entry.Reading);

    /// <summary>Fills the list for the selected node and selects the first row.</summary>
    private void LoadList()
    {
        SelectedRow = null;
        Rows.Clear();
        if (SelectedNode is { } node)
        {
            AddRows(node);
        }
        SelectedRow = Rows.FirstOrDefault();
    }

    private void AddRows(ExplorerNode node)
    {
        switch (node.Kind)
        {
            case NodeKind.DictionaryRoot:
                Style = ListStyle.Dictionary;
                foreach (var mainLanguage in Dictionary.DictionaryMainLanguages())
                {
                    foreach (var language in Dictionary.DictionaryLanguages(mainLanguage))
                    {
                        Rows.Add(CountRow(mainLanguage, language));
                    }
                }
                break;
            case NodeKind.MainLanguage:
                Style = ListStyle.MainLanguage;
                foreach (var language in node.Children.Where(child => child.Kind == NodeKind.Language))
                {
                    Rows.Add(CountRow(node.Title, language.Title));
                }
                break;
            case NodeKind.Language:
                Style = ListStyle.Language;
                var languageEntries = Dictionary.GetMainEntries(node.Title, node.MainLanguage!);
                if (Gojuon.IsJapaneseLanguage(node.Title))
                {
                    languageEntries = languageEntries
                        .OrderBy(entry => Gojuon.SortText(entry.Word, entry.Reading), Gojuon.Instance).ToList();
                }
                foreach (var entry in languageEntries)
                {
                    Rows.Add(new ExplorerRow(null) { Word = entry.Word });
                }
                break;
            case NodeKind.Letter:
                Style = ListStyle.WordEntry;
                if (Gojuon.IsJapaneseLanguage(node.Language!))
                {
                    AddWordRows(Dictionary.GetWords(node.Language!, node.MainLanguage!)
                        .Where(entry => Gojuon.BaseKanaOf(Gojuon.SortText(entry.Word, entry.Reading)) == node.Title)
                        .OrderBy(entry => Gojuon.SortText(entry.Word, entry.Reading), Gojuon.Instance));
                }
                else
                {
                    AddWordRows(Dictionary.GetWords(node.Language!, node.MainLanguage!, node.Title));
                }
                break;
            case NodeKind.MainEntry:
                Style = ListStyle.WordEntry;
                AddWordRows(Dictionary.GetWords(node.Title, node.Title, node.Language!, node.MainLanguage!));
                AddWordRows(Dictionary.GetSubWords(node.Title, node.Language!, node.MainLanguage!));
                break;
            case NodeKind.GroupsRoot:
                Style = ListStyle.Groups;
                foreach (var name in Groups.GetGroups())
                {
                    Rows.Add(new ExplorerRow(null)
                    {
                        GroupName = name,
                        SubGroupCount = Groups.SubGroupCount(name),
                        Count1 = DataTools.WordCount(Groups, Group, name),
                        LanguageCount = DataTools.UsedLanguagesCount(Groups, Group, name),
                    });
                }
                break;
            case NodeKind.Group:
                Style = ListStyle.WordEntryGroup;
                foreach (var sub in Groups.GetSubGroups(node.Title))
                {
                    AddGroupRows(Load(sub).Entries, sub.SubGroup);
                }
                break;
            case NodeKind.SubGroup:
                Style = ListStyle.WordEntrySubGroup;
                AddGroupRows(LoadSubGroup(node).Entries, node.Title);
                break;
            case NodeKind.GroupWord:
                Style = ListStyle.WordEntrySubGroup;
                AddGroupRows([(TestWord)node.Payload!], node.SubGroup!);
                break;
        }
    }

    private void AddWordRows(IEnumerable<WordEntry> entries)
    {
        foreach (var entry in entries)
        {
            Rows.Add(EntryRow(entry, entry));
        }
    }

    private void AddGroupRows(IEnumerable<TestWord> words, string subGroup)
    {
        foreach (var word in words)
        {
            Rows.Add(EntryRow(word.WordEntry, word, YesNo(word.Marked), subGroup));
        }
    }

    private ExplorerRow CountRow(string mainLanguage, string language) => new(null)
    {
        MainLanguage = mainLanguage,
        Language = language,
        Count1 = Dictionary.WordCount(language, mainLanguage),
        Count2 = Dictionary.WordCountTotal(language, mainLanguage),
    };

    private ExplorerRow EntryRow(WordEntry entry, object payload, string marked = "", string subGroup = "") =>
        new(payload)
        {
            Pre = entry.Pre,
            Word = entry.Word,
            Post = entry.Post,
            Meaning = entry.Meaning,
            WordType = Texts.DisplayWordType(entry.WordType),
            AdditionalInfo = entry.AdditionalTargetLangInfo,
            Reading = entry.Reading,
            Irregular = YesNo(entry.Irregular),
            Marked = marked,
            SubGroup = subGroup,
        };

    private string YesNo(bool value) => Texts.Get(value ? localization.YES : localization.NO);

    /// <summary>Decides whether the words of the <paramref name="rows"/> all belong to one language.</summary>
    /// <remarks>
    /// A dictionary node lists one language. For a group or a sub group the rows are only checked one by one when
    /// the group has several languages.
    /// </remarks>
    private bool HasOneLanguage(ExplorerNode node, IEnumerable<ExplorerRow> rows)
    {
        if (node.IsDictionaryBranch || GroupLanguageCount(node) <= 1)
        {
            return true;
        }
        return rows
            .Select(row => row.Entry)
            .OfType<WordEntry>()
            .Select(entry => Dictionary.GetMainEntry(entry).Language)
            .Distinct()
            .Count() <= 1;
    }

    private int GroupLanguageCount(ExplorerNode node) => node.Kind == NodeKind.Group
        ? DataTools.UsedLanguagesCount(Groups, Group, node.Title)
        : Group.GetLanguages(Groups.GetGroup(node.Group!, node.SubGroup!)).Count;

    private static bool IsSubGroupNode(ExplorerNode? node) =>
        node?.Kind is NodeKind.SubGroup or NodeKind.GroupWord;

    private void SelectPanel(PanelMode mode, bool selected)
    {
        if (selected)
        {
            Panel = mode;
        }
    }

    private void NotifyPanels()
    {
        OnPropertyChanged(nameof(ShowEditor));
        OnPropertyChanged(nameof(ShowMultiEditor));
    }

    /// <summary>Fills the word panel with the content from the selected <paramref name="row"/>.</summary>
    /// <remarks>
    /// Rows without word valid data (overview rows, rows during a word addition) leave the panel unchanged.
    /// </remarks>
    private void ShowInEditor(ExplorerRow? row)
    {
        if (_keepEditor || row?.Entry is not { } entry)
        {
            return;
        }
        var main = Dictionary.GetMainEntry(entry);
        if (row.Payload is TestWord word)
        {
            Editor.Show(word, main, IsSubGroupNode(SelectedNode));
        }
        else
        {
            Editor.Show(entry, main);
        }
    }

    /// <summary>
    /// When a new word is added, reloads the tree branch and the list of <paramref name="node"/> and selects the new
    /// word.
    /// </summary>
    /// <remarks>
    /// A selected main entry or group word is replaced by its reloaded counterpart, or by its parent when it is gone.
    /// When the word is not part of the list, the first row is selected and the word panel keeps the typed word.
    /// </remarks>
    private void ReloadAfterAdd(ExplorerNode node, WordEntry word)
    {
        var branch = node.Kind is NodeKind.MainEntry or NodeKind.GroupWord ? node.Parent! : node;
        _keepEditor = true;
        try
        {
            branch.Invalidate();
            if (branch == node)
            {
                LoadList();
            }
            else
            {
                SelectedNode = branch.Children.FirstOrDefault(child => child.Title == node.Title) ?? branch;
            }
        }
        finally
        {
            _keepEditor = false;
        }
        if (Rows.FirstOrDefault(row => row.Entry?.WordIndex == word.WordIndex) is { } added)
        {
            SelectedRow = added;
        }
    }

    /// <summary>Replaces <paramref name="row"/> with a new row that shows the changed word.</summary>
    /// <remarks>A group row keeps its marked flag when <paramref name="marked"/> is <c>null</c>.</remarks>
    private ExplorerRow ChangedRow(ExplorerRow row, WordEntry updated, bool? marked)
    {
        if (row.Payload is not TestWord word)
        {
            return EntryRow(updated, updated);
        }
        var testWord = new TestWord(updated, marked ?? word.Marked, word.Example);
        return EntryRow(updated, testWord, YesNo(testWord.Marked), row.SubGroup);
    }

    /// <summary>Replaces <paramref name="row"/> by the <paramref name="changed"/> row and selects it.</summary>
    private void ReplaceRow(ExplorerRow row, ExplorerRow changed)
    {
        if (ShowSubRows)
        {
            SubRows[SubRows.IndexOf(row)] = changed;
            SelectedSubRow = changed;
        }
        else
        {
            Rows[Rows.IndexOf(row)] = changed;
            SelectedRow = changed;
        }
    }

    private ExplorerNode CreateNode(NodeKind kind, string title, ExplorerNode? parent, bool hasChildren = false,
        object? payload = null)
    {
        var node = new ExplorerNode(kind, title, parent, hasChildren, payload);
        node.ExpandRequested += LoadChildren;
        return node;
    }

    private GroupDto Load(GroupEntry entry) => Group.Load(entry);

    private GroupDto LoadSubGroup(ExplorerNode node) => Load(Groups.GetGroup(node.Group!, node.SubGroup!));

    /// <summary>Handles a language switch. Renames the roots and refills the list.</summary>
    /// <remarks>The selected row keeps its position.</remarks>
    private void OnTextsChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != UiTexts.IndexerName)
        {
            return;
        }
        Title = Texts.Get(localization.EXPLORER_TITLE);
        Editor.RefreshTexts();
        Multi.RefreshTexts();
        Roots[0].Title = Texts.Get(localization.TREE_DICTIONARY);
        Roots[1].Title = Texts.Get(localization.TREE_GROUPS);
        var selected = SelectedRow is null ? -1 : Rows.IndexOf(SelectedRow);
        LoadList();
        if (selected >= 0 && selected < Rows.Count)
        {
            SelectedRow = Rows[selected];
        }
    }

    public override void OnClosed() => Texts.PropertyChanged -= OnTextsChanged;
}
