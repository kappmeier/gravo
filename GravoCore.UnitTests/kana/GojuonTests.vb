Imports AwesomeAssertions
Imports Gravo
Imports NUnit.Framework

<TestFixture>
Public Class GojuonTests

    Private Shared Function Sorted(ByVal words As String()) As List(Of String)
        Dim result = New List(Of String)(words)
        result.Sort(Gojuon.Instance)
        Return result
    End Function

    <Test>
    Public Sub Compare_OrdersGojuonRows()
        Sorted({"ん", "わたし", "らく", "やま", "まめ", "はな", "なす", "たこ", "さかな", "かき", "あい"}).Should() _
            .Equal({"あい", "かき", "さかな", "たこ", "なす", "はな", "まめ", "やま", "らく", "わたし", "ん"})
    End Sub

    <Test>
    Public Sub Compare_DakutenAfterBaseAndHandakutenLast()
        Sorted({"すずむ", "すすむ", "すずき", "すすぎ", "すすき", "すず", "すす"}).Should() _
            .Equal({"すす", "すず", "すすき", "すすぎ", "すずき", "すすむ", "すずむ"})
    End Sub

    <Test>
    Public Sub Compare_SokuonCountsAsLargeKanaInPass1()
        Sorted({"まとう", "まつば", "まったく", "まつ"}).Should() _
            .Equal({"まつ", "まったく", "まつば", "まとう"})
    End Sub

    <Test>
    Public Sub Compare_YoonSmallKanaAfterLargeCounterpart()
        Sorted({"きゆ", "きゃく", "きやく", "きゃ", "きや"}).Should() _
            .Equal({"きや", "きゃ", "きやく", "きゃく", "きゆ"})
    End Sub

    <Test>
    Public Sub Compare_DakutenSingleKanaBeforeLongerPlainWord()
        Sorted({"きゃ", "ぎ", "き"}).Should().Equal({"き", "ぎ", "きゃ"})
    End Sub

    <Test>
    Public Sub Compare_ChoonpuRepeatsPreviousVowel()
        Sorted({"ケー", "ケイ"}).Should().Equal({"ケイ", "ケー"})
        Sorted({"ケーキ", "けえき"}).Should().Equal({"けえき", "ケーキ"})
    End Sub

    <Test>
    Public Sub Compare_HiraganaBeforeKatakana()
        Sorted({"カタカナ", "かたかな"}).Should().Equal({"かたかな", "カタカナ"})
        Sorted({"が", "カ"}).Should().Equal({"カ", "が"})
    End Sub

    <Test>
    Public Sub Compare_UnknownCharactersSortAfterKana()
        Sorted({"食べる", "たべる"}).Should().Equal({"たべる", "食べる"})
        Sorted({"abc", "あ"}).Should().Equal({"あ", "abc"})
    End Sub

    <Test>
    Public Sub SortText_PrefersReadingOverWord()
        Gojuon.SortText("飲む", "のむ").Should().Be("のむ")
        Gojuon.SortText("の", "").Should().Be("の")
        Gojuon.SortText("abc", "  ").Should().Be("abc")
    End Sub

    <Test>
    Public Sub BaseKanaOf_MapsDakutenHandakutenSmallAndKatakanaToBaseKana()
        Gojuon.Kana.Should().HaveCount(46)
        Gojuon.BaseKanaOf("にほん").Should().Be("に")
        Gojuon.BaseKanaOf("の").Should().Be("の")
        Gojuon.BaseKanaOf("がくせい").Should().Be("か")
        Gojuon.BaseKanaOf("ぱぴぷ").Should().Be("は")
        Gojuon.BaseKanaOf("っさ").Should().Be("つ")
        Gojuon.BaseKanaOf("アメリカ").Should().Be("あ")
        Gojuon.BaseKanaOf("を").Should().Be("を")
        Gojuon.BaseKanaOf("食べる").Should().BeNull()
        Gojuon.BaseKanaOf("abc").Should().BeNull()
        Gojuon.BaseKanaOf("").Should().BeNull()
    End Sub
End Class
