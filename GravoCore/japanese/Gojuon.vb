''' <summary>
''' Gojūon (五十音) ordering for Japanese kana: the vowels あ, い, う, え, お first, then the consonant
''' rows か (k), さ (s), た (t), な (n), は (h), ま (m), や (y), ら (r), わ (w), and finally ん.
''' </summary>
''' <remarks>
''' <para>
''' For the same base kana the plain form comes first, then the dakuten (゛), and last the
''' handakuten (゜). Small kana (sokuon (っ), yōon (ゃ, ゅ, ょ) and the small vowels) sort right after
''' their large counterpart. The chōonpu (ー) repeats the previous vowel, so a katakana long vowel
''' sorts like the doubled hiragana vowel. Hiragana sorts before katakana with the same
''' pronunciation. Characters outside the kana tables (kanji, Latin letters) sort after all kana by
''' their code point.
''' </para>
''' </remarks>
Public Class Gojuon
    Implements IComparer(Of String)

    ''' <summary>The shared comparer instance.</summary>
    Public Shared ReadOnly Instance As New Gojuon()

    Private Const KatakanaOffset As Integer = &H60
    Private Const UnknownRow As Integer = 1000

    Private Shared ReadOnly BaseRows As String() =
        {"あいうえお", ' あ行 / vowels
         "かきくけこ", ' か行 / k-row
         "さしすせそ", ' さ行 / s-row
         "たちつてと", ' た行 / t-row
         "なにぬねの", ' な行 / n-row
         "はひふへほ", ' は行 / h-row
         "まみむめも", ' ま行 / m-row
         "やゆよ",   ' や行 / y-row
         "らりるれろ", ' ら行 / r-row
         "わを",    ' わ行 / w-row
         "ん"}     ' 撥音 / n

    Private Shared ReadOnly DakutenRows As String() =
        {"がぎぐげご", ' が行 / g-row
         "ざじずぜぞ", ' ざ行 / z-row
         "だぢづでど", ' だ行 / d-row
         "ばびぶべぼ"} ' ば行 / b-row

    Private Shared ReadOnly HandakutenRow As String = "ぱぴぷぺぽ"

    Private Shared ReadOnly SmallKana As Char() = {
        "ぁ"c, "ぃ"c, "ぅ"c, "ぇ"c, "ぉ"c, ' small vowels
        "ゃ"c, "ゅ"c, "ょ"c, ' yōon
        "っ"c} ' sokuon

    Private Shared ReadOnly SmallKanaBase As Char() = {"あ"c, "い"c, "う"c, "え"c, "お"c, "や"c, "ゆ"c, "よ"c, "つ"c}

    Private Shared ReadOnly KanaKeys As Dictionary(Of Char, Integer())

    ''' <summary>The 46 base kana of the gojūon table in sort order: あいうえお かきくけこ ... わを ん.</summary>
    Public Shared ReadOnly Kana As String()

    Shared Sub New()
        Kana = BaseRows.SelectMany(Function(row) row).Select(Function(c) c.ToString()).ToArray()
        KanaKeys = New Dictionary(Of Char, Integer())
        For row As Integer = 0 To BaseRows.Length - 1
            For col As Integer = 0 To BaseRows(row).Length - 1
                Dim hiragana = BaseRows(row)(col)
                KanaKeys(hiragana) = New Integer() {row, col, 0, 0, 0}
                KanaKeys(Katakana(hiragana)) = New Integer() {row, col, 0, 0, 1}
            Next
        Next
        Dim dakutenIndex As Integer = 0
        For Each row As Integer In New Integer() {1, 2, 3, 5}
            For col As Integer = 0 To BaseRows(row).Length - 1
                Dim dakuten = DakutenRows(dakutenIndex)(col)
                KanaKeys(dakuten) = New Integer() {row, col, 1, 0, 0}
                KanaKeys(Katakana(dakuten)) = New Integer() {row, col, 1, 0, 1}
            Next
            dakutenIndex += 1
        Next
        For col As Integer = 0 To BaseRows(5).Length - 1
            Dim handakuten = HandakutenRow(col)
            KanaKeys(handakuten) = New Integer() {5, col, 2, 0, 0}
            KanaKeys(Katakana(handakuten)) = New Integer() {5, col, 2, 0, 1}
        Next
        For i As Integer = 0 To SmallKana.Length - 1
            Dim baseKey = KanaKeys(SmallKanaBase(i))
            KanaKeys(SmallKana(i)) = New Integer() {baseKey(0), baseKey(1), 0, 1, 0}
            KanaKeys(Katakana(SmallKana(i))) = New Integer() {baseKey(0), baseKey(1), 0, 1, 1}
        Next
    End Sub

    ''' <summary>Checks whether a dictionary language uses the gojūon ordering.</summary>
    Public Shared Function IsJapaneseLanguage(ByVal language As String) As Boolean
        Return String.Equals(If(language, "").Trim(), "japanese", StringComparison.OrdinalIgnoreCase)
    End Function

    ''' <summary>Returns the sort key of a word: its kana reading when set, otherwise the word itself.</summary>
    Public Shared Function SortText(ByVal word As String, ByVal reading As String) As String
        Return If(String.IsNullOrWhiteSpace(reading), word, reading)
    End Function

    ''' <summary>Returns the index of the gojūon row the <paramref name="text"/> starts with.</summary>
    ''' <returns>The row index, or -1 when the text does not start with a kana.</returns>
    Public Shared Function RowOf(ByVal text As String) As Integer
        If String.IsNullOrEmpty(text) Then
            Return -1
        End If
        Dim key = KeyOf(text(0), Nothing)
        Return If(key(0) < UnknownRow, key(0), -1)
    End Function

    ''' <summary>Returns the base kana (one of the 46 gojūon table entries) the <paramref name="text"/> starts with.</summary>
    ''' <remarks>Dakuten, handakuten, small kana and katakana map to their base kana, so が belongs to か and ア to あ.</remarks>
    ''' <returns>The base kana, or <c>Nothing</c> when the text does not start with a kana.</returns>
    Public Shared Function BaseKanaOf(ByVal text As String) As String
        If String.IsNullOrEmpty(text) Then
            Return Nothing
        End If
        Dim key = KeyOf(text(0), Nothing)
        Return If(key(0) < UnknownRow, BaseRows(key(0))(key(1)).ToString(), Nothing)
    End Function

    Public Function Compare(ByVal x As String, ByVal y As String) As Integer Implements IComparer(Of String).Compare
        If ReferenceEquals(x, y) Then
            Return 0
        End If
        If x Is Nothing Then
            Return -1
        End If
        If y Is Nothing Then
            Return 1
        End If
        Dim previousX As Integer() = Nothing
        Dim previousY As Integer() = Nothing
        Dim length = Math.Min(x.Length, y.Length)
        For i As Integer = 0 To length - 1
            Dim keyX = KeyOf(x(i), previousX)
            Dim keyY = KeyOf(y(i), previousY)
            Dim result = CompareKeys(keyX, keyY)
            If result <> 0 Then
                Return result
            End If
            previousX = keyX
            previousY = keyY
        Next
        If x.Length <> y.Length Then
            Return If(x.Length < y.Length, -1, 1)
        End If
        Return String.CompareOrdinal(x, y)
    End Function

    ''' <summary>Returns the sort key of a character. A chōonpu repeats the vowel of the previous kana.</summary>
    Private Shared Function KeyOf(ByVal kana As Char, ByVal previous As Integer()) As Integer()
        If kana = "ー"c Then
            If previous IsNot Nothing AndAlso previous(0) < UnknownRow Then
                Return New Integer() {0, previous(1), 0, 0, 0}
            End If
            Return New Integer() {UnknownRow, AscW(kana), 0, 0, 0}
        End If
        Dim key As Integer() = Nothing
        If KanaKeys.TryGetValue(kana, key) Then
            Return key
        End If
        Return New Integer() {UnknownRow, AscW(kana), 0, 0, 0}
    End Function

    Private Shared Function CompareKeys(ByVal x As Integer(), ByVal y As Integer()) As Integer
        For i As Integer = 0 To 4
            If x(i) <> y(i) Then
                Return If(x(i) < y(i), -1, 1)
            End If
        Next
        Return 0
    End Function

    Private Shared Function Katakana(ByVal hiragana As Char) As Char
        Return ChrW(AscW(hiragana) + KatakanaOffset)
    End Function
End Class
