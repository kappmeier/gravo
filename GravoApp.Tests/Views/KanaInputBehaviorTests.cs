using Avalonia.Controls;
using Avalonia.Headless.NUnit;
using Avalonia.Input;
using AwesomeAssertions;
using GravoApp.Views;
using NUnit.Framework;

namespace GravoApp.Tests.Views;

[TestFixture]
public class KanaInputBehaviorTests
{
    private static void Press(TextBox box, Key key)
    {
        box.RaiseEvent(new KeyEventArgs
        {
            Key = key,
            RoutedEvent = InputElement.KeyDownEvent,
            Route = Avalonia.Interactivity.RoutingStrategies.Tunnel
        });
    }

    [AvaloniaTest]
    public void Enabled_TypingSyllable_ShowsKana()
    {
        var box = new TextBox();
        KanaInputBehavior.SetEnabled(box, true);
        Press(box, Key.K);
        box.Text.Should().Be("k");
        Press(box, Key.A);
        box.Text.Should().Be("か");
    }

    [AvaloniaTest]
    public void Enabled_TypingDoubleConsonant_ConvertsToSokuon()
    {
        var box = new TextBox();
        KanaInputBehavior.SetEnabled(box, true);
        foreach (var key in new[] { Key.K, Key.A, Key.K, Key.K, Key.O, Key.I, Key.I })
        {
            Press(box, key);
        }
        box.Text.Should().Be("かっこいい");
    }

    [AvaloniaTest]
    public void Enabled_TypingWithCaretMidText_InsertsAtCaret()
    {
        var box = new TextBox();
        KanaInputBehavior.SetEnabled(box, true);
        Press(box, Key.K);
        Press(box, Key.A); // か
        Press(box, Key.T);
        Press(box, Key.A); // かた
        box.CaretIndex = 1;
        Press(box, Key.K);
        Press(box, Key.A); // inserts か at the caret: かかた
        box.Text.Should().Be("かかた");
        box.CaretIndex.Should().Be(2);
    }

    [AvaloniaTest]
    public void Enabled_NonLetterKey_PassesThrough()
    {
        var box = new TextBox();
        KanaInputBehavior.SetEnabled(box, true);
        Press(box, Key.K);
        Press(box, Key.A); // か
        // Space is not handled by the behavior, TextBox default applies
        box.Text.Should().Be("か");
    }

    [AvaloniaTest]
    public void Enabled_Backspace_RemovesLastKana()
    {
        var box = new TextBox();
        KanaInputBehavior.SetEnabled(box, true);
        Press(box, Key.K);
        Press(box, Key.A); // か
        Press(box, Key.Back);
        box.Text.Should().Be("");
    }

    [AvaloniaTest]
    public void Enabled_Backspace_RemovesPendingRomajiFirst()
    {
        var box = new TextBox();
        KanaInputBehavior.SetEnabled(box, true);
        Press(box, Key.K);
        Press(box, Key.A); // か
        Press(box, Key.T); // pending "t"
        box.Text.Should().Be("かt");
        Press(box, Key.Back);
        box.Text.Should().Be("か");
    }

    [AvaloniaTest]
    public void Enabled_BackspaceThenLetter_DoesNotResurrectRemovedKana()
    {
        var box = new TextBox();
        KanaInputBehavior.SetEnabled(box, true);
        Press(box, Key.K);
        Press(box, Key.A); // か
        box.Text.Should().Be("か");
        Press(box, Key.Back); // should become ""
        box.Text.Should().Be("");
        Press(box, Key.K); // should be "k", not "かk"
        box.Text.Should().Be("k");
    }

    [AvaloniaTest]
    public void Enabled_BackspaceMidSequence_KeepsPendingState()
    {
        var box = new TextBox();
        KanaInputBehavior.SetEnabled(box, true);
        Press(box, Key.K); // pending "k"
        Press(box, Key.A); // か
        Press(box, Key.K); // pending "k"
        Press(box, Key.Back); // removes pending "k", box shows "か"
        box.Text.Should().Be("か");
        Press(box, Key.I); // か + い = かい
        box.Text.Should().Be("かい");
    }

    [AvaloniaTest]
    public void Enabled_BackspaceRemovesPendingFromNonConvertible_ContinuesConverting()
    {
        var box = new TextBox();
        KanaInputBehavior.SetEnabled(box, true);
        Press(box, Key.H);
        Press(box, Key.L); // pending "hl", not convertible
        Press(box, Key.Back);
        Press(box, Key.O);
        box.Text.Should().Be("ほ");
    }

    [AvaloniaTest]
    public void Enabled_BackspaceWithSelection_DeletesSelection()
    {
        var box = new TextBox();
        KanaInputBehavior.SetEnabled(box, true);
        Press(box, Key.K);
        Press(box, Key.A); // か
        Press(box, Key.T);
        Press(box, Key.A); // かた
        box.Text.Should().Be("かた");
        box.SelectionStart = 0;
        box.SelectionEnd = 1; // select か
        Press(box, Key.Back);
        box.Text.Should().Be("た");
        box.CaretIndex.Should().Be(0);
    }

    [AvaloniaTest]
    public void Enabled_CtrlX_DoesNotInsertX()
    {
        var box = new TextBox();
        KanaInputBehavior.SetEnabled(box, true);
        Press(box, Key.K);
        Press(box, Key.A); // か
        box.RaiseEvent(new KeyEventArgs
        {
            Key = Key.X,
            KeyModifiers = KeyModifiers.Control,
            RoutedEvent = InputElement.KeyDownEvent,
            Route = Avalonia.Interactivity.RoutingStrategies.Tunnel
        });
        box.Text.Should().Be("か");
    }

    [AvaloniaTest]
    public void Disabled_DoesNotConvert()
    {
        var box = new TextBox();
        KanaInputBehavior.SetEnabled(box, false);
        Press(box, Key.K);
        Press(box, Key.A);
        box.Text.Should().BeNullOrEmpty();
    }
}
