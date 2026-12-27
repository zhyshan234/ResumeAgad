using ResumeAgad.Core;
using ResumeAgad.Core.Layout;
using SkiaSharp;

namespace ResumeAgad.Tests;

public class PageDrawerTests
{
    private const string Black = "#000000";

    private static readonly SKColor White = SKColors.White;

    /// <summary>Draws a page on white, with this many pixels per point.</summary>
    private static SKBitmap Draw(Page page, float scale = 1)
    {
        var bitmap = new SKBitmap(
            (int)Math.Ceiling(PageLayout.PageWidth * scale), (int)Math.Ceiling(PageLayout.PageHeight * scale));
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(White);
        canvas.Scale(scale);
        PageDrawer.Draw(page, canvas);
        return bitmap;
    }

    private static Page PageWith(PlacedText text) => new([text], []);

    private static PlacedText Text(string text, string color = Black)
    {
        var style = new TextStyle(ResumeFont.Serif, FontFace.Regular, 20, color);
        return new PlacedText(text, 100, 200, ResumeFonts.Measure(text, style), style);
    }

    /// <summary>The smallest box around everything that is not white, in pixels.</summary>
    private static SKRectI InkBox(SKBitmap bitmap)
    {
        var box = SKRectI.Empty;
        for (var y = 0; y < bitmap.Height; y++)
        for (var x = 0; x < bitmap.Width; x++)
        {
            if (bitmap.GetPixel(x, y) == White)
                continue;
            var pixel = new SKRectI(x, y, x + 1, y + 1);
            box = box.IsEmpty ? pixel : SKRectI.Union(box, pixel);
        }

        return box;
    }

    [Fact]
    public void Text_sits_on_its_baseline_and_fills_its_width()
    {
        var text = Text("HHHH");

        using var bitmap = Draw(PageWith(text));
        var ink = InkBox(bitmap);

        Assert.InRange(ink.Left, text.X - 1, text.X + 2);
        Assert.InRange(ink.Right, text.X + text.Width - 2, text.X + text.Width + 1);
        Assert.InRange(ink.Bottom, text.Y - 1, text.Y + 1);
    }

    [Theory]
    [InlineData(1.5f)]
    [InlineData(2f)]
    public void A_scaled_page_keeps_text_in_the_same_place(float scale)
    {
        var page = PageWith(Text("HHHH"));

        using var normal = Draw(page);
        using var scaled = Draw(page, scale);
        var expected = InkBox(normal);
        var ink = InkBox(scaled);

        Assert.InRange(ink.Left / scale, expected.Left - 1, expected.Left + 1);
        Assert.InRange(ink.Right / scale, expected.Right - 1, expected.Right + 1);
        Assert.InRange(ink.Bottom / scale, expected.Bottom - 1, expected.Bottom + 1);
    }

    [Fact]
    public void Text_uses_its_color()
    {
        using var bitmap = Draw(PageWith(Text("HHHH", "#1d4ed8")), scale: 4);

        Assert.Contains(SKColor.Parse("#1d4ed8"), bitmap.Pixels);
    }

    [Fact]
    public void Rules_are_drawn_at_their_position()
    {
        var page = new Page([], [new PlacedRule(50, 100, 200, 2, Black)]);

        using var bitmap = Draw(page);

        Assert.Equal(new SKRectI(50, 100, 250, 102), InkBox(bitmap));
    }

    [Theory]
    [InlineData(Margins.Narrow)]
    [InlineData(Margins.Normal)]
    [InlineData(Margins.Wide)]
    public void The_sample_resume_leaves_its_margins_white(Margins margins)
    {
        var data = SampleData.Create();
        var look = new ResumeLook { Margins = margins };
        var margin = ResumeLayout.MarginOf(look);
        var layout = ResumeLayout.Create(ResumeContent.From(data, data.Resumes[0] with { Look = look }));

        using var bitmap = Draw(layout.Pages[0]);
        var ink = InkBox(bitmap);

        Assert.InRange(ink.Left, margin - 1, PageLayout.PageWidth / 2);
        Assert.InRange(ink.Right, PageLayout.PageWidth / 2, PageLayout.PageWidth - margin + 1);
        Assert.InRange(ink.Top, margin - 1, PageLayout.PageHeight / 2);
        Assert.InRange(ink.Bottom, 0, PageLayout.PageHeight - margin + 1);
    }
}
