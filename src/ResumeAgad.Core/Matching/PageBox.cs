namespace ResumeAgad.Core.Matching;

/// <summary>A part of the page, measured from its top left corner.</summary>
internal record PageBox(double Left, double Top, double Right, double Bottom)
{
    public double Width => Right - Left;

    public double Height => Bottom - Top;

    public bool Contains(double x, double y) => x >= Left && x <= Right && y >= Top && y <= Bottom;
}

/// <summary>A part of the page that is filled with a color.</summary>
internal record PageArea(ImmutableList<PageBox> Boxes, string Color)
{
    // A frame is a box with another inside it, and the space inside both is not filled.
    public bool Contains(double x, double y) => Boxes.Count(box => box.Contains(x, y)) % 2 == 1;
}
