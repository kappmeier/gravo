Imports System.Collections.ObjectModel

Public Class localization
    Implements ILocalization

    Public Const DISCLAIMER_1 = 1
    Public Const COPYRIGHT_OLD = 2
    Public Const DISCLAIMER_2 = 10
    Public Const HINT = 11
    Public Const DB_VERSION_OUTDATED = 12
    Public Const YES = 13
    Public Const NO = 14
    Public Const TREE_DICTIONARY = 15
    Public Const TREE_GROUPS = 16
    Public Const EXPLORER_HEADLINE_TOTAL_ENTRIES = 17
    Public Const EXPLORER_HEADLINE_MAIN_ENTRIES = 18
    Public Const EXPLORER_HEADLINE_LANGUAGE = 19
    Public Const EXPLORER_HEADLINE_MAIN_LANGUAGE = 20
    Public Const EXPLORER_HEADLINE_ADDITIONAL_INFO = 21
    Public Const EXPLORER_HEADLINE_IRREGULAR = 22
    Public Const EXPLORER_HEADLINE_MEANING = 23
    Public Const EXPLORER_HEADLINE_POST = 24
    Public Const EXPLORER_HEADLINE_PRE = 25
    Public Const EXPLORER_HEADLINE_WORD_TYPE = 26
    Public Const EXPLORER_HEADLINE_WORD = 27
    Public Const EXPLORER_HEADLINE_MARKED = 28
    Public Const EXPLORER_HEADLINE_SUBGROUP = 29
    Public Const EXPLORER_HEADLINE_ENTRIES = 30
    Public Const EXPLORER_HEADLINE_GROUPS = 31
    Public Const EXPLORER_HEADLINE_SUBGROUPS = 32
    Public Const EXCEPTION_UNKNOWN_HEADLINE = 33
    Public Const MAIN_MENU_FILE = 34
    Public Const MAIN_MENU_EDIT = 35
    Public Const MAIN_MENU_VIEW = 36
    Public Const MAIN_MENU_VOCABULARY = 37
    Public Const MAIN_MENU_EXTRAS = 38
    Public Const MAIN_MENU_WINDOWS = 39
    Public Const MAIN_MENU_HELP = 40
    Public Const MAIN_MENU_FILE_CHANGE_USER = 41
    Public Const MAIN_MENU_FILE_NEW = 42
    Public Const MAIN_MENU_FILE_OPEN = 43
    Public Const MAIN_MENU_FILE_SAVE = 44
    Public Const MAIN_MENU_FILE_SAVE_AS = 45
    Public Const MAIN_MENU_FILE_PRINT = 46
    Public Const MAIN_MENU_FILE_PRINT_PREVIEW = 47
    Public Const MAIN_MENU_FILE_PRINT_SETUP = 48
    Public Const MAIN_MENU_FILE_EXIT = 49
    Public Const MAIN_MENU_EDIT_UNDO = 50
    Public Const MAIN_MENU_EDIT_REDO = 51
    Public Const MAIN_MENU_EDIT_CUT = 52
    Public Const MAIN_MENU_EDIT_COPY = 53
    Public Const MAIN_MENU_EDIT_PASTE = 54
    Public Const MAIN_MENU_EDIT_SELECT_ALL = 55
    Public Const MAIN_MENU_VIEW_TOOL_BAR = 56
    Public Const MAIN_MENU_VIEW_STATUS_BAR = 57
    Public Const MAIN_MENU_VOCABULARY_EXPLORER = 58
    Public Const MAIN_MENU_VOCABULARY_ENLARGE_DICTIONARY = 59
    Public Const MAIN_MENU_VOCABULARY_INSERT_GROUPS = 60
    Public Const MAIN_MENU_VOCABULARY_TEST = 61
    Public Const MAIN_MENU_VOCABULARY_TEST_GENERAL = 62
    Public Const MAIN_MENU_VOCABULARY_TEST_GROUPS = 63
    Public Const MAIN_MENU_VOCABULARY_TEST_LANGUAGE = 64
    Public Const MAIN_MENU_VOCABULARY_STATISTIC = 65
    Public Const MAIN_MENU_EXTRAS_DATA_MANAGEMENT = 66
    Public Const MAIN_MENU_EXTRAS_CHECK_DATABASE = 67
    Public Const MAIN_MENU_EXTRAS_LDF_EDITOR = 68
    Public Const MAIN_MENU_EXTRAS_OPTIONS = 69
    Public Const MAIN_MENU_EXTRAS_LANGUAGE = 70
    Public Const MAIN_MENU_WINDOWS_NEW = 71
    Public Const MAIN_MENU_WINDOWS_CASCADE = 72
    Public Const MAIN_MENU_WINDOWS_TILE_VERTICAL = 73
    Public Const MAIN_MENU_WINDOWS_TILE_HORIZONTAL = 74
    Public Const MAIN_MENU_WINDOWS_CLOSE_ALL = 75
    Public Const MAIN_MENU_WINDOWS_ARRANGE_ICONS = 76
    Public Const MAIN_MENU_HELP_CONTENT = 77
    Public Const MAIN_MENU_HELP_INDEX = 78
    Public Const MAIN_MENU_HELP_SEARCH = 79
    Public Const MAIN_MENU_HELP_ABOUT = 80
    Public Const EXPLORER_TITLE = 81
    Public Const BUTTON_ADD = 82
    Public Const BUTTON_CHANGE = 83
    Public Const BUTTON_CLOSE = 84
    Public Const BUTTON_OK = 85
    Public Const WORDS_DIRECT_ADD = 86
    Public Const EXPLORER_MENU_PANELS = 87
    Public Const EXPLORER_MENU_PANELS_DEFAULT = 88
    Public Const EXPLORER_MENU_PANELS_SEARCH = 89
    Public Const EXPLORER_MENU_PANELS_WORD_INPUT = 90
    Public Const EXPLORER_MENU_PANELS_MULTI_EDIT = 91
    Public Const WORDS_PRE = EXPLORER_HEADLINE_PRE
    Public Const WORDS_POST = EXPLORER_HEADLINE_POST
    Public Const WORDS_WORD = EXPLORER_HEADLINE_WORD
    Public Const WORDS_MEANING = EXPLORER_HEADLINE_MEANING
    Public Const WORDS_IRREGULAR = EXPLORER_HEADLINE_IRREGULAR
    Public Const WORDS_MARKED = EXPLORER_HEADLINE_MARKED
    Public Const WORDS_WORD_TYPE = EXPLORER_HEADLINE_WORD_TYPE
    Public Const WORDS_MAIN_ENTRY = 92
    Public Const WORDS_ADDITIONAL_INFO = EXPLORER_HEADLINE_ADDITIONAL_INFO
    Public Const WORDS_EXAMPLE = 93
    Public Const WORDS_LANGUAGE = EXPLORER_HEADLINE_LANGUAGE
    Public Const WORDS_MAIN_LANGUAGE = EXPLORER_HEADLINE_MAIN_LANGUAGE
    Public Const BUTTON_CANCEL = 94
    Public Const TEST_INFO = 95
    Public Const TEST_TEST = 96
    Public Const TEST_MEANING = WORDS_MEANING
    Public Const TEST_CORRECT = 97
    Public Const TEST_ANOTHER_MEANING = 98
    Public Const TEST_WRONG_HINT = 99
    Public Const TEST_TYPE_ERROR = 100
    Public Const TEST_FINISHED = 101
    Public Const TEST_WELL_DONE = 102
    Public Const TEST_WRONG = 103
    Public Const TEST_ERROR = 104
    Public Const TEST_TITLE = 105
    Public Const GROUP = 106
    Public Const SUBGROUP = 107
    Public Const TEST_SELECT_TITLE = 108
    Public Const TEST_SELECT_GROUP = GROUP
    Public Const TEST_SELECT_SUBGROUP = SUBGROUP
    Public Const TEST_SELECT_ENTRIES = 109
    Public Const TEST_SELECT_ENTRY = 110
    Public Const TEST_SELECT_ONLY_MARKED = 111
    Public Const TEST_SELECT_TEST_DIRECTION = 112
    Public Const TEST_SELECT_PHRASES = 113
    Public Const TEST_SELECT_RANDOM_ORDER = 114
    Public Const EXPLORER_HEADLINE_GROUP_LANGUAGE_COUNT = 115
    Public Const UP = 116
    Public Const DOWN = 117
    Public Const WARNING_TITLE = 118
    Public Const INVALID_INPUT_TITLE = 119
    Public Const FILE_FILTER_DATABASES = 120
    Public Const STARTUP_DATABASE_NOT_FOUND = 121
    Public Const MAIN_COPY_FAILED = 122
    Public Const MAIN_CHECK_DATABASE_QUESTION = 123
    Public Const MAIN_CHECK_DATABASE_FIXED = 124
    Public Const MAIN_CHECK_DATABASE_CLEAN = 125
    Public Const EXPLORER_SELECT_ONLY_ONE = 126
    Public Const EXPLORER_SELECT_ONE = 127
    Public Const EXPLORER_TOO_MANY_LANGUAGES = 128
    Public Const EXPLORER_TOO_MANY_MAIN_LANGUAGES = 129
    Public Const EXPLORER_CANNOT_ADD_HERE = 130
    Public Const EXPLORER_LANGUAGE_REQUIRED = 131
    Public Const EXPLORER_MAIN_ENTRY_MISSING = 132
    Public Const ENTRY_EXISTS = 133
    Public Const EXPLORER_RENAME_TITLE = 134
    Public Const EXPLORER_NEW_NAME = 135
    Public Const EXPLORER_COULD_NOT_RENAME = 136
    Public Const EXPLORER_CHANGES_NOT_APPLIED = 137
    Public Const ENTRY_ALREADY_EXISTS = 138
    Public Const WORD_INPUT_SELECT_EXISTING_GROUP = 139
    Public Const WORD_INPUT_NEW_LANGUAGE_TITLE = 140
    Public Const WORD_INPUT_NO_ENTRY_IN_GROUP_YET = 141
    Public Const WORD_INPUT_SECOND_LANGUAGE = 142
    Public Const MAIN_ENTRY_MISSING_TITLE = 143
    Public Const WORD_INPUT_MAIN_ENTRY_MISSING = 144
    Public Const ENTRY_CONFLICT = 145
    Public Const WORD_INPUT_LANGUAGE_NOT_AUTO = 146
    Public Const WORD_INPUT_MAIN_LANGUAGE_NOT_AUTO = 147
    Public Const ADD_NOT_POSSIBLE_TITLE = 148
    Public Const WORD_ALREADY_IN_GROUP = 149
    Public Const WORD_INPUT_SECTION = 150
    Public Const WORDS_SUB_ENTRY = 151
    Public Const WORD_INPUT_NEW_LANGUAGES = 152
    Public Const GROUP_INPUT_ENTRIES_IN_LANGUAGE_ONE = 153
    Public Const GROUP_INPUT_ENTRIES_IN_LANGUAGE_MANY = 154
    Public Const GROUP_INPUT_DISTINCT_ENTRIES_ONE = 155
    Public Const GROUP_INPUT_DISTINCT_ENTRIES_MANY = 156
    Public Const GROUP_INPUT_IN_THE_GROUP = 157
    Public Const GROUP_INPUT_ENTRIES_TOTAL_ONE = 158
    Public Const GROUP_INPUT_ENTRIES_TOTAL_MANY = 159
    Public Const GROUP_INPUT_ENTRIES_IN_WHOLE_GROUP_ONE = 160
    Public Const GROUP_INPUT_ENTRIES_IN_WHOLE_GROUP_MANY = 161
    Public Const GROUP_INPUT_RESELECT_WORD = 162
    Public Const ERROR_OCCURRED_TITLE = 163
    Public Const GROUP_INPUT_GROUP_ROWS = 164
    Public Const GROUP_INPUT_DICTIONARY_ROWS = 165
    Public Const GROUP_INPUT_SEARCH = 166
    Public Const GROUP_INPUT_MARK = 167
    Public Const GROUP_INPUT_SELECT = 168
    Public Const GROUP_INPUT_DESELECT = 169
    Public Const TEST_SELECT_WORDS_TO_TEST_ONE = 170
    Public Const TEST_SELECT_WORDS_TO_TEST_MANY = 171
    Public Const MANAGEMENT_TITLE = 172
    Public Const MANAGEMENT_UNITS_TAB = 173
    Public Const MANAGEMENT_DATABASE_TAB = 174
    Public Const MANAGEMENT_IMPORT_TAB = 175
    Public Const MANAGEMENT_EXPORT = 176
    Public Const BUTTON_DELETE = 177
    Public Const MANAGEMENT_SAVE_DATABASE = 178
    Public Const MANAGEMENT_CHECK_CONSISTENCY = 179
    Public Const MANAGEMENT_SELECT_FILE = 180
    Public Const MANAGEMENT_IMPORT_GROUPS = 181
    Public Const MANAGEMENT_IMPORT_DICTIONARY = 182
    Public Const MANAGEMENT_SKIP_EMPTY_MAINS = 183
    Public Const MANAGEMENT_IMPORT_MAY_TAKE_TIME = 184
    Public Const MANAGEMENT_NO_GROUP = 185
    Public Const MANAGEMENT_USED_LANGUAGES_ONE = 186
    Public Const MANAGEMENT_USED_LANGUAGES_MANY = 187
    Public Const MANAGEMENT_DEFAULT_UNIT = 188
    Public Const MANAGEMENT_GROUP_NAME_TAKEN = 189
    Public Const ERROR_OCCURRED = 190
    Public Const MANAGEMENT_CONFIRM_DELETE_GROUP = 191
    Public Const MANAGEMENT_NO_CHECK_YET = 192
    Public Const MANAGEMENT_ERRORS_FIXED = 193
    Public Const MANAGEMENT_CONSISTENCY_CHECK_DONE = 194
    Public Const MANAGEMENT_NO_IMPORT_DATABASE = 195
    Public Const MANAGEMENT_IMPORT_DATABASE = 196
    Public Const MANAGEMENT_PICK_EXISTING_FILE = 197
    Public Const MANAGEMENT_DATABASE_OUTDATED = 198
    Public Const MANAGEMENT_DATABASE_ACCESS_FAILED = 199
    Public Const MANAGEMENT_IMPORT_SOURCE_OUTDATED = 200
    Public Const MANAGEMENT_IMPORTED_DICTIONARY = 201
    Public Const MANAGEMENT_IMPORTED_GROUPS = 202
    Public Const MANAGEMENT_IMPORT_DONE = 203
    Public Const MANAGEMENT_EXPORT_DONE = 204
    Public Const MANAGEMENT_UPDATE_MAY_TAKE_TIME = 205
    Public Const MANAGEMENT_ON_CURRENT_VERSION = 206
    Public Const MANAGEMENT_UPDATE_TO_VERSION = 207
    Public Const OPTIONS_TITLE = 208
    Public Const OPTIONS_TEST_SECTION = 209
    Public Const OPTIONS_TEST_TARGET_LANGUAGE = 210
    Public Const OPTIONS_TEST_SET_PHRASES = 211
    Public Const OPTIONS_DISPLAY_SECTION = 212
    Public Const OPTIONS_SAVE_WINDOW_POSITION = 213
    Public Const OPTIONS_STRATEGIES = 214
    Public Const OPTIONS_USE_CARDS = 215
    Public Const OPTIONS_INITIAL_VALUE = 216
    Public Const OPTIONS_CARDS_HINT = 217
    Public Const OPTIONS_COPY_CARDS = 218
    Public Const INFO_TITLE = 219
    Public Const INFO_VERSION = 220
    Public Const INFO_DB_SCHEMA_VERSION = 221
    Public Const INFO_COPYRIGHT_OLD = 222
    Public Const INFO_DISCLAIMER = 223
    Public Const EXPLORER_MAIN_ENTRY_ONE_LANGUAGE = 224
    Public Const WORDS_READING = 225
    Public Const WORDS_KANA_SCRIPT = 226
    Public Const WORDS_KANA_HIRAGANA = 227
    Public Const WORDS_KANA_KATAKANA = 228
    Public Const ERROR_TITLE = TEST_ERROR
    Public Const HINT_TITLE = HINT

    ''' <summary>
    ''' Mapping of word types to localization codes.
    ''' </summary>
    Public Shared ReadOnly WordTypeCodes As IReadOnlyDictionary(Of WordType, Integer) =
        New ReadOnlyDictionary(Of WordType, Integer)(New Dictionary(Of WordType, Integer) From {
            {WordType.Substantive, 3},
            {WordType.Verb, 4},
            {WordType.Adjective, 5},
            {WordType.Simple, 6},
            {WordType.Adverb, 7},
            {WordType.SetPhrase, 8},
            {WordType.Example, 9}
        })

    Private ReadOnly DBConnection As IDataBaseOperation
    Dim m_language As String = "german"

    Sub New(ByVal db As IDataBaseOperation)
        DBConnection = db
    End Sub

    Public Property Language() As String Implements ILocalization.Language
        Get
            Return m_language
        End Get
        Set(ByVal language As String)
            m_language = language
        End Set
    End Property

    Public Function GetText(ByVal value As Integer) As String Implements ILocalization.GetText
        Dim command As String = $"
            SELECT [Text]
              FROM [{Language}]
             WHERE [Field] = {value};"
        ExecuteReader(DBConnection, command)
        If Not DBConnection.DBCursor.Read() Then
            DBConnection.DBCursor.Close()
            Throw New KeyNotFoundException($"No text {value} in the language table {Language}.")
        End If
        Dim ret As String = DBConnection.SecureGetString(0)
        DBConnection.DBCursor.Close()
        Return ret
    End Function

    ''' <summary>
    ''' Returns a list of unique names for available language sets.
    ''' </summary>
    ''' <returns>The list of unique names of languages.</returns>
    Public Function GetLanguageNames() As Collection(Of String) Implements ILocalization.GetLanguageNames
        Dim languages As New Collection(Of String)
        Dim command As String = "
            SELECT [Name]
              FROM [languages]
             ORDER BY [Name];
        "

        ExecuteReader(DBConnection, command)
        While DBConnection.DBCursor.Read
            languages.Add(DBConnection.SecureGetString(0))
        End While
        DBConnection.DBCursor.Close()

        Return languages
    End Function

    ''' <summary>
    ''' Retrieves the current version of a language set from the database.
    ''' </summary>
    ''' <param name="LanguageName">The language identifier</param>
    ''' <returns>The version as stored in the language database.</returns>
    Public Function GetVersionFor(LanguageName As String) As String
        Return GetFieldFor(LanguageName, "Version")
    End Function

    ''' <summary>
    ''' Retrieves the author of a language set from the database.
    ''' </summary>
    ''' <param name="LanguageName">The language identifier</param>
    ''' <returns>The author as stored in the language database.</returns>
    Public Function GetAuthorFor(LanguageName As String) As String
        Return GetFieldFor(LanguageName, "Author")
    End Function

    ''' <summary>
    ''' Returns the language of the given language identifier.
    ''' </summary>
    ''' <param name="LanguageName">The language identifier</param>
    ''' <returns></returns>
    Public Function GetLanguageFor(LanguageName As String) As String
        Return GetFieldFor(LanguageName, "Language")
    End Function

    ''' <summary>
    ''' Returns the name of the database table containing the data for a given language.
    ''' </summary>
    ''' <param name="LanguageName">The language identifier</param>
    ''' <returns>The table name.</returns>
    Public Function GetTableFor(LanguageName As String) As String
        Return GetFieldFor(LanguageName, "Table")
    End Function

    Private Function GetFieldFor(LanguageName As String, Field As String) As String
        Dim command As String = $"
            SELECT [{Field}]
              FROM [languages]
             WHERE [Name] = {DaoTools.GetDBEntry(LanguageName)};
        "
        ExecuteReader(DBConnection, command)
        If Not DBConnection.DBCursor.HasRows Then
            DBConnection.DBCursor.Close()
            Throw New Exception("Wrong language")
        End If
        DBConnection.DBCursor.Read()
        Dim value = DBConnection.SecureGetString(0)
        DBConnection.DBCursor.Close()
        Return value
    End Function

    Public Sub SwitchToLanguage(ByVal name As String) Implements ILocalization.SwitchToLanguage
        Language = GetTableFor(name)
    End Sub
End Class