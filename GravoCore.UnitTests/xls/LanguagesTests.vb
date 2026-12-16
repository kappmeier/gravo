Imports AwesomeAssertions
Imports Gravo
Imports NUnit.Framework

''' <summary>
''' Tests the GravoCore/xls/Languages.vb module.
''' </summary>
<TestFixture>
Public Class LanguagesTests

    <Test>
    Public Sub IsJapanese_MatchesJapaneseOnly()
        Languages.IsJapanese("japanese").Should().BeTrue()
        Languages.IsJapanese(" Japanese ").Should().BeTrue()
        Languages.IsJapanese("JAPANESE").Should().BeTrue()
        Languages.IsJapanese("english").Should().BeFalse()
        Languages.IsJapanese("").Should().BeFalse()
        Languages.IsJapanese(Nothing).Should().BeFalse()
    End Sub
End Class
