using Gametest.Logic.Outposts;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests.Outposts;

public class OutpostTextTests
{
    [Theory]
    [InlineData(0, "0.0 cells")]
    [InlineData(6_000, "6.0 cells")]
    [InlineData(11_500, "11.5 cells")]
    [InlineData(3_465, "3.47 cells")]
    [InlineData(35, "0.04 cells")]
    [InlineData(4, "0.0 cells")]
    [InlineData(20_050, "20.05 cells")]
    public void CellsAreToldInCellsAndNotInWattHours(long wh, string words) => Assert.Equal(words, OutpostText.Cells(wh));

    [Theory]
    [InlineData(0, 0, "")]
    [InlineData(450, 0, "ore 450, 18.0 kg")]
    [InlineData(77, 0, "ore 77, 3.1 kg")]
    [InlineData(0, 6_000, "6.0 cells")]
    [InlineData(350, 6_000, "ore 350, 14.0 kg, 6.0 cells")]
    public void WhatOneHasIsOneLine(int ore, long wh, string words) => Assert.Equal(words, OutpostText.PurseLine(ore, wh));

    [Fact]
    public void TheCounterTellsThePriceItsReasonHerCellsAndWhatEDoes()
    {
        Assert.Equal(
            ["THE BUYER gives 60 Wh for one ore", "because her store is empty; she gives 5 less for each 100 she gets", "her cells: 20.0 cells", "E: sell 100 ore for 6.0 cells"],
            OutpostText.Card(OutpostPlace.Counter, new OutpostNow(60, 20_000, 0), 450));
        Assert.Equal(
            ["THE BUYER gives 45 Wh for one ore", "because she has 300 ore lying already: 5 less for each full 100", "her cells: 3.5 cells", "E: sell 77 ore for 3.47 cells"],
            OutpostText.Card(OutpostPlace.Counter, new OutpostNow(45, 3_500, 300), 450));
    }

    [Theory]
    [InlineData(35, 450, "her cells are gone: she does not buy")]
    [InlineData(3_500, 0, "you carry no ore")]
    public void TheCounterSaysWhyNothingCanBeSold(long treasury, int ore, string last) =>
        Assert.Equal(last, OutpostText.Card(OutpostPlace.Counter, new OutpostNow(45, treasury, 300), ore)[^1]);

    [Fact]
    public void NowhereThereIsNoCard()
    {
        Assert.Empty(OutpostText.Card(OutpostPlace.None, new OutpostNow(60, 20_000, 0), 1));
        Assert.Empty(OutpostText.Card(OutpostPlace.Counter, null, 1));
        Assert.Null(OutpostText.Press(OutpostPlace.None));
        Assert.Equal(new SellOre(), OutpostText.Press(OutpostPlace.Counter));
    }

    [Fact]
    public void EveryAnswerHasWords()
    {
        foreach (var what in Enum.GetValues<ToldWhat>().Where(w => w != ToldWhat.None))
        {
            Assert.NotEqual("", OutpostText.Line(new Told((byte)what)));
        }

        Assert.Equal("sold 100 ore for 5.5 cells", OutpostText.Line(new Told((byte)ToldWhat.Sold, 100, 5_500)));
        Assert.Equal("outpost: player 3 sold 100 ore for 5.5 cells", OutpostText.LogLine(3, new Told((byte)ToldWhat.Sold, 100, 5_500)));
    }

    [Fact]
    public void TheMessagesGoAndComeBack()
    {
        Assert.Equal(new SellOre(), Codec.Decode(Codec.Encode(new SellOre())));
        Assert.Equal(new OutpostNow(45, 3_500, 300), Codec.Decode(Codec.Encode(new OutpostNow(45, 3_500, 300))));
        Assert.Equal(new Told(6, 100, 5_500), Codec.Decode(Codec.Encode(new Told(6, 100, 5_500))));
        var backpack = (BackpackNow)Codec.Decode(Codec.Encode(new BackpackNow([], 0, Ore: 450, CellsWh: 6_000)));
        Assert.Equal((450, 6_000L), (backpack.Ore, backpack.CellsWh));
    }
}
