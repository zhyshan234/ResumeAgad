using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using ResumeAgad.Core.Layout;
using SkiaSharp;

namespace ResumeAgad.App;

/// <summary>Shows one page of a resume, as wide as the space it is given.</summary>
public class PagePreview : FrameworkElement
{
    public static readonly DependencyProperty PageProperty = DependencyProperty.Register(
        nameof(Page), typeof(Page), typeof(PagePreview),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));

    public Page? Page
    {
        get => (Page?)GetValue(PageProperty);
        set => SetValue(PageProperty, value);
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        if (Page is null)
            return default;

        var width = double.IsInfinity(availableSize.Width) ? Page.Width : availableSize.Width;
        return new Size(width, width * Page.Height / Page.Width);
    }

    protected override void OnRender(DrawingContext drawingContext)
    {
        if (Page is null || ActualWidth == 0 || ActualHeight == 0)
            return;

        // WPF sizes are in units of 1/96 inch. At 150% scaling, each unit is 1.5 screen pixels.
        // Drawing one image pixel for each screen pixel keeps the text sharp.
        var dpi = VisualTreeHelper.GetDpi(this);
        var pixelWidth = (int)Math.Round(ActualWidth * dpi.DpiScaleX);
        var pixelHeight = (int)Math.Round(ActualHeight * dpi.DpiScaleY);
        var image = new WriteableBitmap(
            pixelWidth, pixelHeight, dpi.PixelsPerInchX, dpi.PixelsPerInchY, PixelFormats.Pbgra32, null);

        image.Lock();
        var info = new SKImageInfo(pixelWidth, pixelHeight, SKColorType.Bgra8888, SKAlphaType.Premul);
        using (var surface = SKSurface.Create(info, image.BackBuffer, image.BackBufferStride))
        {
            surface.Canvas.Clear(SKColors.White);
            surface.Canvas.Scale((float)(pixelWidth / Page.Width));
            PageDrawer.Draw(Page, surface.Canvas);
        }

        image.AddDirtyRect(new Int32Rect(0, 0, pixelWidth, pixelHeight));
        image.Unlock();

        drawingContext.DrawImage(image, new Rect(RenderSize));
    }

    // Runs when the window moves to a screen with different scaling, or the scaling is changed.
    protected override void OnDpiChanged(DpiScale oldDpi, DpiScale newDpi)
    {
        base.OnDpiChanged(oldDpi, newDpi);
        InvalidateVisual();
    }
}
