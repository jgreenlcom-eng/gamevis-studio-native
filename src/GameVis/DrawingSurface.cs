using System.Windows;
using System.Windows.Media;

namespace GameVis;

/// <summary>Minimal WPF drawing host: a FrameworkElement that raises a render callback.</summary>
public class DrawingSurface : FrameworkElement
{
    public DrawingSurface()
    {
        Focusable = true;
    }

    protected override void OnRender(DrawingContext drawingContext)
    {
        base.OnRender(drawingContext);
        SurfaceRender?.Invoke(this, drawingContext);
    }

    public event EventHandler<DrawingContext>? SurfaceRender;
}
