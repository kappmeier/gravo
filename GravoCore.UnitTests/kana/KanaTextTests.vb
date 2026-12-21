Imports AwesomeAssertions
Imports Gravo
Imports NUnit.Framework

<TestFixture>
Public Class KanaTextTests

    <TestCase("あ"c, "ア"c)>
    <TestCase("か"c, "カ"c)>
    <TestCase("が"c, "ガ"c)>
    <TestCase("っ"c, "ッ"c)>
    <TestCase("ゃ"c, "ャ"c)>
    <TestCase("ん"c, "ン"c)>
    Public Sub ToKatakana_Char_ConvertsHiragana(hiragana As Char, expected As Char)
        KanaText.ToKatakana(hiragana).Should().Be(expected)
    End Sub

    <Test>
    Public Sub ToKatakana_Char_ProlongedSoundMark_Unchanged()
        KanaText.ToKatakana("ー"c).Should().Be("ー"c)
    End Sub

    <Test>
    <TestCase("a"c, "a"c)>
    <TestCase("ア"c, "ア"c)>
    <TestCase("食"c, "食"c)>
    Public Sub ToKatakana_Char_NonHiragana_Unchanged(input as Char, expected as Char)
        KanaText.ToKatakana(input).Should().Be(expected)
    End Sub

    <Test>
    Public Sub ToKatakana_String_ConvertsOnlyHiragana()
        KanaText.ToKatakana("かなカナーa食").Should().Be("カナカナーa食")
    End Sub

    <Test>
    Public Sub ToKatakana_String_Empty_ReturnsEmpty()
        KanaText.ToKatakana("").Should().Be("")
    End Sub

    <TestCase("カ"c, "か"c)>
    <TestCase("ッ"c, "っ"c)>
    Public Sub ToHiragana_Char_ConvertsKatakana(katakana As Char, expected As Char)
        KanaText.ToHiragana(katakana).Should().Be(expected)
    End Sub
End Class
