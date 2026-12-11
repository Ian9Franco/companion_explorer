using System.Windows;

namespace CompanionExplorer.Host;

internal enum DockEdge
{
    Right,
    Bottom
}

/// <summary>
/// Ventana hija de la principal: se minimiza con ella y sigue su movimiento.
/// </summary>
internal sealed class ShellDock
{
    private readonly Window _child;
    private readonly Window _main;
    private readonly DockEdge _edge;

    public ShellDock(Window child, Window main, DockEdge edge)
    {
        _child = child;
        _main = main;
        _edge = edge;
        child.Owner = main;
        child.ShowInTaskbar = false;
        main.LocationChanged += (_, _) => Place();
        main.SizeChanged += (_, _) => Place();
        main.StateChanged += (_, _) => Place();
    }

    public void Place()
    {
        if (_main.WindowState == WindowState.Minimized || !_child.IsVisible)
            return;

        _child.UpdateLayout();
        var width = _child.ActualWidth > 1 ? _child.ActualWidth : _child.Width;
        var height = _child.ActualHeight > 1 ? _child.ActualHeight : _child.Height;
        var work = SystemParameters.WorkArea;
        var bounds = WindowBounds(_main);

        double left;
        double top;
        if (_edge == DockEdge.Right)
        {
            left = bounds.Right + 10;
            top = bounds.Top + 64;
            if (left + width > work.Right)
                left = Math.Max(work.Left, bounds.Right - width - 16);
        }
        else
        {
            left = bounds.Left + Math.Max(16, (bounds.Width - width) / 2);
            top = bounds.Bottom + 10;
            if (top + height > work.Bottom)
                top = Math.Max(work.Top, bounds.Bottom - height - 16);
        }

        left = Math.Clamp(left, work.Left, Math.Max(work.Left, work.Right - width));
        top = Math.Clamp(top, work.Top, Math.Max(work.Top, work.Bottom - height));
        _child.Left = left;
        _child.Top = top;
    }

    private readonly record struct Rect(double Left, double Top, double Width, double Height)
    {
        public double Right => Left + Width;
        public double Bottom => Top + Height;
    }

    private static Rect WindowBounds(Window window)
    {
        if (window.WindowState == WindowState.Maximized)
        {
            var work = SystemParameters.WorkArea;
            return new Rect(work.Left, work.Top, work.Width, work.Height);
        }

        return new Rect(window.Left, window.Top, window.ActualWidth, window.ActualHeight);
    }
}
