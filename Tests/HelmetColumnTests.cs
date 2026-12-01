using BetterTacticalDevicesHandling.Client.Wheel;

namespace BetterTacticalDevicesHandling.Tests;

public class HelmetColumnTests
{
    private const float StepY = HelmetColumn.TileHeight + HelmetColumn.Spacing;
    private const float StepX = HelmetColumn.TileWidth + HelmetColumn.Spacing;

    [Fact]
    public void ASingleTileSitsRightOfTheRingOnTheCentreLine()
    {
        var tiles = HelmetColumn.Tiles(1, true, out var header);

        Assert.Equal((HelmetColumn.BesideRingX, 0f), tiles[0]);
        Assert.Equal((HelmetColumn.BesideRingX, HelmetColumn.TileHeight / 2f + HelmetColumn.HeaderGap), header);
    }

    [Fact]
    public void TilesStackDownwardsCentredOnTheMiddle()
    {
        var tiles = HelmetColumn.Tiles(3, true, out _);

        Assert.Equal((HelmetColumn.BesideRingX, StepY), tiles[0]);
        Assert.Equal((HelmetColumn.BesideRingX, 0f), tiles[1]);
        Assert.Equal((HelmetColumn.BesideRingX, -StepY), tiles[2]);
    }

    [Fact]
    public void AnEighthTileWrapsIntoASecondBalancedColumn()
    {
        var tiles = HelmetColumn.Tiles(8, true, out var header);

        Assert.Equal(HelmetColumn.BesideRingX, tiles[3].X);
        Assert.Equal(HelmetColumn.BesideRingX + StepX, tiles[4].X);
        Assert.Equal(tiles[0].Y, tiles[4].Y);
        Assert.Equal(HelmetColumn.BesideRingX + StepX / 2f, header.X);
    }

    [Fact]
    public void WithoutARingTheColumnIsCentred()
    {
        var tiles = HelmetColumn.Tiles(2, false, out var header);

        Assert.Equal(0f, tiles[0].X);
        Assert.Equal(0f, header.X);
        Assert.Equal(-tiles[0].Y, tiles[1].Y);
    }
}
