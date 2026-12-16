''' <summary>
''' Gojūon (五十音) ordering for Japanese kana: the vowels あ, い, う, え, お first, then the consonant
''' rows か (k), さ (s), た (t), な (n), は (h), ま (m), や (y), ら (r), わ (w), and finally ん.
''' </summary>
''' <remarks>
''' <para>
''' Comparison runs in 2 passes, the first looks at the position in the table of each kana. If this
''' finds no difference, the second pass is used to break the tie.
''' </para>
''' <para>
''' Pass 1 compares the gojūon position of each kana (per row, then column). Small kana (sokuon (っ),
''' yōon (ゃ, ゅ, ょ) and the small vowels) count as their large counterpart, so きゃ is compared as the
''' two kana き and や. The chōonpu (ー) repeats the vowel of the previous kana, so a katakana long
''' vowel sorts equal to a doubled hiragana vowel. Characters outside the kana tables (kanji, Latin
''' letters) sort after all kana by code point. Shorter word comes first, so き and ぎ both sort before
''' きゃ.
''' </para>
''' <para>
''' Pass 2 compares again one by one. First by voicing: plain kana before dakuten (゛), then handakuten (゜),
''' so き comes before ぎ and は before ば before ぱ. Second differentiates by size: large before small,
''' so つ comes before っ and きや before きゃ. Finally by script: hiragana before katakana.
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
        Dim keysX = KeysOf(x)
        Dim keysY = KeysOf(y)
        Dim result = ComparePass1(keysX, keysY)
        If result <> 0 Then
            Return result
        End If
        result = ComparePass2(keysX, keysY)
        If result <> 0 Then
            Return result
        End If
        Return String.CompareOrdinal(x, y)
    End Function

    ''' <summary>
    ''' Implementation of the gojūon ordering pass 1: compares the gojūon position of each kana. A shorter word comes
    ''' first. Returns 0 only when both words have the same length and every kana has the same position.
    ''' </summary>
    Private Shared Function ComparePass1(ByVal keysX As SortKey(), ByVal keysY As SortKey()) As Integer
        Dim length = Math.Min(keysX.Length, keysY.Length)
        For i As Integer = 0 To length - 1
            Dim result = keysX(i).ComparePosition(keysY(i))
            If result <> 0 Then
                Return result
            End If
        Next
        Return keysX.Length.CompareTo(keysY.Length)
    End Function

    ''' <summary>
    ''' Implementation of the gojūon ordering pass 2: runs only when pass 1 found no difference. Compares voicing,
    ''' then size, then script of each kana.
    ''' </summary>
    Private Shared Function ComparePass2(ByVal keysX As SortKey(), ByVal keysY As SortKey()) As Integer
        For i As Integer = 0 To keysX.Length - 1
            Dim result = keysX(i).CompareVariant(keysY(i))
            If result <> 0 Then
                Return result
            End If
        Next
        Return 0
    End Function

    ''' <summary>
    ''' Returns the sort key of every character. Keeps track of the previous key to handle the chōonpu (ー) behavior to
    ''' count as the previous vowel.
    ''' </summary>
    Private Shared Function KeysOf(ByVal text As String) As SortKey()
        Dim keys(text.Length - 1) As SortKey
        Dim previous As SortKey? = Nothing
        For i As Integer = 0 To text.Length - 1
            Dim key = KeyOf(text(i), previous)
            keys(i) = key
            previous = key
        Next
        Return keys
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
            Dim result = ComparePosition(other)
            If result <> 0 Then Return result
            Return CompareVariant(other)
        End Function

        ''' <summary>
        ''' Compares according to the rules of gojūon ordering pass 1: considers only the gojūon position, row first,
        ''' then column.
        ''' </summary>
        Public Function ComparePosition(ByVal other As SortKey) As Integer
            Dim result = Row.CompareTo(other.Row)
            If result <> 0 Then Return result
            Return Column.CompareTo(other.Column)
        End Function

        ''' <summary>
        ''' Compares according to the rules of gojūon ordering pass 2: tie breaking by comparing the variant of kana
        ''' position. First voicing, then size, then script.
        ''' </summary>
        Public Function CompareVariant(ByVal other As SortKey) As Integer
            Dim result = Voicing.CompareTo(other.Voicing)
            If result <> 0 Then Return result
            result = Small.CompareTo(other.Small)
            If result <> 0 Then Return result
            Return Katakana.CompareTo(other.Katakana)
        End Function
    End Structure
End Class
