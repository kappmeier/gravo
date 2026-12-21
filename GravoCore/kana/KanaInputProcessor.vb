''' <summary>
''' Converts live romaji keystrokes into kana. Holds the committed kana text and a pending romaji buffer.
''' Pure state machine, no UI dependency.
''' </summary>
Public Class KanaInputProcessor
    Private _committed As String = ""
    Private _pending As String = ""

    ''' <summary>The kana script that newly converted kana is emitted in. Default is hiragana.</summary>
    Public Property Script As KanaScript = KanaScript.Hiragana

    ''' <summary>
    ''' Switches the output script and converts the already committed kana to it. The pending romaji buffer is
    ''' kept unchanged. Returns the full new display text.
    ''' </summary>
    Public Function SwitchScript(newScript As KanaScript) As String
        Script = newScript
        If newScript = KanaScript.Katakana Then
            _committed = KanaText.ToKatakana(_committed)
        Else
            _committed = KanaText.ToHiragana(_committed)
        End If
        Return _committed & _pending
    End Function

    ''' <summary>Feeds input text and returns the full new display text.</summary>
    Public Function AppendText(input As String) As String
        _pending &= input
        Dim result = KanaRomaji.RomajiToKana(_pending, KanaRomaji.RomajiMode.Ime, Script)
        _committed &= result.Kana
        _pending = result.Remaining
        Return _committed & _pending
    End Function

    ''' <summary>
    ''' Inserts input at <paramref name="caret"/> in the display text and returns the new text with the caret
    ''' after the inserted input. Leading kana stays committed, the romaji tail is converted in IME mode.
    ''' </summary>
    Public Function InsertTextAt(caret As Integer, input As String) As (Text As String, Caret As Integer)
        Dim combined = _committed & _pending
        If caret < 0 Then caret = 0
        If caret > combined.Length Then caret = combined.Length
        Dim inserted = combined.Substring(0, caret) & input & combined.Substring(caret)
        Dim split = SplitKana(inserted)
        Dim result = KanaRomaji.RomajiToKana(split.Tail, KanaRomaji.RomajiMode.Ime, Script)
        _committed = split.Kana & result.Kana
        _pending = result.Remaining
        Dim newCaret = CaretAfterInsert(split, caret, result, input.Length)
        Return (_committed & _pending, newCaret)
    End Function

    ''' <summary>Removes the last character. Pending romaji is removed first, then a committed kana.</summary>
    Public Function Backspace() As String
        Return BackspaceAt(_committed.Length + _pending.Length).Text
    End Function

    ''' <summary>
    ''' Removes the character before <paramref name="caret"/> in the display text. The pending romaji
    ''' buffer always sits at the end, so a caret inside it deletes from pending, a caret inside the
    ''' committed kana deletes from committed. Returns the new display text and sets the new caret.
    ''' </summary>
    Public Function BackspaceAt(caret As Integer) As (Text As String, Caret As Integer)
        If caret <= 0 Then Return (_committed & _pending, 0)
        Dim combined = _committed & _pending
        If caret > combined.Length Then caret = combined.Length
        If caret > _committed.Length Then
            ' caret is inside the pending romaji buffer
            Dim idx = caret - _committed.Length - 1
            _pending = _pending.Substring(0, idx) & _pending.Substring(idx + 1)
        Else
            ' caret is inside the committed kana
            Dim idx = caret - 1
            _committed = _committed.Substring(0, idx) & _committed.Substring(idx + 1)
        End If
        Return (_committed & _pending, caret - 1)
    End Function

    ''' <summary>Removes the selected range [start, end) and returns the new text with the caret at start.</summary>
    Public Function DeleteRange(start As Integer, [end] As Integer) As (Text As String, Caret As Integer)
        Dim combined = _committed & _pending
        If start < 0 Then start = 0
        If [end] > combined.Length Then [end] = combined.Length
        If start >= [end] Then Return (combined, start)
        Dim remaining = combined.Substring(0, start) & combined.Substring([end])
        ' Re-split: leading kana stays committed, trailing ASCII romaji becomes the pending buffer
        Dim split = SplitKana(remaining)
        _committed = split.Kana
        _pending = split.Tail
        Return (_committed & _pending, start)
    End Function

    ''' <summary>Splits text into the leading kana (committed part) and the remaining romaji (pending part).</summary>
    Private Shared Function SplitKana(ByVal text As String) As (Kana As String, Tail As String)
        Dim split = 0
        While split < text.Length AndAlso KanaText.IsKana(text(split))
            split += 1
        End While
        Return (text.Substring(0, split), text.Substring(split))
    End Function

    ''' <summary>
    ''' Computes the caret position after an insertion. It is located at the split point plus the converted kana, then
    ''' the unconsumed pending characters before the caret. Last follows the raw inserted input.
    ''' </summary>
    Private Shared Function CaretAfterInsert(ByVal split As (Kana As String, Tail As String), ByVal caret As Integer,
                                             ByVal result As (Kana As String, Remaining As String),
                                             ByVal inputLength As Integer) As Integer
        Dim pendingBeforeCaret = caret - split.Kana.Length
        Dim consumedTotal = split.Tail.Length - result.Remaining.Length
        Return split.Kana.Length + result.Kana.Length + (pendingBeforeCaret - consumedTotal) + inputLength
    End Function

    ''' <summary>Sets the text directly (paste/IME). Passes through unchanged.</summary>
    Public Function SetText(text As String) As String
        _committed = text
        _pending = ""
        Return _committed
    End Function
End Class
