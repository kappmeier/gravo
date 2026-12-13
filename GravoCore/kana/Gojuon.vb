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

    Private Const UnknownRow As Integer = 1000

    ' The gojūon rows and their dakuten/handakuten variants as (kana row, gojūon row, voicing) triples.
    ' Voicing: 0 = plain, 1 = dakuten (゛), 2 = handakuten (゜).
    Private Shared ReadOnly KeyedRows As (Kana As String, Row As Integer, Voicing As Integer)() = {
        ("あいうえお", 0, 0), ' あ行 / vowels
        ("かきくけこ", 1, 0), ' か行 / k-row
        ("さしすせそ", 2, 0), ' さ行 / s-row
        ("たちつてと", 3, 0), ' た行 / t-row
        ("なにぬねの", 4, 0), ' な行 / n-row
        ("はひふへほ", 5, 0), ' は行 / h-row
        ("まみむめも", 6, 0), ' ま行 / m-row
        ("やゆよ", 7, 0),   ' や行 / y-row
        ("らりるれろ", 8, 0), ' ら行 / r-row
        ("わを", 9, 0),    ' わ行 / w-row
        ("ん", 10, 0),     ' 撥音 / n
        ("がぎぐげご", 1, 1), ' が行 / g-row
        ("ざじずぜぞ", 2, 1), ' ざ行 / z-row
        ("だぢづでど", 3, 1), ' だ行 / d-row
        ("ばびぶべぼ", 5, 1), ' ば行 / b-row
        ("ぱぴぷぺぽ", 5, 2)} ' ぱ行 / p-row

    Private Shared ReadOnly SmallKana As Char() = {
        "ぁ"c, "ぃ"c, "ぅ"c, "ぇ"c, "ぉ"c, ' small vowels
        "ゃ"c, "ゅ"c, "ょ"c, ' yōon
        "っ"c} ' sokuon

    Private Shared ReadOnly SmallKanaBase As Char() = {"あ"c, "い"c, "う"c, "え"c, "お"c, "や"c, "ゆ"c, "よ"c, "つ"c}

    Private Shared ReadOnly BaseRows As String()
    Private Shared ReadOnly KanaKeys As Dictionary(Of Char, SortKey)

    ''' <summary>The 46 base kana of the gojūon table in sort order: あいうえお かきくけこ ... わを ん.</summary>
    Public Shared ReadOnly Kana As String()

    Shared Sub New()
        BaseRows = KeyedRows.Where(Function(r) r.Voicing = 0).Select(Function(r) r.Kana).ToArray()
        Kana = BaseRows.SelectMany(Function(row) row).Select(Function(c) c.ToString()).ToArray()
        KanaKeys = New Dictionary(Of Char, SortKey)()
        For Each entry In KeyedRows
            For col As Integer = 0 To entry.Kana.Length - 1
                Dim hiragana = entry.Kana(col)
                KanaKeys(hiragana) = New SortKey(entry.Row, col, entry.Voicing, False, False)
                KanaKeys(KanaText.ToKatakana(hiragana)) = New SortKey(entry.Row, col, entry.Voicing, False, True)
            Next
        Next
        For i As Integer = 0 To SmallKana.Length - 1
            Dim baseKey = KanaKeys(SmallKanaBase(i))
            KanaKeys(SmallKana(i)) = New SortKey(baseKey.Row, baseKey.Column, 0, True, False)
            KanaKeys(KanaText.ToKatakana(SmallKana(i))) = New SortKey(baseKey.Row, baseKey.Column, 0, True, True)
        Next
    End Sub

    ''' <summary>Returns the sort key of a word: its kana reading when set, otherwise the word itself.</summary>
    Public Shared Function SortText(ByVal word As String, ByVal reading As String) As String
        Return If(String.IsNullOrWhiteSpace(reading), word, reading)
    End Function

    ''' <summary>
    ''' Returns the base kana (one of the 46 gojūon table entries) the <paramref name="text"/> starts with.
    ''' </summary>
    ''' <remarks>
    ''' Dakuten, handakuten, small kana and katakana map to their base kana, so が belongs to か and ア to あ.
    ''' </remarks>
    ''' <returns>The base kana, or <c>Nothing</c> when the text does not start with a kana.</returns>
    Public Shared Function BaseKanaOf(ByVal text As String) As String
        If String.IsNullOrEmpty(text) Then
            Return Nothing
        End If
        Dim key = KeyOf(text(0), Nothing)
        Return If(key.Row < UnknownRow, BaseRows(key.Row)(key.Column).ToString(), Nothing)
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
        Dim previousX As SortKey? = Nothing
        Dim previousY As SortKey? = Nothing
        Dim length = Math.Min(x.Length, y.Length)
        For i As Integer = 0 To length - 1
            Dim keyX = KeyOf(x(i), previousX)
            Dim keyY = KeyOf(y(i), previousY)
            Dim result = keyX.CompareTo(keyY)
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

    ''' <summary>Returns the sort key of a character. A chōonpu (ー) repeats the vowel of the previous kana.</summary>
    Private Shared Function KeyOf(ByVal kana As Char, ByVal previous As SortKey?) As SortKey
        If kana = "ー"c Then
            If previous.HasValue AndAlso previous.Value.Row < UnknownRow Then
                ' Row 0 is the vowel row; its columns line up with the vowel of each kana in that column.
                Return New SortKey(0, previous.Value.Column, 0, False, False)
            End If
            Return New SortKey(UnknownRow, AscW(kana), 0, False, False)
        End If
        Dim key As SortKey
        If KanaKeys.TryGetValue(kana, key) Then
            Return key
        End If
        Return New SortKey(UnknownRow, AscW(kana), 0, False, False)
    End Function

    ''' <summary>
    ''' Sort key of a single character: gojūon row and column, voicing (plain, dakuten, handakuten), and the
    ''' small-kana and katakana flags. Characters outside the kana tables use <see cref="UnknownRow"/> with
    ''' their code point as column, so they sort after all kana.
    ''' </summary>
    Private Structure SortKey
        Implements IComparable(Of SortKey)

        Public Row As Integer
        Public Column As Integer
        Public Voicing As Integer
        Public Small As Boolean
        Public Katakana As Boolean

        Public Sub New(ByVal row As Integer, ByVal column As Integer, ByVal voicing As Integer,
                       ByVal small As Boolean, ByVal katakana As Boolean)
            Me.Row = row
            Me.Column = column
            Me.Voicing = voicing
            Me.Small = small
            Me.Katakana = katakana
        End Sub

        Public Function CompareTo(ByVal other As SortKey) As Integer Implements IComparable(Of SortKey).CompareTo
            Dim result = Row.CompareTo(other.Row)
            If result <> 0 Then Return result
            result = Column.CompareTo(other.Column)
            If result <> 0 Then Return result
            result = Voicing.CompareTo(other.Voicing)
            If result <> 0 Then Return result
            result = Small.CompareTo(other.Small)
            If result <> 0 Then Return result
            Return Katakana.CompareTo(other.Katakana)
        End Function
    End Structure
End Class
