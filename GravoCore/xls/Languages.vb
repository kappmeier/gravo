Public Module Languages
    Public Const Japanese As String = "japanese"

    ''' <summary>
    ''' Checks a language name case-insensitively, e.g. "japanese", "Japanese" or "JAPANESE".
    ''' </summary>
    Public Function IsJapanese(language As String) As Boolean
        Return String.Equals(language, Japanese, StringComparison.OrdinalIgnoreCase)
    End Function
End Module
