using System.Collections.ObjectModel;
using AwesomeAssertions;
using Gravo;
using GravoApp.Tests.Support;
using GravoApp.ViewModels.Explorer;
using Moq;
using NUnit.Framework;

namespace GravoApp.Tests.ViewModels.Explorer;

/// <summary>Tests the gojūon ordering of the dictionary branch for the Japanese language.</summary>
public class ExplorerViewModelJapaneseTests
{
    private static readonly string Dictionary = "T" + localization.TREE_DICTIONARY;

    private TempVocabulary _voc = null!;
    private Mock<ILocalization> _loc = null!;

    [SetUp]
    public void SetUp()
    {
        _voc = new TempVocabulary();
        _loc = Fakes.Localization();
        SeedJapanese();
    }

    [TearDown]
    public void TearDown() => _voc.Dispose();

    private ExplorerViewModel Create() => new(_voc.Vocabulary, Fakes.Properties().Object, Fakes.Texts(_loc),
        Fakes.Dialogs().Object, TempVocabulary.MainLanguage);

    private void SeedJapanese()
    {
        _voc.AddWord("あい", "japanese", "あい", "Liebe");
        _voc.AddWord("かき", "japanese", "かき", "Kaki");
        _voc.AddWord("がき", "japanese", "がき", "Schlüssel");
        _voc.AddWord("さし", "japanese", "さし", "Schere");
        _voc.AddWord("たべる", "japanese", "たべる", "essen", WordType.Verb);
        _voc.AddWord("はな", "japanese", "はな", "Nase");
        _voc.AddWord("ばな", "japanese", "ばな", "Banane");
        _voc.AddWord("やま", "japanese", "やま", "Berg");
        _voc.AddWord("わたし", "japanese", "わたし", "ich");
        _voc.AddWord("にほん", "japanese", "にほん", "Japan");
        _voc.AddWord("の", "japanese", "の", "Partikel");
        _voc.AddWord("飲む", "japanese", "飲む", "trinken", reading: "のむ");
    }

    /// <summary>Walks the tree along the titles in <paramref name="path"/> and expands every node on it.</summary>
    private static ExplorerNode Node(ExplorerViewModel vm, params string[] path)
    {
        ObservableCollection<ExplorerNode> nodes = vm.Roots;
        ExplorerNode? node = null;
        foreach (var title in path)
        {
            node = nodes.Single(n => n.Title == title);
            node.IsExpanded = true;
            nodes = node.Children;
        }
        return node!;
    }

    /// <summary>
    /// Ensures the 46 base kana of the gojūon table are all present. Only nodes with entries have an expander.
    /// </summary>
    [Test]
    public void ExpandJapaneseLanguage_ListsThe46BaseKanaWithEntriesOnly()
    {
        var fixture = Node(Create(), Dictionary, "german", "japanese");

        fixture.Children.Select(n => n.Title).Should().Equal(Gojuon.Kana);
        fixture.Children.Should().OnlyContain(n => n.Kind == NodeKind.Letter);
        fixture.Children.Where(n => n.Children.Count > 0).Select(n => n.Title).Should()
            .Equal("あ", "か", "さ", "た", "に", "の", "は", "や", "わ");
    }

    /// <summary>
    /// Ensures that dakuten and handakuten are listed under their base kana in gojūon order.
    /// </summary>
    [Test]
    public void ExpandBaseKana_ListsMainEntriesIncludingDakutenInGojuonOrder()
    {
        var fixture = Node(Create(), Dictionary, "german", "japanese", "か");

        fixture.Children.Select(n => n.Title).Should().Equal("かき", "がき");
        fixture.Children.Should().OnlyContain(n => n.Kind == NodeKind.MainEntry);

        var ha = Node(Create(), Dictionary, "german", "japanese", "は");
        ha.Children.Select(n => n.Title).Should().Equal("はな", "ばな");
    }

    /// <summary>
    /// Ensures that Kanji entries are listed according to their reading together with pure kana entries.
    /// </summary>
    [Test]
    public void ExpandBaseKana_ListsKanaAndReadingEntriesUnderTheSameKana()
    {
        // の holds the kana entry の and the kanji entry 飲む (reading のむ); に holds にほん.
        var no = Node(Create(), Dictionary, "german", "japanese", "の");
        no.Children.Select(n => n.Title).Should().Equal("の", "飲む");

        var ni = Node(Create(), Dictionary, "german", "japanese", "に");
        ni.Children.Select(n => n.Title).Should().Equal("にほん");
    }

    [Test]
    public void SelectJapaneseLanguage_ListsMainEntriesInGojuonOrder()
    {
        var fixture = Create();

        fixture.SelectedNode = Node(fixture, Dictionary, "german", "japanese");
        fixture.Style.Should().Be(ListStyle.Language);
        fixture.Rows.Select(r => r.Word).Should()
            .Equal("あい", "かき", "がき", "さし", "たべる", "にほん", "の", "飲む", "はな", "ばな", "やま", "わたし");
    }

    [Test]
    public void SelectBaseKana_ListsWordsOfTheBaseKanaInGojuonOrder()
    {
        var fixture = Create();

        fixture.SelectedNode = Node(fixture, Dictionary, "german", "japanese", "は");
        fixture.Style.Should().Be(ListStyle.WordEntry);
        fixture.Rows.Select(r => r.Word).Should().Equal("はな", "ばな");
    }

    [Test]
    public void SelectBaseKana_ListsWordsOfTheKanaIncludingReadings()
    {
        var fixture = Create();

        fixture.SelectedNode = Node(fixture, Dictionary, "german", "japanese", "の");
        fixture.Style.Should().Be(ListStyle.WordEntry);
        fixture.Rows.Select(r => r.Word).Should().Equal("の", "飲む");
    }
}
