using System.ComponentModel;
using Avalonia.Controls;
using Gravo;
using GravoApp.ViewModels;

namespace GravoApp.Views;

/// <summary>
/// The dialog that adds words to the dictionary. All behavior is implemented in <c>WordInputViewModel</c>.
/// </summary>
/// <remarks>
/// The main entry box has the focus on opening. After each add it gets the focus back with its text selected, so
/// the next word can be typed immediately. Kana input is enabled on the Reading box for Japanese.
/// </remarks>
public partial class WordInputWindow : Window
{
    private WordInputViewModel? _viewModel;

    public WordInputWindow()
    {
        InitializeComponent();
        Opened += (_, _) => MainEntryBox.Focus();
    }

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        if (_viewModel is not null)
        {
            _viewModel.SelectMainEntryRequested -= SelectMainEntry;
            _viewModel.PropertyChanged -= OnViewModelPropertyChanged;
            _viewModel.KanaScriptSelection.PropertyChanged -= OnKanaScriptSelectionPropertyChanged;
        }
        _viewModel = DataContext as WordInputViewModel;
        if (_viewModel is not null)
        {
            _viewModel.SelectMainEntryRequested += SelectMainEntry;
            _viewModel.PropertyChanged += OnViewModelPropertyChanged;
            _viewModel.KanaScriptSelection.PropertyChanged += OnKanaScriptSelectionPropertyChanged;
            UpdateKanaInput();
        }
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(WordInputViewModel.SelectedLanguage) or nameof(WordInputViewModel.LanguageText)
            or nameof(WordInputViewModel.NewLanguages))
        {
            UpdateKanaInput();
        }
    }

    private void OnKanaScriptSelectionPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(KanaScriptSelection.SelectedIndex) && _viewModel is not null)
        {
            KanaInputBehavior.SetScript(ReadingBox, _viewModel.KanaScriptSelection.SelectedScript);
        }
    }

    private void UpdateKanaInput()
    {
        if (_viewModel is not null)
        {
            KanaInputBehavior.SetEnabled(ReadingBox, Languages.IsJapanese(_viewModel.Language));
            KanaInputBehavior.SetScript(ReadingBox, _viewModel.KanaScriptSelection.SelectedScript);
        }
    }

    private void SelectMainEntry()
    {
        MainEntryBox.Focus();
        MainEntryBox.SelectAll();
    }
}
