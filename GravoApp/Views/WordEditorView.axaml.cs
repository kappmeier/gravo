using System.ComponentModel;
using Avalonia.Controls;
using Gravo;
using GravoApp.ViewModels;
using GravoApp.ViewModels.Explorer;

namespace GravoApp.Views;

/// <summary>Shows the word panel of the vocabulary explorer as defined by the <c>WordEditorViewModel</c>.</summary>
/// <remarks>
/// The view shares the <c>ExplorerViewModel</c> of the explorer. After a word was added, the pre box gets the focus
/// with its text selected. Kana input is enabled on the Reading box when the shown language is Japanese.
/// </remarks>
public partial class WordEditorView : UserControl
{
    private ExplorerViewModel? _viewModel;

    public WordEditorView()
    {
        InitializeComponent();
    }

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        if (_viewModel is not null)
        {
            _viewModel.WordAdded -= SelectPre;
            _viewModel.Editor.PropertyChanged -= OnEditorPropertyChanged;
            _viewModel.Editor.KanaScriptSelection.PropertyChanged -= OnKanaScriptSelectionPropertyChanged;
        }
        _viewModel = DataContext as ExplorerViewModel;
        if (_viewModel is not null)
        {
            _viewModel.WordAdded += SelectPre;
            _viewModel.Editor.PropertyChanged += OnEditorPropertyChanged;
            _viewModel.Editor.KanaScriptSelection.PropertyChanged += OnKanaScriptSelectionPropertyChanged;
            UpdateKanaInput();
        }
    }

    private void OnEditorPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(WordEditorViewModel.Language))
        {
            UpdateKanaInput();
        }
    }

    private void OnKanaScriptSelectionPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(KanaScriptSelection.SelectedIndex) && _viewModel is not null)
        {
            KanaInputBehavior.SetScript(ReadingBox, _viewModel.Editor.KanaScriptSelection.SelectedScript);
        }
    }

    private void UpdateKanaInput()
    {
        if (_viewModel is not null)
        {
            KanaInputBehavior.SetEnabled(ReadingBox, Languages.IsJapanese(_viewModel.Editor.Language));
            KanaInputBehavior.SetScript(ReadingBox, _viewModel.Editor.KanaScriptSelection.SelectedScript);
        }
    }

    private void SelectPre()
    {
        PreBox.Focus();
        PreBox.SelectAll();
    }
}
