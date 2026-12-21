Imports System.Text

''' <summary>
''' The kana script used for kana output, e.g. of the live romaji-to-kana converter.
''' </summary>
Public Enum KanaScript
    Hiragana = 0
    Katakana = 1
End Enum

''' <summary>
''' Shared character-level kana helpers: Unicode range checks and hiragana/katakana conversion.
''' </summary>
Public Module KanaText
    Private Const HiraganaFirst As Integer = &H3040
    Private Const HiraganaLast As Integer = &H309F
    Private Const KatakanaFirst As Integer = &H30A0
    Private Const KatakanaLast As Integer = &H30FF
    Private Const KatakanaOffset As Integer = &H60
    Private Const ProlongedSoundMark As Integer = &H30FC ' chōonpu (ー)

    ''' <summary>Checks whether <paramref name="c"/> is a hiragana or katakana character.</summary>
    Public Function IsKana(ByVal c As Char) As Boolean
        Dim code = AscW(c)
        Return (code >= HiraganaFirst AndAlso code <= HiraganaLast) OrElse
               (code >= KatakanaFirst AndAlso code <= KatakanaLast)
    End Function

    ''' <summary>Checks whether <paramref name="text"/> contains any hiragana or katakana character.</summary>
    Public Function ContainsKana(ByVal text As String) As Boolean
        If String.IsNullOrEmpty(text) Then
            Return False
        End If
        For Each c In text
            If IsKana(c) Then
                Return True
            End If
        Next
        Return False
    End Function

    ''' <summary>Converts a hiragana character to its katakana counterpart.</summary>
    ''' <remarks>Characters outside the hiragana range are returned unchanged. The prolonged sound mark (ー) is shared
    ''' between the scripts and is not changed.</remarks>
    Public Function ToKatakana(ByVal hiragana As Char) As Char
        Dim code = AscW(hiragana)
        If code >= HiraganaFirst AndAlso code <= HiraganaLast Then
            Return ChrW(code + KatakanaOffset)
        End If
        Return hiragana
    End Function

    ''' <summary>
    ''' Converts all hiragana in <paramref name="text"/> to katakana. All other characters are kept unchanged.
    ''' </summary>
    Public Function ToKatakana(ByVal text As String) As String
        If String.IsNullOrEmpty(text) Then
            Return ""
        End If
        Dim sb = New StringBuilder(text.Length)
        For Each c In text
            sb.Append(ToKatakana(c))
        Next
        Return sb.ToString()
    End Function

    ''' <summary>
    ''' Converts a katakana character to its hiragana counterpart.
    ''' </summary>
    ''' <remarks>
    ''' The prolonged sound mark (ー) is shared between the scripts and is not changed.
    ''' </remarks>
    Public Function ToHiragana(ByVal c As Char) As Char
        Dim code = AscW(c)
        If code = ProlongedSoundMark Then
            Return c
        End If
        If code >= KatakanaFirst AndAlso code <= KatakanaLast Then
            Return ChrW(code - KatakanaOffset)
        End If
        Return c
    End Function

    ''' <summary>Converts all katakana in <paramref name="text"/> to hiragana. 
    ''' <remarks>
    ''' The prolonged sound mark (ー) is shared between the scripts and is not changed.
    ''' </remarks>
    Public Function ToHiragana(ByVal text As String) As String
        If String.IsNullOrEmpty(text) Then
            Return ""
        End If
        Dim sb = New StringBuilder(text.Length)
        For Each c In text
            sb.Append(ToHiragana(c))
        Next
        Return sb.ToString()
    End Function
End Module
