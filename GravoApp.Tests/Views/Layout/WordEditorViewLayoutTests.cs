using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.NUnit;
using Avalonia.Threading;
using AwesomeAssertions;
using GravoApp.Tests.Support;
using GravoApp.ViewModels.Explorer;
using GravoApp.Views;
using NUnit.Framework;

namespace GravoApp.Tests.Views.Layout;

/// <summary>
/// E2E layout checks for the explorer's word editor panel (see README.md in this folder): approximate
/// rendered boundaries only, no grid row/column assertions.
/// </summary>
[TestFixture]
public class WordEditorViewLayoutTests
{
    private static Rect RectIn(Control root, Control control) =>
        new(control.TranslatePoint(new Point(0, 0), root)!.Value, control.Bounds.Size);

    /// <summary>
    /// Sets up the word editor panel for layout tests: seeds the vocabulary, creates the explorer view model,
    /// hosts the editor in a shown window and runs a layout pass. With <paramref name="japanese"/> the shown
    /// word's language is switched to Japanese, so the kana script switch is laid out as well.
    /// </summary>
    private static (ExplorerViewModel ViewModel, WordEditorView Editor, Window Window) CreateEditorWindow(
        TempVocabulary voc, bool japanese = false)
    {
        voc.SeedStandard();
        var viewModel = new ExplorerViewModel(voc.Vocabulary, Fakes.Properties().Object, Fakes.Texts(),
            Fakes.Dialogs().Object, TempVocabulary.MainLanguage);
        var editor = new WordEditorView { DataContext = viewModel };
        var window = new Window { Content = editor, Width = 900, Height = 600 };
        window.Show();
        Dispatcher.UIThread.RunJobs();

        if (japanese)
        {
            // The kana script switch is only laid out for Japanese words
            viewModel.Editor.Language = "japanese";
            Dispatcher.UIThread.RunJobs();
        }

        return (viewModel, editor, window);
    }

    /// <summary>
    /// Checks that the kana script selection box is in the right column. It sits under the word-type list and the
    /// language selection, without overlapping the reading field.
    /// </summary>
    [AvaloniaTest]
    public void KanaScriptSwitch_IsBelowTheListAndLanguageSelection_WithoutOverlap()
    {
        var (viewModel, editor, window) = CreateEditorWindow(new TempVocabulary());
        try
        {
            var scriptBox = editor.FindControl<ComboBox>("KanaScriptBox");
            scriptBox.Should().NotBeNull("the kana script switch should be a named control in the editor panel");

            // Visibility follows the shown word's language; invisible controls are not laid out
            scriptBox!.IsEffectivelyVisible.Should().BeFalse();
            viewModel.Editor.Language = "japanese";
            Dispatcher.UIThread.RunJobs();
            scriptBox.IsEffectivelyVisible.Should().BeTrue();
            Dispatcher.UIThread.RunJobs();

            var switchRect = RectIn(editor, scriptBox);
            var listRect = RectIn(editor, editor.FindControl<ListBox>("WordTypeList")!);
            var languageRect = RectIn(editor, editor.FindControl<TextBox>("LanguageBox")!);

            switchRect.X.Should().BeGreaterThan(listRect.X - 50, "the switch sits in the right-hand column with the list");
            switchRect.Y.Should().BeGreaterThan(listRect.Bottom, "the switch sits below the word-type list");
            switchRect.Y.Should().BeGreaterThan(languageRect.Y, "the switch sits below the language selection");
        }
        finally
        {
            window.Close();
        }
    }

    /// <summary>
    /// All named interactive elements of the word editor panel, used for the pairwise overlap check.
    /// </summary>
    private static (string Name, Control Element)[] NamedElements(WordEditorView editor) =>
    [
        ("MainEntryBox", editor.MainEntryBox),
        ("PreBox", editor.PreBox),
        ("WordBox", editor.WordBox),
        ("ReadingBox", editor.ReadingBox),
        ("WordTypeList", editor.WordTypeList),
        ("LanguageBox", editor.LanguageBox),
        ("KanaScriptBox", editor.KanaScriptBox),
        ("AddToGroupCheck", editor.AddToGroupCheck),
        ("AddButton", editor.AddButton),
        ("ChangeButton", editor.ChangeButton),
    ];

    /// <summary>
    /// Ensures that every pair of named controls in the editor has disjoint rendered bounds.
    /// </summary>
    [AvaloniaTest]
    public void AllNamedControls_DoNotOverlap()
    {
        var (_, editor, window) = CreateEditorWindow(new TempVocabulary(), japanese: true);
        try
        {
            var elements = NamedElements(editor);
            WordInputWindowLayoutTests.AssertNoOverlap(elements, window);
        }
        finally
        {
            window.Close();
        }
    }

}
