namespace Example.Modules.Grid;

public sealed class ShipmentDrawing : IDisposable
{
    private const float FontSize = 8;

    private const float HorizontalMargin = 16;

    private const float NodeRadius = 4;

    private const float RingRadius = 7;

    private static readonly string[] Steps = ["受付", "梱包", "輸送", "配達"];

    private static readonly SKColor ReachedColor = new(0x24, 0x83, 0x6B);

    private static readonly SKColor CurrentColor = new(0x17, 0x64, 0xAD);

    private static readonly SKColor PendingTextColor = new(0x7D, 0x89, 0x99);

    private static readonly SKColor PendingNodeColor = new(0xC8, 0xD2, 0xDE);

    private readonly SKPaint fill = new() { IsAntialias = true, Style = SKPaintStyle.Fill };

    private readonly SKPaint stroke = new() { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1.3f };

    private readonly SKTypeface? typeface = SKFontManager.Default.MatchCharacter('受');

    private readonly SKFont font;

    public ShipmentDrawing()
    {
        font = new SKFont(typeface ?? SKTypeface.Default, FontSize);
    }

    public void Dispose()
    {
        fill.Dispose();
        stroke.Dispose();
        font.Dispose();
        typeface?.Dispose();
    }

    public void DrawStage(SKCanvas canvas, GridCellPaintContext context)
    {
        if (context.Value is int stage)
        {
            var bounds = context.Bounds;
            var left = bounds.Left + HorizontalMargin;
            var interval = (bounds.Width - (HorizontalMargin * 2)) / (Steps.Length - 1);
            var y = bounds.MidY + 5;
            for (var i = 0; i < Steps.Length; i++)
            {
                var x = left + (interval * i);
                if (i > 0)
                {
                    stroke.Color = i <= stage ? ReachedColor : PendingNodeColor;
                    canvas.DrawLine(x - interval + NodeRadius, y, x - NodeRadius, y, stroke);
                }

                fill.Color = i <= stage ? ReachedColor : PendingTextColor;
                canvas.DrawText(Steps[i], x, y - 12, SKTextAlign.Center, font, fill);
                fill.Color = i <= stage ? ReachedColor : PendingNodeColor;
                canvas.DrawCircle(x, y, NodeRadius, fill);
                if (i == stage)
                {
                    stroke.Color = CurrentColor;
                    canvas.DrawCircle(x, y, RingRadius, stroke);
                }
            }
        }
    }
}
