using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;

namespace ModeSwitcher.Helpers;

public sealed class InsertionAdorner : Adorner
{
    private static readonly System.Windows.Media.Brush LineBrush;
    private static readonly System.Windows.Media.Pen LinePen;

    static InsertionAdorner()
    {
        var color = (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#3B82F6");
        LineBrush = new SolidColorBrush(color);
        LineBrush.Freeze();

        LinePen = new System.Windows.Media.Pen(LineBrush, 2.5)
        {
            StartLineCap = PenLineCap.Round,
            EndLineCap = PenLineCap.Round
        };
        LinePen.Freeze();
    }

    private readonly AdornerLayer? _layer;
    private bool _insertAfter;

    public InsertionAdorner(UIElement adornedElement, bool insertAfter)
        : base(adornedElement)
    {
        IsHitTestVisible = false;
        _insertAfter = insertAfter;
        _layer = AdornerLayer.GetAdornerLayer(adornedElement);
        _layer?.Add(this);
    }

    public bool InsertAfter
    {
        get => _insertAfter;
        set
        {
            if (_insertAfter != value)
            {
                _insertAfter = value;
                InvalidateVisual();
            }
        }
    }

    protected override void OnRender(DrawingContext drawingContext)
    {
        double width = AdornedElement.RenderSize.Width;
        double y = _insertAfter ? AdornedElement.RenderSize.Height + 3 : -3;

        var start = new System.Windows.Point(4, y);
        var end = new System.Windows.Point(Math.Max(8, width - 4), y);

        drawingContext.DrawLine(LinePen, start, end);
        drawingContext.DrawEllipse(LineBrush, null, start, 3.5, 3.5);
        drawingContext.DrawEllipse(LineBrush, null, end, 3.5, 3.5);
    }

    public void Detach()
    {
        _layer?.Remove(this);
    }
}

public sealed class DropTargetAdorner : Adorner
{
    private static readonly System.Windows.Media.Brush FillBrush;
    private static readonly System.Windows.Media.Pen BorderPen;

    static DropTargetAdorner()
    {
        var accent = (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#3B82F6");
        var fill = System.Windows.Media.Color.FromArgb(40, accent.R, accent.G, accent.B);
        FillBrush = new SolidColorBrush(fill);
        FillBrush.Freeze();

        var stroke = new SolidColorBrush(accent);
        stroke.Freeze();
        BorderPen = new System.Windows.Media.Pen(stroke, 2);
        BorderPen.Freeze();
    }

    private readonly AdornerLayer? _layer;

    public DropTargetAdorner(UIElement adornedElement)
        : base(adornedElement)
    {
        IsHitTestVisible = false;
        _layer = AdornerLayer.GetAdornerLayer(adornedElement);
        _layer?.Add(this);
    }

    protected override void OnRender(DrawingContext drawingContext)
    {
        var rect = new Rect(new System.Windows.Point(0, 0), AdornedElement.RenderSize);
        drawingContext.DrawRoundedRectangle(FillBrush, BorderPen, rect, 9, 9);
    }

    public void Detach()
    {
        _layer?.Remove(this);
    }
}
