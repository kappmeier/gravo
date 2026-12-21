Imports System.Text

''' <summary>
''' Modified Hepburn kana/romaji converter. Converts romaji to hiragana and kana to romaji, with canonical forms
''' for comparison.
''' </summary>
Public Module KanaRomaji

    Private ReadOnly Syllables As New Dictionary(Of String, String)(StringComparer.Ordinal) From {
        {"a", "あ"}, {"i", "い"}, {"u", "う"}, {"e", "え"}, {"o", "お"},
        {"ka", "か"}, {"ki", "き"}, {"ku", "く"}, {"ke", "け"}, {"ko", "こ"},
        {"sa", "さ"}, {"shi", "し"}, {"su", "す"}, {"se", "せ"}, {"so", "そ"},
        {"ta", "た"}, {"chi", "ち"}, {"tsu", "つ"}, {"te", "て"}, {"to", "と"},
        {"na", "な"}, {"ni", "に"}, {"nu", "ぬ"}, {"ne", "ね"}, {"no", "の"},
        {"ha", "は"}, {"hi", "ひ"}, {"fu", "ふ"}, {"he", "へ"}, {"ho", "ほ"},
        {"ma", "ま"}, {"mi", "み"}, {"mu", "む"}, {"me", "め"}, {"mo", "も"},
        {"ya", "や"}, {"yu", "ゆ"}, {"yo", "よ"},
        {"ra", "ら"}, {"ri", "り"}, {"ru", "る"}, {"re", "れ"}, {"ro", "ろ"},
        {"wa", "わ"}, {"wi", "ゐ"}, {"we", "ゑ"}, {"wo", "を"},
        {"ga", "が"}, {"gi", "ぎ"}, {"gu", "ぐ"}, {"ge", "げ"}, {"go", "ご"},
        {"za", "ざ"}, {"ji", "じ"}, {"zu", "ず"}, {"ze", "ぜ"}, {"zo", "ぞ"},
        {"da", "だ"}, {"di", "ぢ"}, {"du", "づ"}, {"de", "で"}, {"do", "ど"},
        {"ba", "ば"}, {"bi", "び"}, {"bu", "ぶ"}, {"be", "べ"}, {"bo", "ぼ"},
        {"pa", "ぱ"}, {"pi", "ぴ"}, {"pu", "ぷ"}, {"pe", "ぺ"}, {"po", "ぽ"},
        {"kya", "きゃ"}, {"kyu", "きゅ"}, {"kyo", "きょ"},
        {"sha", "しゃ"}, {"shu", "しゅ"}, {"sho", "しょ"},
        {"cha", "ちゃ"}, {"chu", "ちゅ"}, {"cho", "ちょ"},
        {"nya", "にゃ"}, {"nyu", "にゅ"}, {"nyo", "にょ"},
        {"hya", "ひゃ"}, {"hyu", "ひゅ"}, {"hyo", "ひょ"},
        {"mya", "みゃ"}, {"myu", "みゅ"}, {"myo", "みょ"},
        {"rya", "りゃ"}, {"ryu", "りゅ"}, {"ryo", "りょ"},
        {"gya", "ぎゃ"}, {"gyu", "ぎゅ"}, {"gyo", "ぎょ"},
        {"ja", "じゃ"}, {"ju", "じゅ"}, {"jo", "じょ"},
        {"bya", "びゃ"}, {"byu", "びゅ"}, {"byo", "びょ"},
        {"pya", "ぴゃ"}, {"pyu", "ぴゅ"}, {"pyo", "ぴょ"},
        {"n", "ん"},
        {"-", "ー"} ' chōonpu (long-vowel mark), mainly used in katakana, but can appear in hiragana as well
    }

    Private ReadOnly KanaToRomajiMap As New Dictionary(Of String, String)(StringComparer.Ordinal)

    ''' <summary>
    ''' Two-character onsets of all syllables (e.g. "ts" from "tsu", "sh" from "shi"). A consonant
    ''' pair that starts a syllable is no sokuon (doubled consonant) and must stay pending.
    ''' </summary>
    Private ReadOnly SyllableOnsets As New HashSet(Of String)(StringComparer.Ordinal)

    Private ReadOnly LongVowelMap As New Dictionary(Of String, String)(StringComparer.Ordinal) From {
        {"ā", "aa"}, {"ī", "ii"}, {"ū", "uu"}, {"ē", "ee"}, {"ō", "oo"}
    }

    '''<summary>The longest romaji syllable, used as the greedy match limit. Syllables already maps "n" -> ん.</summary>
    Private ReadOnly MaxSyllableLength As Integer = Syllables.Keys.Max(Function(k) k.Length)

    Sub New()
        For Each kv In Syllables
            KanaToRomajiMap(kv.Value) = kv.Key
            If kv.Key.Length >= 2 Then SyllableOnsets.Add(kv.Key.Substring(0, 2))
        Next
    End Sub

    ''' <summary>
    ''' Conversion mode for <see cref="RomajiToKana"/>.
    ''' </summary>
    Public Enum RomajiMode
        ''' <summary>
        ''' Standard modified Hepburn for complete words. "n" becomes ん except before a vowel or "y"
        ''' (な行), and "n'" explicitly marks ん before a consonant, e.g. ほんや = hon'ya.
        ''' </summary>
        Standard
        ''' <summary>
        ''' IME mode for live typing. A trailing single "n" stays pending (may become na/ni/nu/ne/no/nya),
        ''' "nn" consumes both as one ん.
        ''' </summary>
        Ime
    End Enum

    ''' <summary>
    ''' Converts romaji to kana using greedy longest match over a modified Hepburn table.
    ''' In <see cref="RomajiMode.Standard"/> a trailing "n" becomes ん; "n'" forces ん before a consonant.
    ''' In <see cref="RomajiMode.Ime"/> a trailing "n" stays pending. Returns the converted kana and any
    ''' remaining unconvertible input. The output script is hiragana by default and katakana when
    ''' <paramref name="script"/> is <see cref="KanaScript.Katakana"/>. Any remaining input is not converted.
    ''' </summary>
    Public Function RomajiToKana(romaji As String, Optional mode As RomajiMode = RomajiMode.Standard,
                                  Optional script As KanaScript = KanaScript.Hiragana) _
        As (Kana As String, Remaining As String)
        If String.IsNullOrEmpty(romaji) Then Return ("", "")

        Dim input = romaji.ToLowerInvariant()
        input = ExpandMacrons(input)

        Dim result = New StringBuilder()
        Dim pos = 0
        While pos < input.Length
            Dim consumed = ConsumeSyllableAt(input, pos, result, mode)
            If consumed = 0 Then Return (ApplyScript(result.ToString(), script), input.Substring(pos))
            pos += consumed
        End While
        Return (ApplyScript(result.ToString(), script), "")
    End Function

    ''' <summary>
    ''' Converts hiragana output to the requested script. Matching itself always uses the hiragana table.
    ''' </summary>
    Private Function ApplyScript(kana As String, script As KanaScript) As String
        If script = KanaScript.Katakana Then Return KanaText.ToKatakana(kana)
        Return kana
    End Function

    ''' <summary>
    ''' Expands macrons in the input string to their long vowel equivalents.
    ''' </summary>
    Private Function ExpandMacrons(input As String) As String
        Dim sb = New StringBuilder(input.Length)
        For Each c In input
            Dim longForm As String = Nothing
            If LongVowelMap.TryGetValue(c.ToString(), longForm) Then sb.Append(longForm) Else sb.Append(c)
        Next
        Return sb.ToString()
    End Function

    Private Function ConsumeSyllableAt(input As String, pos As Integer, result As StringBuilder,
                                      mode As RomajiMode) As Integer
        Dim maxLen = Math.Min(MaxSyllableLength, input.Length - pos)
        For len As Integer = maxLen To 1 Step -1
            Dim consumed = TryMatchAt(input, pos, len, result, mode)
            If consumed > 0 Then Return consumed
        Next
        Return 0
    End Function

    Private Function TryMatchAt(input As String, pos As Integer, len As Integer,
                                result As StringBuilder, mode As RomajiMode) As Integer
        Dim slice = input.Substring(pos, len)

        Dim consumed = TryMatchSokuon(input, pos, len, slice, result)
        If consumed.HasValue Then Return consumed.Value

        consumed = TryMatchN(input, pos, len, slice, result, mode)
        If consumed.HasValue Then Return consumed.Value

        consumed = TryMatchSyllable(slice, len, result)
        If consumed.HasValue Then Return consumed.Value

        Return 0
    End Function

    ''' <summary>
    ''' Tries to match a sokuon (small っ) at the current position.
    ''' </summary>
    ''' <remarks>
    ''' This matches a doubled consonant, e.g. "tt" in kitte -> きって.
    ''' A consonant pair that is the onset of a syllable, e.g. "ts" in "tsu" (つ) is no sokuon. In this case, it falls
    ''' through and nothing is returned. The pair stays pending until the syllable is complete.
    ''' </remarks>
    Private Function TryMatchSokuon(input As String, pos As Integer, len As Integer,
                                   slice As String, result As StringBuilder) As Integer?
        Const SokuonConsonants = "kstcpgbdz"
        If len <> 1 OrElse pos + 1 >= input.Length Then Return Nothing
        If Not SokuonConsonants.Contains(slice) Then Return Nothing
        Dim nextChar = input.Substring(pos + 1, 1)
        If Not SokuonConsonants.Contains(nextChar) Then Return Nothing
        If SyllableOnsets.Contains(slice & nextChar) Then Return Nothing
        result.Append("っ"c)
        Return 1
    End Function

    ''' <summary>
    ''' Tries n-rule in modified Hepburn.
    ''' <para>
    '''  Longer matches (na, nya, ...) are tried first by the caller, so at len=1 "n"
    ''' only fires when no な行 digraph (n-hiragana) follows.
    ''' </para>
    ''' </summary>
    ''' <remarks>
    ''' The Syllables table maps "n" -> ん as the default. The following cases intercept before the table lookup:
    ''' - "n'"                  -> forced ん (modified Hepburn, e.g. hon'ya = ほんや)
    ''' - IME "nn"              -> one ん consuming both n's
    ''' - IME trailing "n"/"ny" -> pending (な行 may follow)
    ''' Standard mode needs no "n" interception: each "n" falls through to the table as ん
    ''' (unn -> うんん, shinnen -> しんねん, nma -> んま).
    ''' </remarks>
    ''' <param name="input">The input romaji string.</param>
    ''' <param name="pos">The current position in the input string.</param>
    ''' <param name="len">The length of the slice to match.</param>
    ''' <param name="slice">The substring of the input to match.</param>
    ''' <param name="result">The StringBuilder to append the matched kana to.</param>
    ''' <param name="mode">The romaji mode (Standard or IME).</param>
    ''' <returns>The number of consumed characters, 0 for pending, or Nothing to fall through to the table.</returns>
    Private Function TryMatchN(input As String, pos As Integer, len As Integer,
                              slice As String, result As StringBuilder, mode As RomajiMode) As Integer?
        If len = 2 AndAlso slice = "n'" Then
            result.Append("ん"c)
            Return 2
        End If
        If len <> 1 OrElse slice <> "n" OrElse mode <> RomajiMode.Ime Then Return Nothing

        ' A lone "n" can still start a な行 syllable (na/ni/nu/ne/no/nya), so in IME mode it stays pending
        ' instead of committing ん. "nn" has no な行 reading, so both n's commit as one ん. Doubled
        ' consonants (kitte -> きって) are handled earlier as っ by TryMatchSokuon.
        Dim nextIdx = pos + 1
        If nextIdx < input.Length AndAlso input.Substring(nextIdx, 1) = "n" Then
            result.Append("ん"c)
            Return 2
        End If
        If nextIdx = input.Length OrElse input.Substring(nextIdx, 1) = "y" Then
            Return 0 ' trailing n / n before y: keep pending, a な行 syllable may follow
        End If
        Return Nothing ' no special case: fall through to Syllables table ("n" -> ん)
    End Function

    Private Function TryMatchSyllable(slice As String, len As Integer, result As StringBuilder) As Integer?
        Dim kana As String = Nothing
        If Not Syllables.TryGetValue(slice, kana) Then Return Nothing
        result.Append(kana)
        Return len
    End Function

    ''' <summary>
    ''' Converts kana to Hepburn romaji. Normalizes katakana to hiragana and expands the long-vowel mark to repeat the
    '''  previous vowel.
    ''' </summary>
    Public Function KanaToRomaji(kana As String) As String
        If String.IsNullOrEmpty(kana) Then Return ""

        Dim normalized = KanaText.ToHiragana(kana)
        Dim result = New StringBuilder()
        Dim i = 0
        Dim lastVowel = ""
        While i < normalized.Length
            Dim c = normalized.Substring(i, 1)
            ' Long-vowel mark
            If c = "ー" Then
                If lastVowel <> "" Then result.Append(lastVowel)
                i += 1
                Continue While
            End If
            ' Try two-char digraph match
            If i + 1 < normalized.Length Then
                Dim pair = normalized.Substring(i, 2)
                Dim pairRomaji = KanaPairToRomaji(pair)
                If pairRomaji IsNot Nothing Then
                    result.Append(pairRomaji)
                    lastVowel = ExtractVowel(pairRomaji)
                    i += 2
                    Continue While
                End If
            End If
            ' Single char
            Dim romaji As String = Nothing
            If KanaToRomajiMap.TryGetValue(c, romaji) Then
                result.Append(romaji)
                lastVowel = ExtractVowel(romaji)
            Else
                result.Append(c)
            End If
            i += 1
        End While
        Return result.ToString()
    End Function

    ''' <summary>
    ''' Returns a canonical lowercase form. Converts kana to romaji and round-trips romaji through kana so all variants
    ''' compare equal.
    ''' <remarks>
    ''' Unconvertible remainder at the end is kept. Thus partial input never compares equal to a shorter target.
    ''' </remarks>
    ''' </summary>
    Public Function CanonicalForm(text As String) As String
        If String.IsNullOrEmpty(text) Then Return ""
        If KanaText.ContainsKana(text) Then
            Return KanaToRomaji(text).ToLowerInvariant()
        End If
        Dim converted = RomajiToKana(text)
        Return (KanaToRomaji(converted.Kana) & converted.Remaining).ToLowerInvariant()
    End Function

    ''' <summary>
    ''' Converts a two-char digraph (e.g. きゃ) to romaji by deriving it from the first char's syllable:
    ''' a kana whose romaji ends in "i" plus a small ゃ/ゅ/ょ becomes "y" plus the small kana's vowel.
    ''' </summary>
    Private Function KanaPairToRomaji(pair As String) As String
        If pair.Length <> 2 Then Return Nothing
        Dim second = pair.Substring(1, 1)
        Dim smallVowel As String = Nothing
        Select Case second
            Case "ゃ" : smallVowel = "a"
            Case "ゅ" : smallVowel = "u"
            Case "ょ" : smallVowel = "o"
            Case Else : Return Nothing
        End Select

        Dim firstRomaji As String = Nothing
        If Not KanaToRomajiMap.TryGetValue(pair.Substring(0, 1), firstRomaji) Then Return Nothing

        ' Hepburn exceptions: the ち/し/じ families drop the "i" without "y" (ちゃ = cha, しゅ = shu, じょ = jo)
        Select Case firstRomaji
            Case "chi" : Return "ch" & smallVowel
            Case "shi" : Return "sh" & smallVowel
            Case "ji" : Return "j" & smallVowel
        End Select
        If Not firstRomaji.EndsWith("i", StringComparison.Ordinal) Then Return Nothing
        Return firstRomaji.Substring(0, firstRomaji.Length - 1) & "y" & smallVowel
    End Function

    Private Function ExtractVowel(romaji As String) As String
        If String.IsNullOrEmpty(romaji) Then Return ""
        Dim last = romaji.Substring(romaji.Length - 1, 1)
        If "aiueo".Contains(last) Then Return last
        Return ""
    End Function
End Module
