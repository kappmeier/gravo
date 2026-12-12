Imports System.Collections.ObjectModel
Imports System.Diagnostics.Contracts
Imports Gravo

Public Class DictionaryDao
    Implements IDictionaryDao

    Private ReadOnly DBConnection As IDataBaseOperation

    Private ReadOnly _wordEntryColumns As String =
        "W.[Index], W.Word, W.Pre, W.Post, W.WordType, W.Meaning, W.TargetLanguageInfo, W.Irregular, W.Reading"
    Private ReadOnly _wordEntryTable As String = "DictionaryWords AS W"
    Private ReadOnly _mainEntryColumns As String = "M.[Index], M.WordEntry, M.LanguageName, M.MainLanguage"
    Private ReadOnly _mainEntryTable As String = "DictionaryMain AS M"
    Private ReadOnly _joinedTables As String = $"{_wordEntryTable}, {_mainEntryTable}"
    Private ReadOnly _joinCondition As String = "W.MainIndex = M.[Index]"

    Private Shared Function ParamEquals(table As String, ParamArray columns As String()) As String
        Return String.Join(" AND ", columns.Select(Of String)(Function(column) $"{table}.{column} = ?"))
    End Function

    Sub New(ByVal db As IDataBaseOperation)
        DBConnection = db
    End Sub

    Function GetEntry(mainEntry As MainEntry, word As String, meaning As String) As WordEntry Implements IDictionaryDao.GetEntry
        ArgumentNullException.ThrowIfNull(word)
        ArgumentNullException.ThrowIfNull(meaning)
        Dim command As String = $"
            SELECT {_wordEntryColumns}
              FROM {_wordEntryTable}
             WHERE {ParamEquals("W", "MainIndex", "Word", "Meaning")}
        "

        DBConnection.ExecuteReader(command,
            ToDbParameters(New List(Of Object) From {mainEntry.Index, word.Trim(), meaning.Trim()}))
        FailIfEmpty(DBConnection, Function() As Exception
                                      Return New EntryNotFoundException("There is no entry for the given word/meaning.")
                                  End Function)

        DBConnection.DBCursor.Read()
        GetEntry = GroupDao.Extract(DBConnection)
        DBConnection.DBCursor.Close()
    End Function

    Function GetWords(ByVal mainEntry As String, ByVal subEntry As String, ByVal language As String, ByVal mainLanguage As String) As ICollection(Of WordEntry) Implements IDictionaryDao.GetWords
        Dim mainIndex As Int32 = GetEntryIndex(mainEntry, language, mainLanguage)
        Dim command As String = $"
            SELECT {_wordEntryColumns}
              FROM {_wordEntryTable}
             WHERE {ParamEquals("W", "Word", "MainIndex")}
             ORDER BY W.[Index]
        "
        DBConnection.ExecuteReader(command, New List(Of String) From {subEntry, CStr(mainIndex)})
        Return ExtractWordsFromCursor()
    End Function

    Function GetWords(ByVal language As String, ByVal mainLanguage As String) As ICollection(Of WordEntry) Implements IDictionaryDao.GetWords
        Dim command = $"
            SELECT {_wordEntryColumns}
              FROM {_joinedTables}
             WHERE {_joinCondition}
               AND {ParamEquals("M", "LanguageName", "MainLanguage")}
             ORDER BY W.[Index]"
        DBConnection.ExecuteReader(command, ToDbParameters(New List(Of Object) From {language, mainLanguage}))
        Return ExtractWordsFromCursor()
    End Function

    Public Function GetWords(ByVal language As String, ByVal mainLanguage As String, ByVal startsWith As String) As ICollection(Of WordEntry) Implements IDictionaryDao.GetWords
        Dim command As String = $"
            SELECT {_wordEntryColumns}
              FROM {_joinedTables}
             WHERE {_joinCondition}
               AND {ParamEquals("M", "LanguageName", "MainLanguage")}
               AND (W.Word LIKE ?)
               AND (M.WordEntry LIKE ?)
             ORDER BY W.[Index]
        "
        DBConnection.ExecuteReader(command, ToDbParameters(New List(Of Object) From {language, mainLanguage, startsWith + "%", startsWith + "%"}))
        Return ExtractWordsFromCursor()
    End Function

    Function GetSubWords(ByVal mainEntry As String, ByVal language As String, ByVal mainLanguage As String) As ICollection(Of WordEntry) Implements IDictionaryDao.GetSubWords
        Dim words As ICollection(Of WordEntry) = New Collection(Of WordEntry)
        AddSubWordsToCollection(mainEntry, language, mainLanguage, words)
        Return words
    End Function

    Function GetWordsAndSubWords(ByVal mainEntry As MainEntry) As ICollection(Of WordEntry) Implements IDictionaryDao.GetWordsAndSubWords
        Return GetWordsAndSubWords(mainEntry.Word, mainEntry.Language, mainEntry.MainLanguage)
    End Function

    Function GetWordsAndSubWords(ByVal MainEntry As String, ByVal Language As String, ByVal MainLanguage As String) As ICollection(Of WordEntry) Implements IDictionaryDao.GetWordsAndSubWords
        GetWordsAndSubWords = GetWords(MainEntry, MainEntry, Language, MainLanguage)
        AddSubWordsToCollection(MainEntry, Language, MainLanguage, GetWordsAndSubWords)
    End Function

    Function GetWordsWithMeaning(ByVal meaning As String, ByVal language As String, ByVal mainLanguage As String) As ICollection(Of WordEntry) Implements IDictionaryDao.GetWordsWithMeaning
        Dim command As String = $"
            SELECT {_wordEntryColumns}
              FROM {_joinedTables}
             WHERE {_joinCondition}
               AND W.Meaning = ?
               AND {ParamEquals("M", "LanguageName", "MainLanguage")}
        "
        DBConnection.ExecuteReader(command, ToDbParameters(New List(Of Object) From {meaning, language, mainLanguage}))
        Return ExtractWordsFromCursor()
    End Function

    Private Function ExtractWordsFromCursor() As ICollection(Of WordEntry)
        ExtractWordsFromCursor = New Collection(Of WordEntry)
        If Not DBConnection.DBCursor.HasRows Then
            DBConnection.DBCursor.Close()
        Else
            Do While DBConnection.DBCursor.Read()
                Dim wordEntry = GroupDao.Extract(DBConnection)
                ExtractWordsFromCursor.Add(wordEntry)
            Loop
            DBConnection.DBCursor.Close()
        End If
    End Function

    Public Function AddEntry(ByVal Word As String, ByVal Language As String, ByVal MainLanguage As String) As MainEntry Implements IDictionaryDao.AddEntry
        CheckAllowedText(Word, Language, MainLanguage)
        CheckWordNotEmpty(Word.Trim())
        If Language = "" Then Throw New InputException(InputException.ErrorType.NoLanguage)
        Try
            GetEntryIndex(Word, Language, MainLanguage)
        Catch ex As EntryNotFoundException
            ' Eintrag nicht gefunden, kann also hinzugefügt werden
            Dim command As String = "
                INSERT INTO DictionaryMain (WordEntry, LanguageName, MainLanguage)
                VALUES (?, ?, ?)
            "
            DBConnection.ExecuteNonQuery(command, ToDbParameters(New List(Of Object) From {Word, Language, MainLanguage}))
            Return GetMainEntry(Word, Language, MainLanguage)
        Catch ex As LanguageNotFoundException
            ' Sprache nicht vorhanden! kann also auf jeden fall eingefügt werden
            Dim command As String = "
                INSERT INTO DictionaryMain (WordEntry, LanguageName, MainLanguage)
                VALUES (?, ?, ?)
            "
            DBConnection.ExecuteNonQuery(command, ToDbParameters(New List(Of Object) From {Word, Language, MainLanguage}))
            Return GetMainEntry(Word, Language, MainLanguage)
        Catch ex As Exception
            ' Etwas anderes ist schiefgegangen. Weiterleiten
            Throw
        End Try
        ' Nichts schiefgegangen, das heißt es gibt ein Wort mit diesem Index
        Throw New EntryExistsException("Entry for " & Word & " already exists")
    End Function

    Public Sub AddSubEntry(ByVal Entry As WordEntry, ByVal MainEntry As String, ByVal Language As String,
        ByVal MainLanguage As String) Implements IDictionaryDao.AddSubEntry
        CheckAllowedText(Entry.Word, Entry.Pre, Entry.Post, Entry.Meaning, Entry.AdditionalTargetLangInfo, Entry.Reading)
        Dim trimmedEntry = Trimmed(Entry)
        CheckWordNotEmpty(trimmedEntry.Word)
        Dim mainIndex As Integer
        Try
            mainIndex = GetEntryIndex(MainEntry, Language, MainLanguage)
        Catch ex As LanguageNotFoundException
            Throw New EntryNotFoundException("Main entry not found for languages", ex)
        Catch ex As EntryNotFoundException
            Throw
        End Try

        ' Check, if there is already the exact same entry (i.e. word and meaning are the same)
        Dim command As String = "
            SELECT [Index]
              FROM DictionaryWords
             WHERE MainIndex = ?
               AND Word = ?
               AND Meaning = ?
        "
        DBConnection.ExecuteReader(command,
            New List(Of String) From {CStr(mainIndex), trimmedEntry.Word, trimmedEntry.Meaning})
        FailIfExists(DBConnection, Function() As Exception
                                       Throw New EntryExistsException("The entry exists already with the same meaning for the main entry.")
                                   End Function)

        Dim subEntryIndex As Integer
        DBConnection.InTransaction(Sub() subEntryIndex = InsertWordWithCard(mainIndex, trimmedEntry))
        Entry.Index = subEntryIndex
    End Sub

    Private Function InsertWordWithCard(mainIndex As Integer, entry As WordEntry) As Integer
        Dim command As String = "
            INSERT INTO DictionaryWords
                        (MainIndex, Word, Pre, Post, WordType, Meaning, TargetLanguageInfo, Irregular, Reading)
            VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?)
        "
        DBConnection.ExecuteNonQuery(command, ToDbParameters(New List(Of Object) From {
            mainIndex, entry.Word, entry.Pre, entry.Post, entry.WordType,
            entry.Meaning, entry.AdditionalTargetLangInfo, If(entry.Irregular, 1, 0), entry.Reading}))

        ' Card-Status hinzufügen
        Dim card As New CardsDao(DBConnection)
        Dim subEntryIndex As Integer = GetSubEntryIndex(mainIndex, entry.Word, entry.Meaning)
        card.AddNewEntry(subEntryIndex)
        Return subEntryIndex
    End Function

    ''' <summary>
    ''' Rejects an empty word after trimming; <c>Nothing</c> means unchanged and passes.
    ''' </summary>
    Private Shared Sub CheckWordNotEmpty(word As String)
        If word IsNot Nothing AndAlso word.Length = 0 Then Throw New InputException(InputException.ErrorType.NoWord)
    End Sub

    Private Shared Function Trimmed(entry As WordEntry) As WordEntry
        Return New WordEntry(entry.Word?.Trim(), entry.Pre?.Trim(), entry.Post?.Trim(), entry.WordType,
                         entry.Meaning?.Trim(), entry.AdditionalTargetLangInfo?.Trim(), entry.Irregular,
                         entry.Reading?.Trim())
    End Function

    ' The unset WordType and Irregular are filled from the entry: the result is the same update.
    Private Shared Function Trimmed(data As IDictionaryDao.UpdateData, entry As WordEntry) As IDictionaryDao.UpdateData
        Return New IDictionaryDao.UpdateData With {
            .Word = data.Word?.Trim(),
            .Pre = data.Pre?.Trim(),
            .Post = data.Post?.Trim(),
            .WordType = data.WordTypeDefault(entry),
            .Meaning = data.Meaning?.Trim(),
            .AdditionalTargetLangInfo = data.AdditionalTargetLangInfo?.Trim(),
            .Irregular = data.IrregularDefault(entry),
            .Reading = data.Reading?.Trim()
        }
    End Function

    Function ChangeEntry(ByVal entry As WordEntry, ByVal updateData As IDictionaryDao.UpdateData
        ) As WordEntry Implements IDictionaryDao.ChangeEntry
        updateData = Trimmed(updateData, entry)
        CheckAllowedText(updateData.Word, updateData.Pre, updateData.Post, updateData.Meaning, updateData.AdditionalTargetLangInfo, updateData.Reading)
        CheckWordNotEmpty(updateData.Word)
        If (updateData.Word IsNot Nothing AndAlso updateData.Word <> entry.Word) OrElse (updateData.Meaning IsNot Nothing AndAlso updateData.Meaning <> entry.Meaning) Then
            Dim newWord = updateData.WordDefault(entry)
            Dim newMeaning = updateData.MeaningDefault(entry)
            CheckViolation(newWord, newMeaning, GetMainEntry(entry).Index, entry.Index)
        End If
        Dim baseCommand = "UPDATE DictionaryWords SET "

        Dim updateCommand As String = ""
        Dim params As New List(Of Object)

        If updateData.WordDefault(entry) <> entry.Word Then
            updateCommand = $"{updateCommand}, Word = ?"
            params.Add(updateData.Word)
        End If
        If updateData.PreDefault(entry) <> entry.Pre Then
            updateCommand = $"{updateCommand}, Pre = ?"
            params.Add(updateData.Pre)
        End If
        If updateData.PostDefault(entry) <> entry.Post Then
            updateCommand = $"{updateCommand}, Post = ?"
            params.Add(updateData.Post)
        End If
        If updateData.WordTypeDefault(entry) <> entry.WordType Then
            updateCommand = $"{updateCommand}, WordType = ?"
            params.Add(updateData.WordType)
        End If
        If updateData.MeaningDefault(entry) <> entry.Meaning Then
            updateCommand = $"{updateCommand}, Meaning = ?"
            params.Add(updateData.Meaning)
        End If
        If updateData.AdditionalTargetLangInfoDefault(entry) <> entry.AdditionalTargetLangInfo Then
            updateCommand = $"{updateCommand}, TargetLanguageInfo = ?"
            params.Add(updateData.AdditionalTargetLangInfo)
        End If
        If updateData.IrregularDefault(entry) <> entry.Irregular Then
            updateCommand = $"{updateCommand}, Irregular = ?"
            params.Add(updateData.Irregular)
        End If
        If updateData.ReadingDefault(entry) <> entry.Reading Then
            updateCommand = $"{updateCommand}, Reading = ?"
            params.Add(updateData.Reading)
        End If
        ' If nothing is gonna be changed simply return the original entry
        If updateCommand.Length = 0 Then Return entry
        updateCommand = updateCommand.Substring(1)

        Dim postCommand = " WHERE [Index] = ?"
        params.Add(entry.WordIndex)
        Dim command = $"{baseCommand}{updateCommand}{postCommand}"
        DBConnection.ExecuteNonQuery(command, ToDbParameters(params))

        ChangeEntry = New WordEntry(entry.WordIndex, updateData.WordDefault(entry), updateData.PreDefault(entry),
                                        updateData.PostDefault(entry), updateData.WordTypeDefault(entry),
                                        updateData.MeaningDefault(entry), updateData.AdditionalTargetLangInfoDefault(entry),
                                        updateData.IrregularDefault(entry), updateData.ReadingDefault(entry))
    End Function

    Sub ChangeEntry(entry As WordEntry, mainEntry As MainEntry) Implements IDictionaryDao.ChangeEntry
        CheckMainEntry(mainEntry)
        CheckViolation(entry.Word, entry.Meaning, mainEntry.Index, entry.Index)

        Dim command = "
            UPDATE DictionaryWords
               SET MainIndex = ?
             WHERE [Index] = ?
        "
        DBConnection.ExecuteNonQuery(command, ToDbParameters(New List(Of Object) From {mainEntry.Index, entry.Index}))
    End Sub


    Friend Shared Function GetU(wordEntry As WordEntry, field As WordEntryFields) As Object
        Select Case field
            Case WordEntryFields.Word
                GetU = wordEntry.Word
            Case WordEntryFields.Pre
                GetU = wordEntry.Pre
            Case WordEntryFields.Post
                GetU = wordEntry.Post
            Case WordEntryFields.WordType
                GetU = wordEntry.WordType
            Case WordEntryFields.Meaning
                GetU = wordEntry.Meaning
            Case WordEntryFields.TargetLanguageInfo
                GetU = wordEntry.AdditionalTargetLangInfo
            Case WordEntryFields.Irregular
                GetU = wordEntry.Irregular
            Case WordEntryFields.Reading
                GetU = wordEntry.Reading
            Case Else
                Contract.Assert(False)
        End Select
    End Function

    ''' <summary>
    ''' Checks whether another word of the main entry has the given word and meaning. The word itself is ignored.
    ''' </summary>
    ''' <exception cref="EntryExistsException">
    ''' When the check is positive and the word already exists in the main entry.
    ''' </exception>
    Private Sub CheckViolation(newWord As String, newMeaning As String, mainIndex As Int32, wordIndex As Int32)
        Dim command As String = "
            SELECT [Index]
              FROM [DictionaryWords]
             WHERE [MainIndex] = ?
               AND [Word] = ?
               AND [Meaning] = ?
               AND [Index] <> ?"
        DBConnection.ExecuteReader(command,
            ToDbParameters(New List(Of Object) From {mainIndex, newWord, newMeaning, wordIndex}))
        If DBConnection.DBCursor.HasRows Then
            DBConnection.DBCursor.Close()
            Throw New EntryExistsException("Entry for " & newWord & " and " & newMeaning & " exists.")
        End If
        DBConnection.DBCursor.Close()
    End Sub

    Private Sub AddSubWordsToCollection(ByVal MainEntry As String, ByVal Language As String,
        ByVal MainLanguage As String, ByVal gCol As ICollection(Of WordEntry))
        Dim mainIndex As Int32 = GetEntryIndex(MainEntry, Language, MainLanguage)
        Dim command As String
        command = $"
            SELECT {_wordEntryColumns}
              FROM {_wordEntryTable}
             WHERE (NOT Word= ? )
               AND MainIndex = ?
             ORDER BY [Index]
        "
        DBConnection.ExecuteReader(command, New List(Of String) From {MainEntry, CStr(mainIndex)})
        If Not DBConnection.DBCursor.HasRows Then
            DBConnection.DBCursor.Close()
            Exit Sub
        End If
        Do While DBConnection.DBCursor.Read()
            Dim currentEntry = GroupDao.Extract(DBConnection)
            gCol.Add(currentEntry)
        Loop
        DBConnection.DBCursor.Close()
    End Sub

    Function GetMainEntry(ByVal word As WordEntry) As MainEntry Implements IDictionaryDao.GetMainEntry
        Dim mainIndex As Int32 = GetMainIndex(word)
        GetMainEntry = GetMainEntry(mainIndex)
    End Function

    Function GetMainEntry(ByVal mainEntry As String, ByVal language As String, ByVal mainLanguage As String
        ) As MainEntry Implements IDictionaryDao.GetMainEntry
        Dim command As String = $"
            SELECT {_mainEntryColumns}
              FROM {_mainEntryTable}
             WHERE {ParamEquals("M", "WordEntry", "LanguageName", "MainLanguage")}
        "
        DBConnection.ExecuteReader(command, ToDbParameters(New List(Of Object) From {mainEntry, language, mainLanguage}))
        FailIfEmpty(DBConnection, Function() As Exception
                                      Return New EntryNotFoundException("Main entry not found.")
                                  End Function)

        DBConnection.DBCursor.Read()
        GetMainEntry = ExtractMainEntry(DBConnection)
        DBConnection.DBCursor.Close()
    End Function

    Private Function GetMainEntry(ByVal mainIndex As Int32) As MainEntry
        Dim command As String = $"
            SELECT {_mainEntryColumns}
              FROM {_mainEntryTable}
             WHERE {ParamEquals("M", "[Index]")}
        "
        DBConnection.ExecuteReader(command, Enumerable.Repeat(CStr(mainIndex), 1))
        FailIfEmpty(DBConnection, Function() As Exception
                                      Return New EntryNotFoundException("No main entry found for given entry.")
                                  End Function)

        DBConnection.DBCursor.Read()
        GetMainEntry = ExtractMainEntry(DBConnection)
        DBConnection.DBCursor.Close()
    End Function

    Private Function GetMainIndex(word As WordEntry) As Int32
        Dim command As String = "
            SELECT [MainIndex]
              FROM [DictionaryWords]
             WHERE [Index] = ?
        "
        DBConnection.ExecuteReader(command, Enumerable.Repeat(CStr(word.WordIndex), 1))
        FailIfEmpty(DBConnection, Function() As Exception
                                      Return New EntryNotFoundException("Data for word not in database.")
                                  End Function)

        GetMainIndex = DBConnection.ReadSingleInt32()
    End Function

    Public Function GetMainEntries(ByVal language As String, ByVal mainLanguage As String) As ICollection(Of MainEntry) Implements IDictionaryDao.GetMainEntries
        Dim command As String = "
            SELECT [Index], WordEntry,
                   (SELECT W.Reading
                      FROM DictionaryWords W
                     WHERE W.MainIndex = DictionaryMain.[Index]
                       AND W.Reading IS NOT NULL
                       AND W.Reading <> ''
                     ORDER BY W.[Index]
                     LIMIT 1)
              FROM DictionaryMain
             WHERE LanguageName = ?
               AND MainLanguage = ?
             ORDER BY WordEntry
        "
        DBConnection.ExecuteReader(command, ToDbParameters(New List(Of Object) From {language, mainLanguage}))
        GetMainEntries = ExtractMainEntries(DBConnection, language, mainLanguage)
        DBConnection.DBCursor.Close()
    End Function

    Public Function GetMainEntries(ByVal language As String, ByVal mainLanguage As String, ByVal startsWith As String) As ICollection(Of MainEntry) Implements IDictionaryDao.GetMainEntries
        Dim command As String = "
            SELECT [Index], WordEntry,
                   (SELECT W.Reading
                      FROM DictionaryWords W
                     WHERE W.MainIndex = DictionaryMain.[Index]
                       AND W.Reading IS NOT NULL
                       AND W.Reading <> ''
                     ORDER BY W.[Index]
                     LIMIT 1)
              FROM DictionaryMain
             WHERE LanguageName = ?
               AND MainLanguage = ?
               AND WordEntry LIKE ?
        "
        DBConnection.ExecuteReader(command, ToDbParameters(New List(Of Object) From {language, mainLanguage, startsWith + "%"}))
        GetMainEntries = ExtractMainEntries(DBConnection, language, mainLanguage)
        DBConnection.DBCursor.Close()
    End Function

    Private Shared Function ExtractMainEntries(DBConnection As IDataBaseOperation, language As String, mainLanguage As String) As ICollection(Of MainEntry)
        ExtractMainEntries = New Collection(Of MainEntry)
        Do While DBConnection.DBCursor.Read()
            Dim index As Integer = DBConnection.SecureGetInt32(0)
            Dim word As String = DBConnection.SecureGetString(1)
            Dim reading As String = DBConnection.SecureGetString(2)
            ExtractMainEntries.Add(New MainEntry(index, word, language, mainLanguage, reading))
        Loop
    End Function

    ''' <summary>
    ''' Extracts the data entries in the following list. The data is assumed to start at index 0.
    ''' <list type="type">
    '''   <item><description>index</description></item>
    '''   <item><description>word</description></item>
    '''   <item><description>language</description></item>
    '''   <item><description>main language</description></item>
    ''' </list>
    ''' </summary>
    ''' <param name="dbConnection"></param>
    ''' <returns></returns>
    Shared Function ExtractMainEntry(dbConnection As IDataBaseOperation) As MainEntry
        Dim language As String = dbConnection.SecureGetString(2)
        Dim mainLanguage As String = dbConnection.SecureGetString(3)
        Return ExtractMainEntry(dbConnection, language, mainLanguage)
    End Function

    Shared Function ExtractMainEntry(dbConnection As IDataBaseOperation, language As String, mainLanguage As String) As MainEntry
        Dim index As Integer = dbConnection.SecureGetInt32(0)
        Dim word As String = dbConnection.SecureGetString(1)
        ExtractMainEntry = New MainEntry(index, word, language, mainLanguage)
    End Function

    Function ChangeMainEntry(ByVal mainEntry As MainEntry, ByVal newWord As String
        ) As MainEntry Implements IDictionaryDao.ChangeMainEntry
        newWord = newWord.Trim()
        CheckAllowedText(newWord)
        CheckWordNotEmpty(newWord)
        ' Verify that the original entry exists
        CheckMainEntry(mainEntry)

        ' Verify that the entry with updated word would not conflict
        Dim command = "
            SELECT COUNT(*)
              FROM DictionaryMain
             WHERE WordEntry = ?
               AND LanguageName = ?
               AND MainLanguage = ?
        "
        DBConnection.ExecuteReader(command, ToDbParameters(New List(Of Object) From {newWord, mainEntry.Language, mainEntry.MainLanguage}))
        Dim Count = DBConnection.ReadSingleInt32()
        If Count > 0 Then Throw New EntryExistsException("Entry " & newWord & " already exists.")

        ' A renamed sub entry must not equal another word of the main entry in word and meaning
        command = "
            SELECT COUNT(*)
              FROM DictionaryWords AS N, DictionaryWords AS O
             WHERE N.MainIndex = ?
               AND O.MainIndex = N.MainIndex
               AND N.Word = ?
               AND O.Word = ?
               AND N.Meaning = O.Meaning
               AND N.[Index] <> O.[Index]"
        DBConnection.ExecuteReader(command,
            ToDbParameters(New List(Of Object) From {mainEntry.Index, newWord, mainEntry.Word}))
        Count = DBConnection.ReadSingleInt32()
        If Count > 0 Then Throw New EntryExistsException($"A sub entry '{newWord}' exists already.")

        DBConnection.InTransaction(Sub() RenameMainEntry(mainEntry, newWord))
        Return New MainEntry(mainEntry.Index, newWord, mainEntry.Language, mainEntry.MainLanguage)
    End Function

    Private Sub RenameMainEntry(mainEntry As MainEntry, newWord As String)
        DBConnection.ExecuteNonQuery("
            UPDATE DictionaryMain
               SET WordEntry = ?
             WHERE [Index] = ?",
            ToDbParameters(New List(Of Object) From {newWord, mainEntry.Index}))
        DBConnection.ExecuteNonQuery("
            UPDATE DictionaryWords
               SET Word = ?
             WHERE MainIndex = ?
               AND Word = ?",
            ToDbParameters(New List(Of Object) From {newWord, mainEntry.Index, mainEntry.Word}))
    End Sub

    Private Sub CheckMainEntry(mainEntry As MainEntry)
        Dim dbEntry = GetMainEntry(mainEntry.Index)
        If Not dbEntry.Equals(mainEntry) Then Throw New EntryNotFoundException("Given entry not in database")
    End Sub

    Function GetEntryIndex(ByVal MainEntry As String, ByVal Language As String, ByVal MainLanguage As String) As Integer
        ' Check language exists at all
        Dim command As String = "
            SELECT DISTINCT LanguageName
              FROM DictionaryMain
             WHERE LanguageName = ?
        "
        DBConnection.ExecuteReader(command, Language)
        FailIfEmpty(DBConnection, Function() As Exception
                                      Return New LanguageNotFoundException("Language " & Language & " does not exist.")
                                  End Function)

        ' Check main language exists at all
        command = "
            SELECT DISTINCT LanguageName
              FROM DictionaryMain
             WHERE MainLanguage = ?
        "
        DBConnection.ExecuteReader(command, MainLanguage)
        FailIfEmpty(DBConnection, Function() As Exception
                                      Return New LanguageNotFoundException("Main language " & MainLanguage & " does not exist.")
                                  End Function)

        ' Detect index for word
        command = "
            SELECT [Index]
              FROM DictionaryMain
             WHERE WordEntry = ?
               AND LanguageName = ?
               AND MainLanguage = ?
        "
        DBConnection.ExecuteReader(command, New List(Of String) From {MainEntry, Language, MainLanguage})
        FailIfEmpty(DBConnection, Function() As Exception
                                      Return New EntryNotFoundException("Main entry " & MainEntry & " not found for language " & Language & ".")
                                  End Function)

        GetEntryIndex = DBConnection.ReadSingleInt32()
    End Function

    Public Function GetSubEntryIndex(ByVal MainIndex As Integer, ByVal Word As String, ByVal Meaning As String) As Integer
        Dim command As String = "
            SELECT [Index]
              FROM DictionaryWords
             WHERE Word = ?
               AND Meaning = ?
               AND MainIndex= ?
        "
        DBConnection.ExecuteReader(command, New List(Of String) From {Word, Meaning, CStr(MainIndex)})
        FailIfEmpty(DBConnection, Function() As Exception
                                      Return New EntryNotFoundException("There is no entry for the given word/meaning.")
                                  End Function)

        GetSubEntryIndex = DBConnection.ReadSingleInt32()
    End Function

    Public Function WordCount(ByVal language As String, ByVal mainLanguage As String) As Integer Implements IDictionaryDao.WordCount
        Dim command As String = "
            SELECT COUNT([Index])
              FROM DictionaryMain
             WHERE [LanguageName] = ?
               AND [MainLanguage] = ?
        "
        DBConnection.ExecuteReader(command, ToDbParameters(New List(Of Object) From {language, mainLanguage}))
        WordCount = DBConnection.ReadSingleInt32()
    End Function

    Public Function WordCount(ByVal language As String, ByVal mainLanguage As String, ByVal startsWith As String) As Integer Implements IDictionaryDao.WordCount
        Dim command As String = "
            SELECT COUNT(M.[WordEntry])
              FROM DictionaryMain AS M
             WHERE M.[WordEntry] LIKE ?
               AND M.[LanguageName] = ?
               AND M.[MainLanguage] = ?
        "
        DBConnection.ExecuteReader(command, ToDbParameters(New List(Of Object) From {startsWith & "%", language, mainLanguage}))
        WordCount = DBConnection.ReadSingleInt32()
    End Function

    Public Function WordCountTotal(ByVal language As String, ByVal mainLanguage As String) As Integer Implements IDictionaryDao.WordCountTotal
        Dim command As String = "
            SELECT COUNT(W.[Index])
              FROM DictionaryWords W, DictionaryMain M
             WHERE W.MainIndex = M.[Index]
               AND M.LanguageName = ?
               AND M.MainLanguage = ?
        "
        DBConnection.ExecuteReader(command, ToDbParameters(New List(Of Object) From {language, mainLanguage}))
        WordCountTotal = DBConnection.ReadSingleInt32()
    End Function

    Public Function FindSimilar(ByVal wordBeginning As String, ByVal language As String, ByVal mainLanguage As String) As String Implements IDictionaryDao.FindSimilar
        Dim command As String = "
            SELECT M.[WordEntry]
              FROM DictionaryMain AS M
             WHERE M.[WordEntry] LIKE ?
               AND M.[LanguageName] = ?
               AND M.[MainLanguage] = ?
             ORDER BY M.[WordEntry]
        "
        DBConnection.ExecuteReader(command, ToDbParameters(New List(Of Object) From {wordBeginning & "%", language, mainLanguage}))
        If DBConnection.DBCursor.HasRows = False Then
            DBConnection.DBCursor.Close()
            Return ""
        End If
        DBConnection.DBCursor.Read()
        Dim word As String = DBConnection.SecureGetString(0)
        DBConnection.DBCursor.Close()
        Return word
    End Function

    Public Function DictionaryMainLanguages() As ICollection(Of String) Implements IDictionaryDao.DictionaryMainLanguages
        Dim mainLanguages As New Collection(Of String)
        Dim command As String = "
            SELECT DISTINCT MainLanguage
              FROM DictionaryMain
             ORDER BY MainLanguage;
        "
        ExecuteReader(DBConnection, command)
        Do While DBConnection.DBCursor.Read()
            mainLanguages.Add(DBConnection.SecureGetString(0))
        Loop
        DBConnection.DBCursor.Close()
        Return mainLanguages
    End Function

    Public Function DictionaryLanguages(ByVal mainLanguage As String) As ICollection(Of String) Implements IDictionaryDao.DictionaryLanguages
        Dim languages As New Collection(Of String)
        Dim command As String = "
            SELECT DISTINCT LanguageName
              FROM DictionaryMain
             WHERE MainLanguage = ?
             ORDER BY LanguageName;
        "
        DBConnection.ExecuteReader(command, mainLanguage)
        Do While DBConnection.DBCursor.Read()
            languages.Add(DBConnection.SecureGetString(0))
        Loop
        DBConnection.DBCursor.Close()
        Return languages
    End Function

End Class
