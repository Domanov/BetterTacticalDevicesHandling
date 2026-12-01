namespace BetterTacticalDevicesHandling.Client.Wheel;

// Helmet tiles stacked vertically right of the ring (canvas units, 1920x1080 reference, origin at the screen centre).
// Seven tiles fit in one column; more wrap into further columns. Without a ring the columns are centred.
internal static class HelmetColumn
{
    public const int MaxRows = 7;
    public const float TileWidth = 170f;
    public const float TileHeight = 110f;
    public const float Spacing = 12f;
    public const float HeaderGap = 22f;

    // Ring tiles at angle 0 are centred on RadiusX (250), so their right edge is at 335; a 50 gap leaves the column at 470.
    public const float BesideRingX = 470f;

    private const float StepX = TileWidth + Spacing;
    private const float StepY = TileHeight + Spacing;

    public static (float X, float Y)[] Tiles(int count, bool besideRing, out (float X, float Y) header)
    {
        (float X, float Y)[] positions = new (float X, float Y)[count];
        int columns = count == 0 ? 1 : (count + MaxRows - 1) / MaxRows;
        int rows = count == 0 ? 0 : (count + columns - 1) / columns;
        float firstX = besideRing ? BesideRingX : -(columns - 1) * StepX / 2f;
        float firstY = (rows - 1) * StepY / 2f;
        for (int i = 0; i < count; i++)
        {
            positions[i] = (firstX + i / rows * StepX, firstY - i % rows * StepY);
        }

        header = (firstX + (columns - 1) * StepX / 2f, firstY + TileHeight / 2f + HeaderGap);
        return positions;
    }
}
