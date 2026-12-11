namespace ClamGrid.Tests;

using SkiaSharp;
using SkiaSharp.Views.Maui;

internal sealed class TestGridView : ClamGridView
{
    private long nextPointer;

    public void Attach(double width, double height)
    {
        Handler = new TestViewHandler();
        Resize(width, height);
    }

    public void Resize(double width, double height)
    {
        Frame = new Rect(0, 0, width, height);
        ((ISKCanvasView)this).OnCanvasSizeChanged(new SKSizeI((int)width, (int)height));
    }

    public void Paint()
    {
        var info = new SKImageInfo((int)Width, (int)Height);
        using var surface = SKSurface.Create(info);
        OnPaintSurface(new SKPaintSurfaceEventArgs(surface, info));
    }

    public void Press(double x, double y)
    {
        nextPointer++;
        Send(SKTouchAction.Pressed, x, y);
    }

    public void Move(double x, double y) => Send(SKTouchAction.Moved, x, y);

    public void Release(double x, double y) => Send(SKTouchAction.Released, x, y);

    private void Send(SKTouchAction action, double x, double y) =>
        ((ISKCanvasView)this).OnTouch(new SKTouchEventArgs(nextPointer, action, new SKPoint((float)x, (float)y), action != SKTouchAction.Released));
}
