using System.Windows;
using System.Windows.Media;

namespace GameVis;

/// <summary>
/// Drawing host: a FrameworkElement that raises <see cref="Render"/> so the XAML
/// can attach a render handler (Render is a real event here, not the protected
/// FrameworkElement.OnRender method).
/// </summary>
public class DrawingSurface : FrameworkElement
{
    public DrawingSurface()
    {
        Focusable = true;
    }

    /// <summary>Raised on every render pass; the handler receives the DrawingContext.</summary>
    public event EventHandler<DrawingContext>? Render;

    protected override void OnRender(DrawingContext drawingContext)
    {
        base.OnRender(drawingContext);
        Render?.Invoke(this, drawingContext);
    }
}
