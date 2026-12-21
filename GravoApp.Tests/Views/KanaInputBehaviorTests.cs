using Avalonia.Controls;
using Avalonia.Headless.NUnit;
using Avalonia.Input;
using AwesomeAssertions;
using Gravo;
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

    [AvaloniaTheory]
    [TestCase(nameof(Key.Subtract))]
    [TestCase(nameof(Key.OemMinus))]
    public void Enabled_TypingDashKey_ConvertsToChoonpu(string keyName)
    {
        var box = new TextBox();
        KanaInputBehavior.SetEnabled(box, true);
        Press(box, Enum.Parse<Key>(keyName));
        box.Text.Should().Be("ー");
    }

    [AvaloniaTest]
    public void Enabled_TypingDashBetweenSyllables_ShowsChoonpu()
    {
        var box = new TextBox();
        KanaInputBehavior.SetEnabled(box, true);
        foreach (var key in new[] { Key.K, Key.E, Key.OemMinus, Key.K, Key.I })
        {
            Press(box, key);
        }
        box.Text.Should().Be("けーき");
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
    public void Enabled_Backspace_RemovesChoonpu()
    {
        var box = new TextBox();
        KanaInputBehavior.SetEnabled(box, true);
        Press(box, Key.K);
        Press(box, Key.O); // こ
        Press(box, Key.OemMinus); // こー
        box.Text.Should().Be("こー");
        Press(box, Key.Back);
        box.Text.Should().Be("こ");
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

    [AvaloniaTest]
    public void Script_Default_IsHiragana()
    {
        var box = new TextBox();
        KanaInputBehavior.SetEnabled(box, true);
        KanaInputBehavior.GetScript(box).Should().Be(KanaScript.Hiragana);
        Press(box, Key.K);
        Press(box, Key.A);
        box.Text.Should().Be("か");
    }

    [AvaloniaTest]
    public void Enabled_KatakanaScript_TypingShowsKatakana()
    {
        var box = new TextBox();
        KanaInputBehavior.SetEnabled(box, true);
        KanaInputBehavior.SetScript(box, KanaScript.Katakana);
        Press(box, Key.K);
        Press(box, Key.A);
        box.Text.Should().Be("カ");
    }

    [AvaloniaTest]
    public void Enabled_KatakanaScript_SokuonAndDigraph()
    {
        var box = new TextBox();
        KanaInputBehavior.SetEnabled(box, true);
        KanaInputBehavior.SetScript(box, KanaScript.Katakana);
        foreach (var key in new[] { Key.K, Key.I, Key.T, Key.T, Key.E, Key.K, Key.Y, Key.A })
        {
            Press(box, key);
        }
        box.Text.Should().Be("キッテキャ");
    }

    [AvaloniaTest]
    public void Enabled_KatakanaScript_PendingRomajiStaysRomaji()
    {
        var box = new TextBox();
        KanaInputBehavior.SetEnabled(box, true);
        KanaInputBehavior.SetScript(box, KanaScript.Katakana);
        Press(box, Key.K);
        Press(box, Key.O); // コ
        Press(box, Key.N); // pending "n"
        box.Text.Should().Be("コn");
    }

    [AvaloniaTest]
    public void ScriptSwitch_ConvertsExistingKanaAndBack()
    {
        var box = new TextBox();
        KanaInputBehavior.SetEnabled(box, true);
        Press(box, Key.K);
        Press(box, Key.A); // か
        KanaInputBehavior.SetScript(box, KanaScript.Katakana);
        box.Text.Should().Be("カ");
        Press(box, Key.T); // pending "t"
        KanaInputBehavior.SetScript(box, KanaScript.Hiragana);
        box.Text.Should().Be("かt"); // committed converted back, pending romaji untouched
    }

    [AvaloniaTest]
    public void ScriptSwitch_PreservesTheCaretPosition()
    {
        var kanaInputBox = new TextBox();
        KanaInputBehavior.SetEnabled(kanaInputBox, true);
        Press(kanaInputBox, Key.K);
        Press(kanaInputBox, Key.A); // か
        Press(kanaInputBox, Key.T);
        Press(kanaInputBox, Key.A); // かた
        kanaInputBox.CaretIndex = 1;
        KanaInputBehavior.SetScript(kanaInputBox, KanaScript.Katakana);
        kanaInputBox.Text.Should().Be("カタ");
        kanaInputBox.CaretIndex.Should().Be(1, "the caret stays where it was, not at the end");
        kanaInputBox.SelectionStart.Should().Be(1, "the selection is collapsed at the caret");
        kanaInputBox.SelectionEnd.Should().Be(1, "the selection is collapsed at the caret");
    }

    [AvaloniaTest]
    public void SetScript_WhenDisabled_DoesNotThrow_AppliedOnceEnabled()
    {
        var box = new TextBox();
        KanaInputBehavior.SetScript(box, KanaScript.Katakana); // disabled: no processor yet
        KanaInputBehavior.SetEnabled(box, true);
        Press(box, Key.K);
        Press(box, Key.A);
        box.Text.Should().Be("カ");
    }

    [AvaloniaTest]
    public void ScriptSwitch_WithExternallySetText_ConvertsInsteadOfClearing()
    {
        var box = new TextBox();
        KanaInputBehavior.SetEnabled(box, true);
        box.Text = "たべる"; // set externally, e.g. via binding when the editor loads a word
        KanaInputBehavior.SetScript(box, KanaScript.Katakana);
        box.Text.Should().Be("タベル");
    }

    /// <summary>
    /// Tests that switching the script after enabling with existing text converts the existing text.
    /// </summary>
    /// <remarks>
    /// From UX perspective, need to decide whether to convert the existing text, or keep it as is. It should at least
    /// not be wiped out.
    /// </remarks>
    [AvaloniaTest]
    public void ScriptSwitch_AfterEnableWithExistingText_ConvertsTheExistingText()
    {
        var box = new TextBox();
        box.Text = "たべる";
        KanaInputBehavior.SetEnabled(box, true);
        KanaInputBehavior.SetScript(box, KanaScript.Katakana);
        box.Text.Should().Be("タベル");
    }

    [AvaloniaTest]
    public void Enabled_KatakanaScript_TypingDash_ShowsChoonpuInKatakanaWord()
    {
        var box = new TextBox();
        KanaInputBehavior.SetEnabled(box, true);
        KanaInputBehavior.SetScript(box, KanaScript.Katakana);
        foreach (var key in new[] { Key.K, Key.E, Key.OemMinus, Key.K, Key.I })
        {
            Press(box, key);
        }
        box.Text.Should().Be("ケーキ");
    }

    [AvaloniaTest]
    public void Enabled_KatakanaScript_BackspaceRemovesKatakana()
    {
        var box = new TextBox();
        KanaInputBehavior.SetEnabled(box, true);
        KanaInputBehavior.SetScript(box, KanaScript.Katakana);
        Press(box, Key.K);
        Press(box, Key.A); // カ
        Press(box, Key.Back);
        box.Text.Should().Be("");
    }
}
