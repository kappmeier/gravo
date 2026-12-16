Imports System.Data.Common
Imports System.IO
Imports AwesomeAssertions
Imports Gravo
Imports Gravo.Properties
Imports Microsoft.Data.Sqlite
Imports Moq
Imports NUnit.Framework

<TestFixture>
Public Class ManagementDaoTests
    Private Const STANDARD_FIELDS = "[MainIndex], [Word], [Pre], [Post], " &
        "[WordType], [Meaning], [TargetLanguageInfo], [Irregular]"

    Private ReadOnly ResourceFile As String = "test-data-management.s3db"
    Private ReadOnly IllegalResourceFile As String = "test-data-meta.s3db"
    Private _managementDao As ManagementDao
    Private _tempDb As String
    Private _db As IDataBaseOperation
    Private _realDb As IDataBaseOperation
    Private _tempRealDb As String

    <SetUp>
    Public Sub Setup()
        _tempDb = Path.GetTempFileName
        File.Copy(DaoUtils.GetSqliteResource(ResourceFile), _tempDb, True)

        _db = New SQLiteDataBaseOperation()
        _db.Open(_tempDb)

        _managementDao = New ManagementDao(_db)
    End Sub

    <TearDown>
    Public Sub CleanUp()
        _db.Close()

        File.Delete(_tempDb)

        If _realDb IsNot Nothing Then
            _realDb.Close()
            File.Delete(_tempRealDb)
            _realDb = Nothing
        End If
    End Sub

    <Test>
    Public Sub LatestSchemaVersion_NonInitialized_Works()
        Dim emptyDb As IDataBaseOperation = PropertiesDaoTests.CreateEmptyTestDb

        Dim fixture = New ManagementDao(emptyDb)

        fixture.IsSchemaVersionUpToDate().Should.BeFalse()
    End Sub

    <Test>
    Public Sub LatestSchemaVersion_Returns_Correct()
        Dim emptyDb As IDataBaseOperation = PropertiesDaoTests.CreateEmptyTestDb()

        Dim fixture = New ManagementDao(emptyDb)
        fixture.Initialize()

        Dim lastIndex = fixture.supportedVersions.Length - 1
        For Each version As Properties.DbSchemaVersion In fixture.supportedVersions.Take(lastIndex)
            fixture.IsSchemaVersionUpToDate().Should.BeFalse()
            fixture.UpdateDatabaseSingle()
        Next version
        fixture.IsSchemaVersionUpToDate().Should.BeTrue()
    End Sub

    <Test>
    Public Sub ComplexUpdate_Returns_Correct()
        _managementDao.IsSchemaUpdateComplex(ManagementDao.DB_VERSION_1_0).Should.BeFalse()
        _managementDao.IsSchemaUpdateComplex(ManagementDao.DB_VERSION_1_1).Should.BeFalse()
        _managementDao.IsSchemaUpdateComplex(ManagementDao.DB_VERSION_1_2).Should.BeFalse()
        _managementDao.IsSchemaUpdateComplex(ManagementDao.DB_VERSION_1_3).Should.BeFalse()
        _managementDao.IsSchemaUpdateComplex(ManagementDao.DB_VERSION_1_4).Should.BeTrue()
        _managementDao.IsSchemaUpdateComplex(ManagementDao.DB_VERSION_1_5).Should.BeFalse()
        _managementDao.IsSchemaUpdateComplex(ManagementDao.DB_VERSION_1_6).Should.BeTrue()
        _managementDao.IsSchemaUpdateComplex(ManagementDao.DB_VERSION_1_7).Should.BeFalse()
        _managementDao.IsSchemaUpdateComplex(ManagementDao.DB_VERSION_2_0).Should.BeFalse()
        _managementDao.IsSchemaUpdateComplex(ManagementDao.DB_VERSION_2_1).Should.BeFalse()
    End Sub

    <Test>
    Public Sub ComplexUpdate_Throws_ForUnknownVersions()
        Assert.Throws(Of IllegalVersionException)(
            Sub() _managementDao.IsSchemaUpdateComplex(New Properties.DbSchemaVersion(9, 9, New Date(), "")))
    End Sub

    <Test>
    Public Sub Initialize_WithEmpty_Initializes()
        Dim emptyDb As IDataBaseOperation = PropertiesDaoTests.CreateEmptyTestDb()

        Dim fixture = New ManagementDao(emptyDb)

        fixture.Initialize()

        Dim result As Boolean = emptyDb.TableExists("DBVersion")
        result.Should().BeTrue()

        fixture.GetCurrentSchemaVersion.Should.Be(ManagementDao.DB_VERSION_1_0)
    End Sub

    <Test>
    Public Sub Initialize_WithNonEmpty_Fails()
        Assert.Throws(Of IllegalVersionException)(Sub() _managementDao.Initialize())
    End Sub

    <Test>
    Public Sub UpdateVersion_WithIllegalData_Throws()
        Dim illegalDb As IDataBaseOperation = CreateIllegalDb()
        Dim fixture As ManagementDao = New ManagementDao(illegalDb)
        Assert.Throws(Of IllegalVersionException)(Sub() fixture.UpdateDatabaseSchemaVersion())

        CloseIllegalDb(illegalDb)
    End Sub

    Private NotInheritable Class FixedVersionManagementDao
        Inherits ManagementDao

        Private ReadOnly version As DbSchemaVersion

        Public Sub New(version As DbSchemaVersion)
            MyBase.New(New Mock(Of IDataBaseOperation)(MockBehavior.Strict).Object)
            Me.version = version
        End Sub

        Shadows Function GetNextSchemaVersion() As DbSchemaVersion
            Return version
        End Function

        Shadows Function GetCurrentSchemaVersion() As DbSchemaVersion
            Return version
        End Function
    End Class

    <Test>
    Public Sub UpdateVersion_WithLatestSchemaVersion_DoesNotUpdate()
        Dim mockedDb = New Mock(Of IDataBaseOperation)(MockBehavior.Strict)
        Dim mockDbDataReader = New Mock(Of DbDataReader)(MockBehavior.Strict)

        mockedDb.Setup(Function(x) x.ExecuteReader("
                SELECT [Version], [Date], [Description]
                  FROM DBVersion
            ", Array.Empty(Of Object))).Returns(mockDbDataReader.Object)
        mockedDb.Setup(Function(x) x.DBCursor()).Returns(mockDbDataReader.Object)
        mockDbDataReader.SetupSequence(Function(x) x.Read()).Returns(True).Returns(False)

        mockedDb.Setup(Function(x) x.SecureGetString(0)) _
            .Returns(ManagementDao.DB_VERSION_2_1.Major & "." & ManagementDao.DB_VERSION_2_1.Minor)
        mockedDb.Setup(Function(x) x.SecureGetDateTime(1)) _
            .Returns(ManagementDao.DB_VERSION_2_1.Introduction)
        mockedDb.Setup(Function(x) x.SecureGetString(2)) _
            .Returns(ManagementDao.DB_VERSION_2_1.Description)

        mockDbDataReader.Setup(Sub(x) x.Close())

        Dim fixture As ManagementDao = New ManagementDao(mockedDb.Object)
        fixture.UpdateDatabaseSchemaVersion()
    End Sub

    <Test>
    Public Sub UpdateVersion_WithEmtpyVersion_Throws()
        Dim emptyDb As IDataBaseOperation = PropertiesDaoTests.CreateEmptyTestDb()

        Dim fixture = New ManagementDao(emptyDb)

        Assert.Throws(Of IllegalVersionException)(Sub() fixture.UpdateDatabaseSchemaVersion())
    End Sub

    <Test>
    Public Sub UpdateVersion_Updates_ToLatest()
        Dim testDb As IDataBaseOperation = PropertiesDaoTests.CreateEmptyTestDb()
        Dim fixture = New ManagementDao(testDb)
        fixture.Initialize()

        fixture.UpdateDatabaseSchemaVersion()

        AssertTableExists(testDb, "DBVersion")

        fixture.GetCurrentSchemaVersion.Should.Be(ManagementDao.DB_VERSION_2_1)
        fixture.IsSchemaVersionUpToDate().Should.BeTrue()
        testDb.Close()
    End Sub

    Private Shared Sub AssertTableExists(db As IDataBaseOperation, table As String)
        Dim result As Boolean = db.TableExists(table)
        result.Should().BeTrue()
    End Sub

    <Test>
    Public Sub Latest_Returns_LatestSchemaVersion()
        _managementDao.LatestSchemaVersion.Should.Be(ManagementDao.DB_VERSION_2_1)
    End Sub

    <Test>
    Public Sub CurrentVersion_Returns_CurrentVersion()
        _managementDao.GetCurrentSchemaVersion.Should.Be(ManagementDao.DB_VERSION_1_0)
    End Sub

    <Test>
    Public Sub Next_Returns_Next()
        _managementDao.GetNextSchemaVersion.Should.Be(ManagementDao.DB_VERSION_1_1)
    End Sub

    <Test>
    Public Sub Next_WithIllegalData_Throws()
        Dim illegalDb As IDataBaseOperation = CreateIllegalDb()
        Dim fixture As ManagementDao = New ManagementDao(illegalDb)
        Assert.Throws(Of IllegalVersionException)(Sub() fixture.GetNextSchemaVersion())

        CloseIllegalDb(illegalDb)
    End Sub

    ''' <summary>
    ''' Tests that a version row with a different description text is still recognized: version identity is determined
    ''' by major.minor version, not the description text.
    ''' </summary>
    <Test>
    Public Sub VersionRowWithDifferentDescription_StillSupported()
        Dim testDb As IDataBaseOperation = PropertiesDaoTests.CreateEmptyTestDb()
        Dim fixture = New ManagementDao(testDb)
        fixture.Initialize()
        fixture.UpdateDatabaseSchemaVersion()

        testDb.ExecuteNonQuery("
            UPDATE [DBVersion]
               SET [Description] = 'Some alternative description for the main index'
             WHERE [Version] = '2.01'
        ", Array.Empty(Of Object)())

        fixture.GetCurrentSchemaVersion.Should().Be(ManagementDao.DB_VERSION_2_1)
        fixture.IsSchemaVersionUpToDate().Should.BeTrue()
        fixture.GetNextSchemaVersion.Should().BeNull()
        fixture.UpdateDatabaseSchemaVersion()
        testDb.Close()
    End Sub

    <Test>
    Public Sub CreateNew_Creates_AllDataUpdated()
        Dim newDataBase = Path.GetTempFileName
        ManagementDao.CreateNewVocabularyDatabase(newDataBase)

        Dim NewDbConnection = New SQLiteDataBaseOperation()
        NewDbConnection.Open(newDataBase)
    End Sub

    <Test>
    Public Sub Reorganize_Runs_WithoutErrors()
        Dim realDataBaseResource = "test-data.s3db"

        Dim tempRealDataBase = Path.GetTempFileName
        File.Copy(DaoUtils.GetSqliteResource(realDataBaseResource), tempRealDataBase, True)

        Dim realDataBase As IDataBaseOperation = New SQLiteDataBaseOperation()
        realDataBase.Open(tempRealDataBase)

        Dim fixture = New ManagementDao(realDataBase)

        fixture.Reorganize()
    End Sub

    <Test>
    Public Sub Reorganize_LaterRepairFails_ChangesNothing()
        Dim fixture As ManagementDao = OpenRealDataBaseCopy()

        ' a card without a word, deleted by the first repair
        ExecuteNonQuery(_realDb, "
            INSERT INTO Cards ([Index], [TestInterval], [Counter], [LastDate], [TestIntervalMain], [CounterMain])
            VALUES (9999, 8, 3, '2021-12-24', 5, 2)
        ")

        ' every word in the fixture has no card, so the second repair inserts into Cards
        ExecuteNonQuery(_realDb, DaoUtils.FailWriteInsertTrigger("Cards"))

        Dim act As Action = Sub() fixture.Reorganize()

        act.Should.Throw(Of SqliteException)()
        CardCount(9999).Should.Be(1)
    End Sub

    Private Function CardCount(index As Integer) As Integer
        _realDb.ExecuteReader("
            SELECT COUNT(*)
              FROM Cards
             WHERE [Index] = ?
        ", CStr(index))
        CardCount = _realDb.ReadSingleInt32()
    End Function

    <Test>
    Public Sub UpdateDatabaseSingle_1_4To1_5_TransfersMarkedFlagToGroupTable()
        Dim testDb As IDataBaseOperation = PropertiesDaoTests.CreateEmptyTestDb()
        Dim fixture = New ManagementDao(testDb)
        fixture.Initialize()

        For updateCount As Integer = 1 To 4
            fixture.UpdateDatabaseSingle()
        Next updateCount
        fixture.GetCurrentSchemaVersion.Should.Be(ManagementDao.DB_VERSION_1_4)

        testDb.ExecuteNonQuery("
            INSERT INTO Groups ([GroupName], [GroupSubName], [GroupTable])
            VALUES ('G', 'S', 'UpgradeGroup01')
        ", Array.Empty(Of Object))
        testDb.ExecuteNonQuery("
            CREATE TABLE [UpgradeGroup01] ([WordIndex] INT NOT NULL)
        ", Array.Empty(Of Object))
        testDb.ExecuteNonQuery("
            INSERT INTO [UpgradeGroup01] ([WordIndex])
            VALUES (1)
        ", Array.Empty(Of Object))
        testDb.ExecuteNonQuery("
            INSERT INTO [UpgradeGroup01] ([WordIndex])
            VALUES (2)
        ", Array.Empty(Of Object))

        testDb.ExecuteNonQuery($"
            INSERT INTO [DictionaryWords] ({STANDARD_FIELDS}, [Marked])
            VALUES (1, 'word1', NULL, NULL, 0, 'meaning1', NULL, 0, 1)
        ", Array.Empty(Of Object))
        testDb.ExecuteNonQuery($"
            INSERT INTO [DictionaryWords] ({STANDARD_FIELDS}, [Marked])
            VALUES (1, 'word2', NULL, NULL, 0, 'meaning2', NULL, 0, 0)
        ", Array.Empty(Of Object))

        fixture.UpdateDatabaseSingle()

        fixture.GetCurrentSchemaVersion.Should.Be(ManagementDao.DB_VERSION_1_5)

        Dim command As String = "
            SELECT [Marked]
              FROM [UpgradeGroup01]
             WHERE [WordIndex] = ?
        "

        testDb.ExecuteReader(command, "1")
        testDb.DBCursor.Read()
        Dim markedFirst As Boolean = testDb.SecureGetBool(0)
        testDb.DBCursor.Close()
        markedFirst.Should.BeTrue()

        testDb.ExecuteReader(command, "2")
        testDb.DBCursor.Read()
        Dim markedSecond As Boolean = testDb.SecureGetBool(0)
        testDb.DBCursor.Close()
        markedSecond.Should.BeFalse()
    End Sub

    Private Function OpenRealDataBaseCopy() As ManagementDao
        Dim realDataBaseResource = "test-data.s3db"

        _tempRealDb = Path.GetTempFileName
        File.Copy(DaoUtils.GetSqliteResource(realDataBaseResource), _tempRealDb, True)

        _realDb = New SQLiteDataBaseOperation()
        _realDb.Open(_tempRealDb)

        Return New ManagementDao(_realDb)
    End Function

    <Test>
    Public Sub CopyGlobalCardsToGroups_CopiesCardColumnsToEveryGroupRow()
        Dim fixture As ManagementDao = OpenRealDataBaseCopy()

        _realDb.ExecuteNonQuery("
            INSERT INTO Groups ([GroupName], [GroupSubName], [GroupTable])
            VALUES ('G', 'S', 'GroupTest-Example01')
        ", Array.Empty(Of Object))
        _realDb.ExecuteNonQuery("
            INSERT INTO Cards ([Index], [TestInterval], [Counter], [LastDate], [TestIntervalMain], [CounterMain])
            VALUES (1, 8, 3, '2021-12-24', 5, 2)
        ", Array.Empty(Of Object))
        _realDb.ExecuteNonQuery("
            INSERT INTO Cards ([Index], [TestInterval], [Counter], [LastDate], [TestIntervalMain], [CounterMain])
            VALUES (2, 16, 4, '2020-01-02', 6, 3)
        ", Array.Empty(Of Object))
        _realDb.ExecuteNonQuery("
            INSERT INTO Cards ([Index], [TestInterval], [Counter], [LastDate], [TestIntervalMain], [CounterMain])
            VALUES (29, 2, 1, '2019-06-30', 1, 1)
        ", Array.Empty(Of Object))

        fixture.CopyGlobalCardsToGroups()

        AssertGroupCardColumns(1, 8, 3, "2021-12-24", 5, 2)
        AssertGroupCardColumns(2, 16, 4, "2020-01-02", 6, 3)
        AssertGroupCardColumns(29, 2, 1, "2019-06-30", 1, 1)
    End Sub

    <Test>
    Public Sub CopyGlobalCardsToGroups_LeavesMarkedAndExampleUntouched()
        Dim fixture As ManagementDao = OpenRealDataBaseCopy()

        _realDb.ExecuteNonQuery("
            INSERT INTO Groups ([GroupName], [GroupSubName], [GroupTable])
            VALUES ('G', 'S', 'GroupTest-Example01')
        ", Array.Empty(Of Object))
        _realDb.ExecuteNonQuery("
            INSERT INTO Cards ([Index], [TestInterval], [Counter], [LastDate], [TestIntervalMain], [CounterMain])
            VALUES (1, 8, 3, '2021-12-24', 5, 2)
        ", Array.Empty(Of Object))
        _realDb.ExecuteNonQuery("
            INSERT INTO Cards ([Index], [TestInterval], [Counter], [LastDate], [TestIntervalMain], [CounterMain])
            VALUES (2, 16, 4, '2020-01-02', 6, 3)
        ", Array.Empty(Of Object))
        _realDb.ExecuteNonQuery("
            INSERT INTO Cards ([Index], [TestInterval], [Counter], [LastDate], [TestIntervalMain], [CounterMain])
            VALUES (29, 2, 1, '2019-06-30', 1, 1)
        ", Array.Empty(Of Object))

        fixture.CopyGlobalCardsToGroups()

        AssertMarkedAndExample(2, True, "An example.")
        AssertMarkedAndExample(29, False, "")
    End Sub

    <Test>
    Public Sub CopyGlobalCardsToGroups_NoGroups_IsNoOp()
        Dim fixture As ManagementDao = OpenRealDataBaseCopy()

        fixture.CopyGlobalCardsToGroups()

        AssertGroupCardColumns(1, 4, 4, "2019-04-19", 1, 1)
    End Sub

    <Test>
    Public Sub CopyGlobalCardsToGroups_WordWithoutCard_LeavesThatRowUntouched()
        Dim fixture As ManagementDao = OpenRealDataBaseCopy()

        _realDb.ExecuteNonQuery("
            INSERT INTO Groups ([GroupName], [GroupSubName], [GroupTable])
            VALUES ('G', 'S', 'GroupTest-Example01')
        ", Array.Empty(Of Object))
        _realDb.ExecuteNonQuery("
            INSERT INTO Cards ([Index], [TestInterval], [Counter], [LastDate], [TestIntervalMain], [CounterMain])
            VALUES (1, 8, 3, '2021-12-24', 5, 2)
        ", Array.Empty(Of Object))
        _realDb.ExecuteNonQuery("
            INSERT INTO Cards ([Index], [TestInterval], [Counter], [LastDate], [TestIntervalMain], [CounterMain])
            VALUES (2, 16, 4, '2020-01-02', 6, 3)
        ", Array.Empty(Of Object))

        fixture.CopyGlobalCardsToGroups()

        AssertGroupCardColumns(1, 8, 3, "2021-12-24", 5, 2)
        AssertGroupCardColumns(2, 16, 4, "2020-01-02", 6, 3)
        AssertGroupCardColumns(29, 1, 1, "1900-01-01", 1, 1)
    End Sub

    <Test>
    Public Sub CopyGlobalCardsToGroups_LastDateWithTime_StoresTheDateOnly()
        Dim fixture As ManagementDao = OpenRealDataBaseCopy()
        _realDb.ExecuteNonQuery("
                INSERT INTO Groups ([GroupName], [GroupSubName], [GroupTable])
                VALUES ('G', 'S', 'GroupTest-Example01')
            ",
            Array.Empty(Of Object))
        _realDb.ExecuteNonQuery("
                INSERT INTO Cards ([Index], [TestInterval], [Counter], [LastDate], [TestIntervalMain], [CounterMain])
                VALUES (1, 8, 3, '2021-12-24 13:45:00', 5, 2)
            ",
            Array.Empty(Of Object))

        fixture.CopyGlobalCardsToGroups()

        AssertGroupCardColumns(1, 8, 3, "2021-12-24", 5, 2)
    End Sub

    <Test>
    Public Sub CopyGlobalCardsToGroups_GroupFails_NoChanges()
        Dim fixture As ManagementDao = OpenRealDataBaseCopy()

        _realDb.ExecuteNonQuery("
            INSERT INTO Groups ([GroupName], [GroupSubName], [GroupTable])
            VALUES ('G', 'S', 'GroupTest-Example01')
        ", Array.Empty(Of Object))
        _realDb.ExecuteNonQuery("
            INSERT INTO Cards ([Index], [TestInterval], [Counter], [LastDate], [TestIntervalMain], [CounterMain])
            VALUES (1, 8, 3, '2021-12-24', 5, 2)
        ", Array.Empty(Of Object))
        _realDb.ExecuteNonQuery("
            INSERT INTO Cards ([Index], [TestInterval], [Counter], [LastDate], [TestIntervalMain], [CounterMain])
            VALUES (4, 16, 4, '2020-01-02', 6, 3)
        ", Array.Empty(Of Object))

        Dim groupsDao As New GroupsDao(_realDb)
        groupsDao.AddGroup("H", "Unit 1")
        Dim secondGroup = groupsDao.GetAllGroups().Last()
        Dim word4 As New GroupDaoTests.MockWordEntry(4, "word4", "", "", WordType.Verb, "test", "", False)
        Dim groupDao As New GroupDao(_realDb)
        groupDao.Add(secondGroup, word4, False, "")

        ExecuteNonQuery(_realDb, DaoUtils.FailWriteUpdateTrigger(secondGroup.Table))

        Dim before = ReadGroupCardColumns(1)

        Dim act As Action = Sub() fixture.CopyGlobalCardsToGroups()

        act.Should.Throw(Of SqliteException)()
        ReadGroupCardColumns(1).Should.BeEquivalentTo(before)
    End Sub

    Private Function ReadGroupCardColumns(wordIndex As Integer) As Object()
        _realDb.ExecuteReader("
            SELECT [TestInterval], [Counter], [LastDate], [TestIntervalMain], [CounterMain]
              FROM [GroupTest-Example01]
             WHERE [WordIndex] = ?
        ", CStr(wordIndex))
        _realDb.DBCursor.Read()
        Dim values = New Object() {
            _realDb.SecureGetInt32(0), _realDb.SecureGetInt32(1), _realDb.SecureGetString(2),
            _realDb.SecureGetInt32(3), _realDb.SecureGetInt32(4)}
        _realDb.DBCursor.Close()

        Return values
    End Function

    ''' <summary>
    ''' Successful update of a 1.6 database with a populated group table to 1.7. The new NOT NULL columns need defaults
    ''' and the global card values are copied into the group afterwards.
    ''' </summary>
    <Test>
    Public Sub UpdateTo1_7_AddsTheCardColumnsToExistingGroupTables()
        Dim testDb As IDataBaseOperation = PropertiesDaoTests.CreateEmptyTestDb()
        Dim fixture = BuildVersion16WithGroupTable(testDb)
        fixture.GetCurrentSchemaVersion.Should.Be(ManagementDao.DB_VERSION_1_6)

        testDb.ExecuteNonQuery("
                INSERT INTO [GroupTest01] ([WordIndex], [Marked])
                VALUES (1, 0)
            ",
            Array.Empty(Of Object))
        testDb.ExecuteNonQuery("
                INSERT INTO [Cards] ([Index], [TestInterval], [Counter], [LastDate], [TestIntervalMain], [CounterMain])
                VALUES (1, 4, 2, '2007-01-01', 8, 3)
            ",
            Array.Empty(Of Object))

        fixture.UpdateDatabaseSingle()

        fixture.GetCurrentSchemaVersion.Should.Be(ManagementDao.DB_VERSION_1_7)

        Dim command As String = $"
            SELECT [Example], [TestInterval], [Counter], [LastDate], [TestIntervalMain], [CounterMain]
              FROM [GroupTest01]
             WHERE [WordIndex] = ?
        "

        testDb.ExecuteReader(command, "1")
        testDb.DBCursor.Read()
        Dim example As String = testDb.SecureGetString(0)
        Dim testInterval As Integer = testDb.SecureGetInt32(1)
        Dim counter As Integer = testDb.SecureGetInt32(2)
        Dim lastDate As String = testDb.SecureGetString(3)
        Dim testIntervalMain As Integer = testDb.SecureGetInt32(4)
        Dim counterMain As Integer = testDb.SecureGetInt32(5)
        testDb.DBCursor.Close()

        example.Should.Be("")
        testInterval.Should.Be(4)
        counter.Should.Be(2)
        lastDate.Should.Be("2007-01-01")
        testIntervalMain.Should.Be(8)
        counterMain.Should.Be(3)
    End Sub

    <Test>
    Public Sub UpdateTo1_7_GroupWordWithoutCard_KeepsTheColumnDefaults()
        Dim testDb As IDataBaseOperation = PropertiesDaoTests.CreateEmptyTestDb()
        Dim fixture = BuildVersion16WithGroupTable(testDb)
        testDb.ExecuteNonQuery("
                INSERT INTO [GroupTest01] ([WordIndex], [Marked])
                VALUES (2, 0)
            ",
            Array.Empty(Of Object))

        fixture.UpdateDatabaseSingle()

        fixture.GetCurrentSchemaVersion.Should.Be(ManagementDao.DB_VERSION_1_7)
        Dim command As String = $"
            SELECT [Example], [TestInterval], [Counter], [LastDate], [TestIntervalMain], [CounterMain]
              FROM [GroupTest01]
             WHERE [WordIndex] = ?
        "
        testDb.ExecuteReader(command, "2")
        testDb.DBCursor.Read()
        testDb.SecureGetString(0).Should.Be("")
        testDb.SecureGetInt32(1).Should.Be(1)
        testDb.SecureGetInt32(2).Should.Be(1)
        testDb.SecureGetString(3).Should.Be("1900-01-01")
        testDb.SecureGetInt32(4).Should.Be(1)
        testDb.SecureGetInt32(5).Should.Be(1)
        testDb.DBCursor.Close()
    End Sub

    <Test>
    Public Sub UpdateTo1_7_UnsupportedWordType_BecomesSimple()
        Dim testDb As IDataBaseOperation = PropertiesDaoTests.CreateEmptyTestDb()
        Dim fixture = BuildVersion16WithGroupTable(testDb)
        testDb.ExecuteNonQuery($"
                INSERT INTO [DictionaryWords] ({STANDARD_FIELDS})
                VALUES (1, 'odd', '', '', 9, 'm', '', 0)
            ",
            Array.Empty(Of Object))

        fixture.UpdateDatabaseSingle()

        testDb.ExecuteReader("
            SELECT [WordType]
              FROM [DictionaryWords]
             WHERE [Word] = ?
        ", New List(Of Object) From {"odd"})
        testDb.DBCursor.Read()
        testDb.SecureGetInt32(0).Should.Be(CInt(WordType.Simple))
        testDb.DBCursor.Close()
    End Sub

    <Test>
    Public Sub UpdateVersion_From1_7_AddsReadingColumnAndKeepsData()
        Dim testDb As IDataBaseOperation = PropertiesDaoTests.CreateEmptyTestDb()
        Dim fixture = New ManagementDao(testDb)
        fixture.Initialize()
        For i As Integer = 1 To 7
            fixture.UpdateDatabaseSingle()
        Next
        fixture.GetCurrentSchemaVersion.Should.Be(ManagementDao.DB_VERSION_1_7)

        testDb.ExecuteNonQuery("
            INSERT INTO [DictionaryMain] ([WordEntry], [LanguageName], [MainLanguage])
            VALUES ('test', 'japanese', 'german')
        ", Array.Empty(Of Object))
        testDb.ExecuteNonQuery($"
            INSERT INTO [DictionaryWords] ({STANDARD_FIELDS})
            VALUES (1, '食べる', '', '', 1, 'essen', '', 0)
        ", Array.Empty(Of Object))

        fixture.UpdateDatabaseSchemaVersion()

        fixture.IsSchemaVersionUpToDate().Should.BeTrue()
        fixture.GetCurrentSchemaVersion.Should.Be(ManagementDao.DB_VERSION_2_1)

        Dim columns As New List(Of String)
        testDb.ExecuteReader("PRAGMA table_info([DictionaryWords])")
        While testDb.DBCursor.Read()
            columns.Add(testDb.SecureGetString(1))
        End While
        testDb.DBCursor.Close()
        columns.Should().Contain("Reading")

        testDb.ExecuteReader("SELECT [Word], [Reading] FROM [DictionaryWords]")
        testDb.DBCursor.Read()
        testDb.SecureGetString(0).Should().Be("食べる")
        testDb.SecureGetString(1).Should().Be("")
        testDb.DBCursor.Close()
        testDb.Close()
    End Sub

    ''' <summary>
    ''' Tests that the update to 2.1 creates the index on DictionaryWords.MainIndex.
    ''' </summary>
    <Test>
    Public Sub UpdateVersion_From2_0_AddsMainIndexIndex()
        Dim testDb As IDataBaseOperation = PropertiesDaoTests.CreateEmptyTestDb()
        Dim fixture = New ManagementDao(testDb)
        fixture.Initialize()

        ' walk the update chain up to 2.0
        For i As Integer = 1 To 8
            fixture.UpdateDatabaseSingle()
        Next
        fixture.GetCurrentSchemaVersion.Should().Be(ManagementDao.DB_VERSION_2_0)

        fixture.UpdateDatabaseSingle()
        fixture.GetCurrentSchemaVersion.Should().Be(ManagementDao.DB_VERSION_2_1)

        testDb.ExecuteReader("
            SELECT [name]
              FROM [sqlite_master]
             WHERE [type] = 'index' AND [name] = 'MainIndex'
        ")
        testDb.DBCursor.Read().Should().BeTrue()
        testDb.DBCursor.Close()
        testDb.Close()
    End Sub

    ''' <summary>
    ''' Tests that a failing update properly rolls back to the previous version.
    ''' </summary>
    <Test>
    Public Sub UpdateDatabaseSingle_FailingUpdate_LeavesTheOldVersionWithoutLeftovers()
        Dim testDb As IDataBaseOperation = PropertiesDaoTests.CreateEmptyTestDb()
        
        Dim fixture = BuildVersion16WithGroupTable(testDb)
        
        ' A card without the main language columns will fail during copy into the NOT NULL columns of 1.7.
        testDb.ExecuteNonQuery("
                INSERT INTO [Cards] ([Index], [TestInterval], [Counter], [LastDate])
                VALUES (1, 1, 1, '2007-01-01')
            ",
            Array.Empty(Of Object))
        Assert.Throws(Of SqliteException)(Sub() fixture.UpdateDatabaseSingle())

        fixture.GetCurrentSchemaVersion.Should.Be(ManagementDao.DB_VERSION_1_6)
        testDb.TableExists("CardsCopy").Should.BeFalse()
        Assert.Throws(Of SqliteException)(Sub() fixture.UpdateDatabaseSingle()).Message.Should.Contain("NOT NULL")
    End Sub

    Private Shared Function BuildVersion16WithGroupTable(testDb As IDataBaseOperation) As ManagementDao
        Dim fixture = New ManagementDao(testDb)
        fixture.Initialize()

        For updateCount As Integer = 1 To 6
            fixture.UpdateDatabaseSingle()
        Next updateCount

        testDb.ExecuteNonQuery("
                INSERT INTO [Groups] ([GroupName], [GroupSubName], [GroupTable])
                VALUES ('Test', 'Unit', 'GroupTest01')
            ",
            Array.Empty(Of Object))
        testDb.ExecuteNonQuery("
                CREATE TABLE [GroupTest01] (
                    [Index]     INTEGER PRIMARY KEY AUTOINCREMENT,
                    [WordIndex] LONG    NOT NULL,
                    [Marked]    BIT
                )
            ",
            Array.Empty(Of Object))

        Return fixture
    End Function

    Private Sub AssertGroupCardColumns(wordIndex As Integer, expectedTestInterval As Integer, expectedCounter As Integer, expectedLastDate As String, expectedTestIntervalMain As Integer, expectedCounterMain As Integer)
        _realDb.ExecuteReader("
            SELECT [TestInterval], [Counter], [LastDate], [TestIntervalMain], [CounterMain]
              FROM [GroupTest-Example01]
             WHERE [WordIndex] = ?
        ", CStr(wordIndex))
        _realDb.DBCursor.Read()
        Dim testInterval As Integer = _realDb.SecureGetInt32(0)
        Dim counter As Integer = _realDb.SecureGetInt32(1)
        Dim lastDate As String = _realDb.SecureGetString(2)
        Dim testIntervalMain As Integer = _realDb.SecureGetInt32(3)
        Dim counterMain As Integer = _realDb.SecureGetInt32(4)
        _realDb.DBCursor.Close()

        testInterval.Should.Be(expectedTestInterval)
        counter.Should.Be(expectedCounter)
        lastDate.Should.Be(expectedLastDate)
        testIntervalMain.Should.Be(expectedTestIntervalMain)
        counterMain.Should.Be(expectedCounterMain)
    End Sub

    Private Sub AssertMarkedAndExample(wordIndex As Integer, expectedMarked As Boolean, expectedExample As String)
        _realDb.ExecuteReader("
            SELECT [Marked], [Example]
              FROM [GroupTest-Example01]
             WHERE [WordIndex] = ?
        ", CStr(wordIndex))
        _realDb.DBCursor.Read()
        Dim marked As Boolean = _realDb.SecureGetBool(0)
        Dim example As String = _realDb.SecureGetString(1)
        _realDb.DBCursor.Close()

        marked.Should.Be(expectedMarked)
        example.Should.Be(expectedExample)
    End Sub

    Private Function CreateIllegalDb() As SQLiteDataBaseOperation
        Dim tempIllegalDb = Path.GetTempFileName
        File.Copy(DaoUtils.GetSqliteResource(IllegalResourceFile), tempIllegalDb, True)

        CreateIllegalDb = New SQLiteDataBaseOperation()
        CreateIllegalDb.Open(tempIllegalDb)
    End Function

    Private Shared Sub CloseIllegalDb(illegalDb As IDataBaseOperation)
        illegalDb.Close()
    End Sub
End Class
