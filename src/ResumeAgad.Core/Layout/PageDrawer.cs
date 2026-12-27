using SkiaSharp;

namespace ResumeAgad.Core.Layout;

/// <summary>
/// Draws a laid-out page. Everything that shows a resume draws it here, so the results always match.
/// </summary>
public static class PageDrawer
{
    /// <summary>Draws in points, so scale the canvas first when it uses another unit. The background is left as it is.</summary>
    public static void Draw(Page page, SKCanvas canvas)
    {
        using var paint = new SKPaint { IsAntialias = true };

        foreach (var rule in page.Rules)
        {
            paint.Color = SKColor.Parse(rule.Color);
            canvas.DrawRect((float)rule.X, (float)rule.Y, (float)rule.Width, (float)rule.Thickness, paint);
        }

        foreach (var text in page.Texts)
        {
            using var font = ResumeFonts.Create(text.Style.Face, text.Style.Size);
            paint.Color = SKColor.Parse(text.Style.Color);
            canvas.DrawText(text.Text, (float)text.X, (float)text.Y, SKTextAlign.Left, font, paint);
        }
    }
}
