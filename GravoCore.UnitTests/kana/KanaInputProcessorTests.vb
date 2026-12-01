Imports AwesomeAssertions
Imports Gravo
Imports NUnit.Framework

<TestFixture>
Public Class KanaInputProcessorTests

    <Test>
    Public Sub AppendText_SingleConsonant_StaysPending()
        Dim p = New KanaInputProcessor()
        p.AppendText("k").Should().Be("k")
    End Sub

    <Test>
    Public Sub AppendText_ConsonantPlusVowel_ConvertsToKana()
        Dim p = New KanaInputProcessor()
        p.AppendText("k")
        p.AppendText("a").Should().Be("か")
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
    Public Sub SetText_Kana_PassesThrough()
        Dim p = New KanaInputProcessor()
        p.SetText("たべる").Should().Be("たべる")
    End Sub

    <Test>
    Public Sub SetText_Romaji_LeftAsIs()
        Dim p = New KanaInputProcessor()
        p.SetText("taberu").Should().Be("taberu")
    End Sub

    <Test>
    Public Sub AppendText_MultipleSyllables_ConvertsAll()
        Dim p = New KanaInputProcessor()
        p.AppendText("ta")
        p.AppendText("be")
        p.AppendText("ru").Should().Be("たべる")
    End Sub
End Class
