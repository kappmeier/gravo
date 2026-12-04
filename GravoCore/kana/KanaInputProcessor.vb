''' <summary>
''' Converts live romaji keystrokes into kana. Holds the committed kana text and a pending romaji buffer.
''' Pure state machine, no UI dependency.
''' </summary>
Public Class KanaInputProcessor
    Private _committed As String = ""
    Private _pending As String = ""

    ''' <summary>Feeds input text and returns the full new display text.</summary>
    Public Function AppendText(input As String) As String
        _pending &= input
        Dim result = KanaRomaji.RomajiToKana(_pending, KanaRomaji.RomajiMode.Ime)
        _committed &= result.Kana
        _pending = result.Remaining
        Return _committed & _pending
    End Function

    ''' <summary>Removes the last character. Pending romaji is removed first, then a committed kana.</summary>
    Public Function Backspace() As String
        If _pending.Length > 0 Then
            _pending = _pending.Substring(0, _pending.Length - 1)
        ElseIf _committed.Length > 0 Then
            _committed = _committed.Substring(0, _committed.Length - 1)
        End If
        Return _committed & _pending
    End Function

    ''' <summary>Sets the text directly (paste/IME). Passes through unchanged.</summary>
    Public Function SetText(text As String) As String
        _committed = text
        _pending = ""
        Return _committed
    End Function
End Class
