using System.ComponentModel;
using Avalonia.Controls;
using GravoApp.ViewModels;

namespace GravoApp.Views;

/// <summary>The quiz window view. All behavior lives in <c>QuizViewModel</c>.</summary>
/// <remarks>
/// The input box has the focus on opening and after each answer once its messages are closed. It selects its text
/// when the view model requests it. Kana input is enabled when the current answer is marked as Japanese.
/// </remarks>
public partial class QuizWindow : Window
{
    private QuizViewModel? _viewModel;

    public QuizWindow()
    {
        InitializeComponent();
        Opened += (_, _) => InputBox.Focus();
    }

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        if (_viewModel is not null)
        {
            _viewModel.SelectInputRequested -= SelectInput;
            _viewModel.FocusInputRequested -= FocusInput;
            _viewModel.PropertyChanged -= OnViewModelPropertyChanged;
        }
        _viewModel = DataContext as QuizViewModel;
        if (_viewModel is not null)
        {
            _viewModel.SelectInputRequested += SelectInput;
            _viewModel.FocusInputRequested += FocusInput;
            _viewModel.PropertyChanged += OnViewModelPropertyChanged;
            KanaInputBehavior.SetEnabled(InputBox, _viewModel.ExpectsJapaneseAnswer);
        }
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(QuizViewModel.ExpectsJapaneseAnswer) && _viewModel is not null)
        {
            KanaInputBehavior.SetEnabled(InputBox, _viewModel.ExpectsJapaneseAnswer);
        }
    }

    private void FocusInput() => InputBox.Focus();

    private void SelectInput()
    {
        InputBox.Focus();
        InputBox.SelectAll();
    }
}
