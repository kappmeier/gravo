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
        {"n", "ん"}
    }

    Private ReadOnly KanaToRomajiMap As New Dictionary(Of String, String)(StringComparer.Ordinal)

    Private ReadOnly SmallKana As New HashSet(Of String)(StringComparer.Ordinal) From {
        "ゃ", "ゅ", "ょ", "ぁ", "ぃ", "ぅ", "ぇ", "ぉ", "ゎ", "っ"
    }

    Private ReadOnly LongVowelMap As New Dictionary(Of String, String)(StringComparer.Ordinal) From {
        {"ā", "aa"}, {"ī", "ii"}, {"ū", "uu"}, {"ē", "ee"}, {"ō", "oo"}
    }

    Sub New()
        For Each kv In Syllables
            KanaToRomajiMap(kv.Value) = kv.Key
        Next
        KanaToRomajiMap("ん") = "n"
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
    ''' Converts romaji to hiragana using greedy longest match over a modified Hepburn table.
    ''' In <see cref="RomajiMode.Standard"/> a trailing "n" becomes ん; "n'" forces ん before a consonant.
    ''' In <see cref="RomajiMode.Ime"/> a trailing "n" stays pending. Returns the converted kana and any
    ''' remaining unconvertible input.
    ''' </summary>
    Public Function RomajiToKana(romaji As String, Optional mode As RomajiMode = RomajiMode.Standard) _
        As (Kana As String, Remaining As String)
        If String.IsNullOrEmpty(romaji) Then Return ("", "")

        Dim input = romaji.ToLowerInvariant()
        input = ExpandMacrons(input)

        Dim result = New StringBuilder()
        Dim pos = 0
        While pos < input.Length
            Dim consumed = ConsumeSyllableAt(input, pos, result, mode)
            If consumed = 0 Then Return (result.ToString(), input.Substring(pos))
            pos += consumed
        End While
        Return (result.ToString(), "")
    End Function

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
        Dim maxLen = Math.Min(4, input.Length - pos)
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
    ''' </remarks>
    Private Function TryMatchSokuon(input As String, pos As Integer, len As Integer,
                                   slice As String, result As StringBuilder) As Integer?
        Const SokuonConsonants = "kstcpgbdz"
        If len <> 1 OrElse pos + 1 >= input.Length Then Return Nothing
        If Not SokuonConsonants.Contains(slice) Then Return Nothing
        If Not SokuonConsonants.Contains(input.Substring(pos + 1, 1)) Then Return Nothing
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

        Dim nextIdx = pos + 1
        If nextIdx < input.Length AndAlso input.Substring(nextIdx, 1) = "n" Then
            result.Append("ん"c)
            Return 2
        End If
        If nextIdx = input.Length OrElse input.Substring(nextIdx, 1) = "y" Then
            Return 0 ' IME: trailing n or n before y stays pending (な行 may follow)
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

        Dim normalized = NormalizeKatakanaToHiragana(kana)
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
        If ContainsKana(text) Then
            Return KanaToRomaji(text).ToLowerInvariant()
        End If
        Dim converted = RomajiToKana(text)
        Return (KanaToRomaji(converted.Kana) & converted.Remaining).ToLowerInvariant()
    End Function

    Private Function ContainsKana(text As String) As Boolean
        For Each c In text
            Dim code = AscW(c)
            If (code >= &H3040 AndAlso code <= &H309F) OrElse (code >= &H30A0 AndAlso code <= &H30FF) Then
                Return True
            End If
        Next
        Return False
    End Function

    Private Function NormalizeKatakanaToHiragana(text As String) As String
        Dim sb = New StringBuilder(text.Length)
        For Each c In text
            Dim code = AscW(c)
            ' U+30FC (prolonged sound mark ー) is shared between the scripts, keep it
            If code = &H30FC Then
                sb.Append(c)
            ElseIf code >= &H30A0 AndAlso code <= &H30FF Then
                sb.Append(ChrW(code - &H60))
            Else
                sb.Append(c)
            End If
        Next
        Return sb.ToString()
    End Function

    Private Function KanaPairToRomaji(pair As String) As String
        If pair.Length <> 2 Then Return Nothing
        Dim first = pair.Substring(0, 1)
        Dim second = pair.Substring(1, 1)
        If Not SmallKana.Contains(second) Then Return Nothing
        Dim firstRomaji As String = Nothing
        If Not KanaToRomajiMap.TryGetValue(first, firstRomaji) Then Return Nothing

        Dim key = first & second
        Select Case key
            Case "きゃ" : Return "kya"
            Case "きゅ" : Return "kyu"
            Case "きょ" : Return "kyo"
            Case "しゃ" : Return "sha"
            Case "しゅ" : Return "shu"
            Case "しょ" : Return "sho"
            Case "ちゃ" : Return "cha"
            Case "ちゅ" : Return "chu"
            Case "ちょ" : Return "cho"
            Case "にゃ" : Return "nya"
            Case "にゅ" : Return "nyu"
            Case "にょ" : Return "nyo"
            Case "ひゃ" : Return "hya"
            Case "ひゅ" : Return "hyu"
            Case "ひょ" : Return "hyo"
            Case "みゃ" : Return "mya"
            Case "みゅ" : Return "myu"
            Case "みょ" : Return "myo"
            Case "りゃ" : Return "rya"
            Case "りゅ" : Return "ryu"
            Case "りょ" : Return "ryo"
            Case "ぎゃ" : Return "gya"
            Case "ぎゅ" : Return "gyu"
            Case "ぎょ" : Return "gyo"
            Case "じゃ" : Return "ja"
            Case "じゅ" : Return "ju"
            Case "じょ" : Return "jo"
            Case "びゃ" : Return "bya"
            Case "びゅ" : Return "byu"
            Case "びょ" : Return "byo"
            Case "ぴゃ" : Return "pya"
            Case "ぴゅ" : Return "pyu"
            Case "ぴょ" : Return "pyo"
            Case Else : Return Nothing
        End Select
    End Function

    Private Function ExtractVowel(romaji As String) As String
        If String.IsNullOrEmpty(romaji) Then Return ""
        Dim last = romaji.Substring(romaji.Length - 1, 1)
        If "aiueo".Contains(last) Then Return last
        Return ""
    End Function
End Module
