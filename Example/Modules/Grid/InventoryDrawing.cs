namespace Example.Modules.Grid;

public sealed class InventoryDrawing : IDisposable
{
    private const float FontSize = 10;

    private const float BadgeHeight = 20;

    private const float BarHeight = 5;

    private const byte BadgeAlpha = 0x23;

    private static readonly SKColor OrderedColor = new(0xD7, 0xB4, 0xFF);

    private static readonly SKColor LowColor = new(0xFF, 0xC2, 0x7A);

    private static readonly SKColor EnoughColor = new(0x62, 0xDD, 0xC6);

    private static readonly SKColor OutColor = new(0xFF, 0x88, 0xB8);

    private static readonly SKColor LevelColor = new(0xB8, 0x9B, 0xFF);

    private static readonly SKColor TrackColor = new(0x30, 0x36, 0x4E);

    private readonly SKPaint paint = new() { IsAntialias = true };

    private readonly SKFont font = new(SKTypeface.Default, FontSize);

    private readonly SparklineDrawing sparkline = new();

    public void Dispose()
    {
        paint.Dispose();
        font.Dispose();
        sparkline.Dispose();
    }

    public void DrawState(SKCanvas canvas, GridCellPaintContext context)
    {
        if (context.Value is StockState state)
        {
            var (text, color) = state switch
            {
                StockState.Ordered => ("ORDER", OrderedColor),
                StockState.Low => ("LOW", LowColor),
                StockState.Enough => ("OK", EnoughColor),
                _ => ("OUT", OutColor)
            };
            var bounds = context.Bounds;
            paint.Color = color.WithAlpha(BadgeAlpha);
            canvas.DrawRect(new SKRect(bounds.Left + 4, bounds.MidY - (BadgeHeight / 2), bounds.Right - 4, bounds.MidY + (BadgeHeight / 2)), paint);
            paint.Color = color;
            canvas.DrawText(text, bounds.MidX, bounds.MidY + (FontSize * 0.35f), SKTextAlign.Center, font, paint);
        }
    }

    public void DrawLevel(SKCanvas canvas, GridCellPaintContext context)
    {
        if (context.Value is double level)
        {
            var bounds = context.Bounds;
            var color = level >= 1 ? EnoughColor : LevelColor;
            paint.Color = color;
            canvas.DrawText($"{level * 100:F0}%", bounds.Left + 6, bounds.MidY - 2, SKTextAlign.Left, font, paint);
            sparkline.DrawProgress(canvas, new SKRect(bounds.Left + 6, bounds.MidY + BarHeight, bounds.Right - 6, bounds.MidY + (BarHeight * 2)), level, TrackColor, color);
        }
    }

    public void DrawTrend(SKCanvas canvas, GridCellPaintContext context)
    {
        if (context.Value is double[] values)
        {
            sparkline.DrawTrend(canvas, SKRect.Inflate(context.Bounds, -9, -13), values, SparklineKind.Area, EnoughColor);
        }
    }
}
