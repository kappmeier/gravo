using System.Collections.ObjectModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.NUnit;
using Avalonia.Threading;
using AwesomeAssertions;
using Gravo;
using GravoApp.Localization;
using GravoApp.Tests.Support;
using GravoApp.ViewModels;
using GravoApp.Views;
using Moq;
using NUnit.Framework;

namespace GravoApp.Tests.Views.Layout;

/// <summary>
/// E2E layout checks for the word input window: they assert approximate rendered boundaries, not exact grid
/// rows/columns. This allows to rearrange freely as long as the controls stay in their expected areas
/// without overlapping.
/// </summary>
[TestFixture]
public class WordInputWindowLayoutTests
{
    /// <summary>
    /// Helper method to create a new instance of the word input view model to test.
    /// </summary>
    private static WordInputViewModel CreateViewModel()
    {
        var dictionary = new Mock<IDictionaryDao>();
        dictionary.Setup(d => d.DictionaryLanguages("german")).Returns(new List<string> { "english" });
        dictionary.Setup(d => d.DictionaryMainLanguages()).Returns(new List<string> { "german" });
        var groups = new Mock<IGroupsDao>();
        groups.Setup(g => g.GetGroups()).Returns(new Collection<string>());
        return new WordInputViewModel(
            VocabularyDatabase.CreateForTest(new Mock<IDataBaseOperation>().Object, dictionary.Object, groups.Object,
                new Mock<IGroupDao>().Object),
            Fakes.Properties().Object, Fakes.Texts(), Fakes.Dialogs().Object, AppServices.MainLanguage);
    }

    private static Point TopLeftInWindow(Control control, Window window) =>
        control.TranslatePoint(new Point(0, 0), window)!.Value;

    private static Rect RectInWindow(Control control, Window window) =>
        new(TopLeftInWindow(control, window), control.Bounds.Size);

    /// <summary>
    /// All named interactive elements of the word input window, used for the pairwise overlap check.
    /// </summary>
    private static (string Name, Control Element)[] NamedElements(WordInputWindow window) =>
    [
        ("LanguageBox", window.LanguageBox),
        ("DirectAddCheck", window.DirectAddCheck),
        ("MainEntryBox", window.MainEntryBox),
        ("WordBox", window.WordBox),
        ("ReadingBox", window.ReadingBox),
        ("WordTypeList", window.WordTypeList),
        ("KanaScriptBox", window.KanaScriptBox),
        ("AddButton", window.AddButton),
        ("CloseButton", window.CloseButton),
    ];

    /// <summary>
    /// Checks that the kana script switch is positioned on the left side of the dialog, and in the bottom row.
    /// It should not overlap and below the reading field without overlapping it.
    /// </summary>
    [AvaloniaTest]
    public void KanaScriptSwitch_IsOnTheLeftAndBelowTheReadingField_WithoutOverlap()
    {
        var viewModel = CreateViewModel();
        var fixture = ViewLocator.CreateWindow(viewModel).Should().BeOfType<WordInputWindow>().Which;
        fixture.Show();
        Dispatcher.UIThread.RunJobs(); // layout pass

        var scriptBox = fixture.FindControl<ComboBox>("KanaScriptBox");
        scriptBox.Should().NotBeNull("the kana script switch should be a named control in the window");

        // Switch to Japanese to ensure the kana script switch is laid out before measuring the rendered bounds
        scriptBox!.IsEffectivelyVisible.Should().BeFalse();
        viewModel.NewLanguages = true;
        viewModel.LanguageText = "japanese";
        Dispatcher.UIThread.RunJobs();
        scriptBox.IsEffectivelyVisible.Should().BeTrue();
        Dispatcher.UIThread.RunJobs();

        var switchRect = RectInWindow(scriptBox, fixture);
        var readingRect = RectInWindow(fixture.ReadingBox, fixture);

        switchRect.X.Should().BeLessThan(400);
        switchRect.X.Should().BeLessThan(readingRect.X, "the switch sits left of the word fields");
        switchRect.Y.Should().BeGreaterThan(readingRect.Y, "the switch sits in the bottom row, below the form");
    }

    /// <summary>
    /// Generalized overlap guard: every pair of named controls in the window must have disjoint rendered bounds.
    /// </summary>
    [AvaloniaTest]
    public void AllNamedControls_DoNotOverlap()
    {
        var viewModel = CreateViewModel();
        var fixture = ViewLocator.CreateWindow(viewModel).Should().BeOfType<WordInputWindow>().Which;
        fixture.Show();
        Dispatcher.UIThread.RunJobs(); // layout pass

        // The kana script switch is only laid out for Japanese; select it so all elements have real bounds
        viewModel.NewLanguages = true;
        viewModel.LanguageText = "japanese";
        Dispatcher.UIThread.RunJobs();

        var elements = NamedElements(fixture);
        for (var i = 0; i < elements.Length; i++)
        {
            for (var j = i + 1; j < elements.Length; j++)
            {
                var first = RectInWindow(elements[i].Element, fixture);
                var second = RectInWindow(elements[j].Element, fixture);
                first.Intersects(second).Should().BeFalse(
                    $"{elements[i].Name} must not overlap {elements[j].Name}");
            }
        }
    }
}
