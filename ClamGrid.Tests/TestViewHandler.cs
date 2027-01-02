namespace ClamGrid.Tests;

using Microsoft.Maui;

using SkiaSharp.Views.Maui;

internal sealed class TestViewHandler : IViewHandler
{
    public int Invalidations { get; private set; }

    public bool HasContainer { get; set; }

    public object? ContainerView => null;

    public object? PlatformView { get; set; } = new();

    public IView? VirtualView { get; private set; }

    IElement? IElementHandler.VirtualView => VirtualView;

    public IMauiContext? MauiContext => null;

    public Size GetDesiredSize(double widthConstraint, double heightConstraint) => Size.Zero;

    public void PlatformArrange(Rect frame)
    {
    }

    public void SetMauiContext(IMauiContext mauiContext)
    {
    }

    public void SetVirtualView(IElement view) => VirtualView = (IView)view;

    public void UpdateValue(string property)
    {
    }

    public void Invoke(string command, object? args = null)
    {
        if (command == nameof(ISKCanvasView.InvalidateSurface))
        {
            if (PlatformView is null)
            {
                throw new InvalidOperationException();
            }

            Invalidations++;
        }
    }

    public void DisconnectHandler()
    {
    }
}
