namespace ClamGrid;

using ClamGrid.Platform;

public partial class ClamGridView
{
    static ClamGridView() => GridCanvasView.Register();

    partial void AttachPlatform()
    {
        if (!disposed && (Handler?.PlatformView is UIKit.UIView view))
        {
            platform = new GridPlatformBridge(view, () => CancelInput(true), IsPullFromTop);
        }
    }
}
