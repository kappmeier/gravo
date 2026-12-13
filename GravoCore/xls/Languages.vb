Public Module Languages
    Public Const Japanese As String = "japanese"

    ''' <summary>
    ''' Checks a language name case-insensitively, e.g. "japanese", "Japanese" or "JAPANESE".
    ''' Surrounding whitespace and <c>Nothing</c> are tolerated.
    ''' </summary>
    Public Function IsJapanese(language As String) As Boolean
        Return String.Equals(If(language, "").Trim(), Japanese, StringComparison.OrdinalIgnoreCase)
    End Function
End Module
