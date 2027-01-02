namespace ClamGrid.Platform;

using CoreGraphics;

using Foundation;

using SkiaSharp.Views.iOS;
using SkiaSharp.Views.Maui.Handlers;

using UIKit;

// Passes the touches the view does not take to the views below and keeps the others from the taps and the selection of the parents
internal sealed class GridCanvasView : SKCanvasView
{
    private readonly WeakReference<ClamGridView> owner;

    private GridCanvasView(ClamGridView owner)
    {
        this.owner = new WeakReference<ClamGridView>(owner);
        BackgroundColor = UIColor.Clear;
    }

    public static void Register()
    {
        var previous = SKCanvasViewHandler.PlatformViewFactory;
        SKCanvasViewHandler.PlatformViewFactory = handler => handler.VirtualView is ClamGridView view ? new GridCanvasView(view) : previous?.Invoke(handler)!;
    }

    public override bool PointInside(CGPoint point, UIEvent? uievent) =>
        base.PointInside(point, uievent) && owner.TryGetTarget(out var view) && view.AcceptsTouch;

    public override bool GestureRecognizerShouldBegin(UIGestureRecognizer gestureRecognizer) =>
        !IsParentTap(gestureRecognizer) && base.GestureRecognizerShouldBegin(gestureRecognizer);

    public override void TouchesBegan(NSSet touches, UIEvent? evt)
    {
    }

    public override void TouchesMoved(NSSet touches, UIEvent? evt)
    {
    }

    public override void TouchesEnded(NSSet touches, UIEvent? evt)
    {
    }

    public override void TouchesCancelled(NSSet touches, UIEvent? evt)
    {
    }

    // A recognizer that does not cancel the touches only watches them, such as the one that hides the keyboard
    private bool IsParentTap(UIGestureRecognizer recognizer) =>
        (recognizer is UITapGestureRecognizer or UILongPressGestureRecognizer) && recognizer.CancelsTouchesInView && !ReferenceEquals(recognizer.View, this) && !IsContainer(recognizer.View);

    private bool IsContainer(UIView? view) =>
        owner.TryGetTarget(out var target) && (target.Handler?.ContainerView is { } container) && ReferenceEquals(view, container);
}
