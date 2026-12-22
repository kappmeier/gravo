Imports AwesomeAssertions
Imports Gravo
Imports NUnit.Framework

<TestFixture>
Public Class KanaRomajiTests

    <TestCase("ka", "か")>
    <TestCase("ki", "き")>
    <TestCase("ku", "く")>
    <TestCase("ke", "け")>
    <TestCase("ko", "こ")>
    <TestCase("sa", "さ")>
    <TestCase("shi", "し")>
    <TestCase("su", "す")>
    <TestCase("se", "せ")>
    <TestCase("so", "そ")>
    <TestCase("ta", "た")>
    <TestCase("chi", "ち")>
    <TestCase("tsu", "つ")>
    <TestCase("te", "て")>
    <TestCase("to", "と")>
    <TestCase("na", "な")>
    <TestCase("ni", "に")>
    <TestCase("nu", "ぬ")>
    <TestCase("ne", "ね")>
    <TestCase("no", "の")>
    <TestCase("ha", "は")>
    <TestCase("hi", "ひ")>
    <TestCase("fu", "ふ")>
    <TestCase("he", "へ")>
    <TestCase("ho", "ほ")>
    <TestCase("ma", "ま")>
    <TestCase("mi", "み")>
    <TestCase("mu", "む")>
    <TestCase("me", "め")>
    <TestCase("mo", "も")>
    <TestCase("ya", "や")>
    <TestCase("yu", "ゆ")>
    <TestCase("yo", "よ")>
    <TestCase("ra", "ら")>
    <TestCase("ri", "り")>
    <TestCase("ru", "る")>
    <TestCase("re", "れ")>
    <TestCase("ro", "ろ")>
    <TestCase("wa", "わ")>
    <TestCase("wo", "を")>
    <TestCase("n", "ん")>
    <TestCase("kya", "きゃ")>
    <TestCase("kyu", "きゅ")>
    <TestCase("kyo", "きょ")>
    <TestCase("sha", "しゃ")>
    <TestCase("shu", "しゅ")>
    <TestCase("sho", "しょ")>
    <TestCase("cha", "ちゃ")>
    <TestCase("chu", "ちゅ")>
    <TestCase("cho", "ちょ")>
    <TestCase("nya", "にゃ")>
    <TestCase("nyu", "にゅ")>
    <TestCase("nyo", "にょ")>
    <TestCase("hya", "ひゃ")>
    <TestCase("hyu", "ひゅ")>
    <TestCase("hyo", "ひょ")>
    <TestCase("mya", "みゃ")>
    <TestCase("rya", "りゃ")>
    <TestCase("gya", "ぎゃ")>
    <TestCase("ja", "じゃ")>
    <TestCase("ju", "じゅ")>
    <TestCase("jo", "じょ")>
    <TestCase("bya", "びゃ")>
    <TestCase("pya", "ぴゃ")>
    <TestCase("ji", "じ")>
    <TestCase("di", "ぢ")>
    <TestCase("zu", "ず")>
    <TestCase("da", "だ")>
    <TestCase("ji", "じ")>
    Public Sub RomajiToKana_SingleSyllable_ReturnsKana(romaji As String, expected As String)
        Dim result = KanaRomaji.RomajiToKana(romaji)
        result.Kana.Should().Be(expected)
        result.Remaining.Should().Be("")
    End Sub

    ''' <summary>
    ''' A doubled consonant becomes a sokuon, also before "tsu": gattsuri -> がっつり.
    ''' A potential wrong conversion would yield っす instead of っつ.
    ''' </summary>
    <Test>
    <TestCase("kitte", "きって")>
    <TestCase("gattsuri", "がっつり")>
    Public Sub RomajiToKana_SokuonDoubling_ReturnsCorrect(romaji As String, expected As String)
        Dim result = KanaRomaji.RomajiToKana(romaji)
        result.Kana.Should().Be(expected)
        result.Remaining.Should().Be("")
    End Sub

    ''' <summary>
    ''' "ts" is the onset of "tsu" (つ) and not a sokuon (a doubled consonant). In IME mode it must stay pending
    ''' instead of committing a sokuon っ, otherwise typing "tsu" letter by letter yields "っす".
    ''' </summary>
    <Test>
    <TestCase("ts", "", "ts")>
    <TestCase("tsu", "つ", "")>
    <TestCase("tt", "っ", "t")>
    Public Sub RomajiToKana_ImeMode_TsOnset(romaji As String, expectedKana As String, expectedRemaining As String)
        Dim result = KanaRomaji.RomajiToKana(romaji, KanaRomaji.RomajiMode.Ime)
        result.Kana.Should().Be(expectedKana)
        result.Remaining.Should().Be(expectedRemaining)
    End Sub

    ''' <summary>
    ''' Cases with the hatsuon mora ん in standard mode.
    ''' </summary>
    ''' <remark>
    ''' In standard mode all occurrences of "n" should be converted and none should be left pending.
    ''' - A single "n" = yes -> ん
    ''' - Double "nn" = um -> んん
    ''' - Double "n" when followed by a な行 digraph: "shinnen" = new year -> しんねん
    ''' - Followed by a vowel, "n" should form a な行 digraph: "kani" = crab -> かに
    ''' - Followed by an "y", "n" should be converted to a な行 digraph "nya" = meow -> にゃ
    ''' - Followed by an "y" but "n" plus apostrophe should be converted to ん: "hon'ya" = bookstore -> ほんや
    ''' - Multiple "n", e.g. a sound effect or interjection "unn" = hmmm -> うんん
    ''' - Initial "n" in Okinawa dialect: "nma" = horse -> んま
    ''' </remark>
    <TestCase("n", "ん")>
    <TestCase("nn", "んん")>
    <TestCase("shinnen", "しんねん")>
    <TestCase("kani", "かに")>
    <TestCase("nya", "にゃ")>
    <TestCase("hon'ya", "ほんや")>
    <TestCase("unn", "うんん")>
    <TestCase("nma", "んま")>
    Public Sub RomajiToKana_HatsuonStandardMode_AllConverted(romaji As String, expected As String)
        Dim result = KanaRomaji.RomajiToKana(romaji)
        result.Kana.Should().Be(expected)
        result.Remaining.Should().Be("")
    End Sub

    ''' <summary>
    ''' Cases with the hatsuon mora ん in UMI/IME mode.
    ''' </summary>
    ''' <remark>
    ''' In live or IME mode, a trailing "n" can remain pending:
    ''' - "kon" = こ + pending "n" (can be extended, e.g. to "nn" or "な行 digraph")
    ''' - "nn" = ん (mode to insert a single ん in IME mode)
    ''' - "ny" = pending "ny" (can be extended to "nya"/"にゃ")
    ''' </remark>
    <TestCase("kon", "こ", "n")>
    <TestCase("nn", "ん", "")>
    <TestCase("ny", "", "ny")>
    Public Sub RomajiToKana_HatsuonIMEMode_ConvertedWithTrailing(romaji As String, expected As String, trailing as String)
        Dim result = KanaRomaji.RomajiToKana(romaji, KanaRomaji.RomajiMode.Ime)
        result.Kana.Should().Be(expected)
        result.Remaining.Should().Be(trailing)
    End Sub

    ''' <summary>
    ''' Cases with double vowels.
    ''' </summary>
    ''' <remark>
    ''' Double e are converted correctly:
    ''' - A true double vowel: "ee" = yes -> ええ
    ''' - A long vowel connected with syllable: "keeki" = cake -> けえき
    ''' - A long vowel indicated by a macron: "kēki" = cake -> けえき
    ''' </remark>
    <TestCase("ee", "ええ")>
    <TestCase("keeki", "けえき")>
    <TestCase("kēki", "けえき")>
    Public Sub RomajiToKana_DoubleVowels_AllConverted(romaji As String, expected As String)
        Dim result = KanaRomaji.RomajiToKana(romaji)
        result.Kana.Should().Be(expected)
        result.Remaining.Should().Be("")
    End Sub

    <Test>
    Public Sub RomajiToKana_DiacriticDakuten_ReturnsCorrect()
        Dim result = KanaRomaji.RomajiToKana("taberu")
        result.Kana.Should().Be("たべる")
        result.Remaining.Should().Be("")
    End Sub

    <TestCase("k", "", "k")>
    <TestCase("uso!", "うそ", "!")>
    <TestCase("nani?", "なに", "?")>
    Public Sub RomajiToKana_PartialInput_ReturnsRest(romaji As String, expected As String, trailing as String)
        Dim result = KanaRomaji.RomajiToKana(romaji)
        result.Kana.Should().Be(expected)
        result.Remaining.Should().Be(trailing)
    End Sub

    <Test>
    Public Sub RomajiToKana_Empty_ReturnsEmpty()
        Dim result = KanaRomaji.RomajiToKana("")
        result.Kana.Should().Be("")
        result.Remaining.Should().Be("")
    End Sub

    <TestCase("きゃ", "kya")>
    <TestCase("しゅ", "shu")>
    <TestCase("ちゃ", "cha")>
    <TestCase("じょ", "jo")>
    <TestCase("ぴゅ", "pyu")>
    Public Sub KanaToRomaji_Digraph_ReturnsCorrect(kana As String, expected As String)
        KanaRomaji.KanaToRomaji(kana).Should().Be(expected)
    End Sub

    <Test>
    Public Sub KanaToRomaji_NonDigraphSmallKana_PassesThrough()
        KanaRomaji.KanaToRomaji("つゃ").Should().Be("tsuゃ")
        KanaRomaji.KanaToRomaji("かぁ").Should().Be("kaぁ")
    End Sub

    <Test>
    Public Sub KanaToRomaji_KatakanaLongVowel_ReturnsCorrect()
        KanaRomaji.KanaToRomaji("ケーキ").Should().Be("keeki")
    End Sub

    <Test>
    Public Sub KanaToRomaji_HiraganaDiacriticDakuten_ReturnsCorrect()
        KanaRomaji.KanaToRomaji("たべる").Should().Be("taberu")
    End Sub

    <Test>
    Public Sub KanaToRomaji_DoubleN_ReturnsCorrect()
        KanaRomaji.KanaToRomaji("しんねん").Should().Be("shinnen")
    End Sub

    <Test>
    Public Sub CanonicalForm_Katakana_Equals_Romaji()
        KanaRomaji.CanonicalForm("ケーキ").Should().Be(KanaRomaji.CanonicalForm("keeki"))
    End Sub

    <Test>
    Public Sub CanonicalForm_HiraganaLongVowel_Equals_Romaji()
        KanaRomaji.CanonicalForm("けえき").Should().Be(KanaRomaji.CanonicalForm("keeki"))
    End Sub

    <Test>
    Public Sub CanonicalForm_DiacriticDakuten_ReturnsCorrect()
        KanaRomaji.CanonicalForm("たべる").Should().Be("taberu")
    End Sub

    <Test>
    Public Sub CanonicalForm_KatakanaWord_Equals_HiraganaWord()
        KanaRomaji.CanonicalForm("カタカナ").Should().Be(KanaRomaji.CanonicalForm("かたかな"))
    End Sub

    <Test>
    Public Sub CanonicalForm_DashInput_Equals_KatakanaLongVowel()
        KanaRomaji.CanonicalForm("ke-ki").Should().Be("keeki")
        KanaRomaji.CanonicalForm("ke-ki").Should().Be(KanaRomaji.CanonicalForm("ケーキ"))
        KanaRomaji.CanonicalForm("ke-ki").Should().Be(KanaRomaji.CanonicalForm("keeki"))
    End Sub

    <Test>
    Public Sub CanonicalForm_Empty_ReturnsEmpty()
        KanaRomaji.CanonicalForm("").Should().Be("")
    End Sub

    <Test>
    Public Sub CanonicalForm_MixedCaseRomaji_Lowercased()
        KanaRomaji.CanonicalForm("KaTaKaNa").Should().Be("katakana")
    End Sub

    <Test>
    Public Sub CanonicalForm_NonKanaNonRomaji_PassedThroughLowercased()
        KanaRomaji.CanonicalForm("123").Should().Be("123")
    End Sub

    <TestCase("uso!", "uso", "!")>
    <TestCase("nani?garbage", "nani", "?garbage")>
    Public Sub CanonicalForm_PartialRomaji_KeepsRemainder(romaji As String, expected As String, trailing As String)
        KanaRomaji.CanonicalForm(romaji).Should().Be(expected & trailing)
    End Sub

    <TestCase("ka", "カ")>
    <TestCase("kya", "キャ")>
    <TestCase("kitte", "キッテ")>
    <TestCase("keeki", "ケエキ")>
    <TestCase("taberu", "タベル")>
    <TestCase("konpyuta", "コンピュタ")>
    Public Sub RomajiToKana_KatakanaScript_ReturnsKatakana(romaji As String, expected As String)
        Dim result = KanaRomaji.RomajiToKana(romaji, KanaRomaji.RomajiMode.Standard, KanaScript.Katakana)
        result.Kana.Should().Be(expected)
        result.Remaining.Should().Be("")
    End Sub

    <TestCase("kon", "コ", "n")>
    <TestCase("nn", "ン", "")>
    Public Sub RomajiToKana_KatakanaScriptIme_PendingStaysRomaji(romaji As String, expected As String, trailing As String)
        Dim result = KanaRomaji.RomajiToKana(romaji, KanaRomaji.RomajiMode.Ime, KanaScript.Katakana)
        result.Kana.Should().Be(expected)
        result.Remaining.Should().Be(trailing)
    End Sub

    <Test>
    Public Sub RomajiToKana_DefaultScript_IsHiragana()
        KanaRomaji.RomajiToKana("ka").Kana.Should().Be("か")
        KanaRomaji.RomajiToKana("ka", KanaRomaji.RomajiMode.Ime).Kana.Should().Be("か")
    End Sub


    <Test>
    Public Sub RomajiToKana_Dash_ReturnsChoonpu()
        Dim result = KanaRomaji.RomajiToKana("-")
        result.Kana.Should().Be("ー")
        result.Remaining.Should().Be("")
    End Sub

    <Test>
    Public Sub RomajiToKana_DashBetweenSyllables_ReturnsChoonpu()
        Dim result = KanaRomaji.RomajiToKana("ke-ki")
        result.Kana.Should().Be("けーき")
        result.Remaining.Should().Be("")
    End Sub

    <Test>
    Public Sub RomajiToKana_Dash_KatakanaScript_ReturnsChoonpu()
        Dim result = KanaRomaji.RomajiToKana("ke-ki", KanaRomaji.RomajiMode.Standard, KanaScript.Katakana)
        result.Kana.Should().Be("ケーキ")
        result.Remaining.Should().Be("")
    End Sub

    <Test>
    Public Sub RomajiToKana_Dash_IMEMode_ConvertsAfterSyllable()
        Dim result = KanaRomaji.RomajiToKana("ko-", KanaRomaji.RomajiMode.Ime)
        result.Kana.Should().Be("こー")
        result.Remaining.Should().Be("")
    End Sub

    <Test>
    Public Sub RomajiToKana_DashInsideUnconvertiblePending_StaysPending()
        Dim result = KanaRomaji.RomajiToKana("k-", KanaRomaji.RomajiMode.Ime)
        result.Kana.Should().Be("")
        result.Remaining.Should().Be("k-")
    End Sub

    <Test>
    Public Sub RomajiToKana_Dash_DoesNotTriggerSokuon()
        Dim doubled = KanaRomaji.RomajiToKana("tta")
        doubled.Kana.Should().Be("った")
        Dim withDash = KanaRomaji.RomajiToKana("t-a")
        withDash.Kana.Should().Be("")
        withDash.Remaining.Should().Be("t-a")
    End Sub

    <Test>
    Public Sub KanaToRomaji_ChoonpuInHiragana_RepeatsPreviousVowel()
        KanaRomaji.KanaToRomaji("けーき").Should().Be("keeki")
    End Sub
End Class
