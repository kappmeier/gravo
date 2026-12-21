Imports AwesomeAssertions
Imports Gravo
Imports NUnit.Framework

<TestFixture>
Public Class KanaInputProcessorTests

    <Test>
    Public Sub AppendText_SingleSyllable_ConvertsToKana()
        Dim p = New KanaInputProcessor()
        p.AppendText("k")
        p.AppendText("a").Should().Be("か")
    End Sub

    <Test>
    Public Sub AppendText_MultipleSyllables_ConvertsAll()
        Dim p = New KanaInputProcessor()
        p.AppendText("ta")
        p.AppendText("be")
        p.AppendText("ru").Should().Be("たべる")
    End Sub

    <Test>
    Public Sub AppendText_SingleConsonant_StaysPending()
        Dim p = New KanaInputProcessor()
        p.AppendText("k").Should().Be("k")
    End Sub

    <Test>
    Public Sub AppendText_DoubledConsonant_ConvertsToSokuon()
        Dim p = New KanaInputProcessor()
        p.AppendText("k")
        p.AppendText("i")
        p.AppendText("t")
        p.AppendText("t")
        p.AppendText("e").Should().Be("きって")
    End Sub

    ''' <summary>
    ''' Typing "tsu" letter by letter must yield つ, not っす, as the "t" should not emit a sokuon.
    ''' </summary>
    <Test>
    Public Sub AppendText_Tsu_ConvertsToTsu()
        Dim p = New KanaInputProcessor()
        p.AppendText("t").Should().Be("t")
        p.AppendText("s").Should().Be("ts")
        p.AppendText("u").Should().Be("つ")
    End Sub

    <Test>
    Public Sub AppendText_Ttsu_ConvertsToSokuonTsu()
        Dim p = New KanaInputProcessor()
        p.AppendText("t")
        p.AppendText("t")
        p.AppendText("s")
        p.AppendText("u").Should().Be("っつ")
    End Sub

    ''' <summary>
    ''' Tests that a single "n" stays pending for live input (IME).
    ''' </summary>
    ''' <remarks>
    ''' The trailing "n" can be extended to a な行 digraph (n-hiragana) or ん.
    ''' </remarks>
    <Test>
    Public Sub AppendText_SingleN_StaysPending()
        Dim p = New KanaInputProcessor()
        p.AppendText("ko").Should().Be("こ")
        p.AppendText("n").Should().Be("こn")
    End Sub

    ''' <summary>
    ''' Tests that a double "n" converts to ん for live input (IME).
    ''' </summary>
    <Test>
    Public Sub AppendText_DoubleN_ConvertsToん()
        Dim p = New KanaInputProcessor()
        p.AppendText("ko")
        p.AppendText("n").Should().Be("こn")
        p.AppendText("n").Should().Be("こん")
    End Sub

    <Test>
    Public Sub AppendText_NThenVowel_ConvertsToNaRow()
        Dim p = New KanaInputProcessor()
        p.AppendText("ko")
        p.AppendText("n").Should().Be("こn")
        p.AppendText("i").Should().Be("こに")
    End Sub

    <Test>
    Public Sub AppendText_KatakanaScript_ConvertsToKatakana()
        Dim p = New KanaInputProcessor()
        p.Script = KanaScript.Katakana
        p.AppendText("k")
        p.AppendText("a").Should().Be("カ")
    End Sub

    <Test>
    Public Sub AppendText_KatakanaScript_SokuonAndDigraph()
        Dim p = New KanaInputProcessor()
        p.Script = KanaScript.Katakana
        p.AppendText("k")
        p.AppendText("i")
        p.AppendText("t")
        p.AppendText("t")
        p.AppendText("e").Should().Be("キッテ")
        p.AppendText("kya").Should().Be("キッテキャ")
    End Sub

    <Test>
    Public Sub AppendText_KatakanaScript_PendingRomajiStaysRomaji()
        Dim p = New KanaInputProcessor()
        p.Script = KanaScript.Katakana
        p.AppendText("ko")
        p.AppendText("n").Should().Be("コn")
    End Sub

    <Test>
    Public Sub AppendText_Dash_ConvertsToChoonpu()
        Dim p = New KanaInputProcessor()
        p.AppendText("-").Should().Be("ー")
    End Sub

    <Test>
    Public Sub AppendText_SyllablesAroundDash_ConvertWithChoonpu()
        Dim p = New KanaInputProcessor()
        p.AppendText("k")
        p.AppendText("e")
        p.AppendText("-")
        p.AppendText("k")
        p.AppendText("i").Should().Be("けーき")
    End Sub

    <Test>
    Public Sub AppendText_Dash_KatakanaScript_ChoonpuUnchanged()
        Dim p = New KanaInputProcessor()
        p.Script = KanaScript.Katakana
        p.AppendText("ke")
        p.AppendText("-")
        p.AppendText("ki").Should().Be("ケーキ")
    End Sub

    <Test>
    Public Sub Backspace_RemovesPendingRomajiFirst()
        Dim p = New KanaInputProcessor()
        p.AppendText("k")
        p.AppendText("a") ' か
        p.AppendText("t") ' pending "t"
        p.Backspace().Should().Be("か")
    End Sub

    <Test>
    Public Sub Backspace_RemovesCommittedKanaWhenNoPending()
        Dim p = New KanaInputProcessor()
        p.AppendText("ka") ' か
        p.Backspace().Should().Be("")
    End Sub

    <Test>
    Public Sub Backspace_RemovesPendingFromNonConvertible_Converts()
        Dim p = New KanaInputProcessor()
        p.AppendText("h")
        p.AppendText("l") ' pending "hl", not convertible
        p.Backspace()     ' removes "l", pending "h"
        p.AppendText("o").Should().Be("ほ")
    End Sub

    <Test>
    Public Sub Backspace_Onん_RemovesCompletely()
        Dim p = New KanaInputProcessor()
        p.AppendText("ji")
        p.AppendText("n")
        p.AppendText("n").Should().Be("じん")
        p.Backspace().Should().Be("じ")
    End Sub

    <Test>
    Public Sub Backspace_RemovesCommittedChoonpu()
        Dim p = New KanaInputProcessor()
        p.AppendText("ko")
        p.AppendText("-") ' こー
        p.Backspace().Should().Be("こ")
    End Sub

    <Test>
    Public Sub BackspaceAt_MidText_RemovesCharBeforeCaret()
        Dim p = New KanaInputProcessor()
        p.AppendText("ta")
        p.AppendText("be")
        p.AppendText("ru") ' たべる
        Dim result = p.BackspaceAt(2) ' caret between べ and る: removes べ
        result.Text.Should().Be("たる")
        result.Caret.Should().Be(1)
    End Sub

    <Test>
    Public Sub BackspaceAt_InPending_RemovesPendingChar()
        Dim p = New KanaInputProcessor()
        p.AppendText("ka") ' か
        p.AppendText("t")  ' かt (pending)
        Dim result = p.BackspaceAt(2) ' caret at end, in pending
        result.Text.Should().Be("か")
        result.Caret.Should().Be(1)
    End Sub

    <Test>
    Public Sub Backspace_AfterSwitchScript_RemovesConvertedKana()
        Dim p = New KanaInputProcessor()
        p.AppendText("ka") ' か
        p.SwitchScript(KanaScript.Katakana) ' カ
        p.Backspace().Should().Be("")
    End Sub

    <Test>
    Public Sub DeleteRange_RemovesSelection()
        Dim p = New KanaInputProcessor()
        p.AppendText("ta")
        p.AppendText("be")
        p.AppendText("ru") ' たべる
        Dim result = p.DeleteRange(0, 1) ' delete た
        result.Text.Should().Be("べる")
        result.Caret.Should().Be(0)
    End Sub

    <Test>
    Public Sub DeleteRange_KeepsTrailingRomajiPending()
        Dim p = New KanaInputProcessor()
        p.AppendText("ka") ' か
        p.AppendText("t")  ' かt
        Dim result = p.DeleteRange(0, 1) ' delete か, leaving "t"
        result.Text.Should().Be("t")
        p.AppendText("a").Should().Be("た") ' t+a -> た
    End Sub

    <Test>
    Public Sub SetText_Kana_PassesThrough()
        Dim p = New KanaInputProcessor()
        p.SetText("たべる").Should().Be("たべる")
    End Sub

    <Test>
    Public Sub SetText_Romaji_LeftAsIs()
        Dim p = New KanaInputProcessor()
        p.SetText("taberu").Should().Be("taberu")
    End Sub

    <TestCase("たべる", 1, "ka", "たかべる", 2)>
    <TestCase("たべる", 0, "ka", "かたべる", 1)>
    <TestCase("か", 1, "x", "かx", 2)>
    Public Sub InsertTextAt_InsertsAtCaret_ConvertsPossible(initialText as String, insertLocation as Integer,
                                                            insertText as String, expectedResult as String,
                                                            expectedCaret as Integer)
        Dim p = New KanaInputProcessor()
        p.SetText(initialText)
        Dim result = p.InsertTextAt(insertLocation, insertText)
        result.Text.Should().Be(expectedResult)
        result.Caret.Should().Be(expectedCaret)
    End Sub

    <Test>
    Public Sub Script_Default_IsHiragana()
        Dim p = New KanaInputProcessor()
        p.Script.Should().Be(KanaScript.Hiragana)
        p.AppendText("ka").Should().Be("か")
    End Sub

    <Test>
    Public Sub SwitchScript_ConvertsCommittedKana_KeepsPendingRomaji()
        Dim p = New KanaInputProcessor()
        p.AppendText("kata") ' かた
        p.AppendText("t")    ' pending "t": かたt
        p.SwitchScript(KanaScript.Katakana).Should().Be("カタt")
        p.Script.Should().Be(KanaScript.Katakana)
        p.AppendText("a").Should().Be("カタタ") ' pending t+a -> タ
    End Sub

    <Test>
    Public Sub SwitchScript_BackToHiragana_ConvertsBack()
        Dim p = New KanaInputProcessor()
        p.Script = KanaScript.Katakana
        p.AppendText("ka").Should().Be("カ")
        p.SwitchScript(KanaScript.Hiragana).Should().Be("か")
    End Sub

    <Test>
    Public Sub SwitchScript_LeavesNonKanaUntouched()
        Dim p = New KanaInputProcessor()
        p.SetText("たべるab食")
        p.SwitchScript(KanaScript.Katakana).Should().Be("タベルab食")
    End Sub

End Class
