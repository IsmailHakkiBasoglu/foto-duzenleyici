using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Media;
using FotoDuzenleyici.ViewModels;

namespace FotoDuzenleyici.Desktop.Shell;

/// <summary>
/// Galerinin sağındaki zaman çubuğu: yıl etiketleri, ay çentikleri, o anki konumun tutamacı. Tutup sürükleyince
/// (ya da tıklayınca) galeri o konuma gider; sürüklerken yanda "Ekim 2026" balonu. Konum ↔ piksel eşlemesi
/// kaydırılabilir yükseklik üzerinden: en üst en yeni, en alt en eski.
/// </summary>
public sealed class TimeScrubber : Control
{
    const double MinLabelGap = 18;

    readonly Popup _bubble;
    readonly TextBlock _bubbleText;
    GalleryLayout? _layout;
    double _viewport, _offset;
    bool _dragging;

    public TimeScrubber()
    {
        Cursor = new Cursor(StandardCursorType.Hand);
        _bubbleText = new TextBlock { FontWeight = FontWeight.SemiBold, Margin = new Thickness(10, 4, 10, 4) };
        _bubbleText.Bind(TextBlock.ForegroundProperty, _bubbleText.GetResourceObservable("TextFillColorPrimaryBrush"));
        var border = new Border { CornerRadius = new CornerRadius(6), Child = _bubbleText, BorderThickness = new Thickness(1) };
        border.Bind(Border.BackgroundProperty, border.GetResourceObservable("CardBackgroundFillColorDefaultBrush"));
        border.Bind(Border.BorderBrushProperty, border.GetResourceObservable("ControlStrokeColorDefaultBrush"));
        _bubble = new Popup
        {
            Child = border, PlacementTarget = this, Placement = PlacementMode.TopEdgeAlignedLeft,
            IsHitTestVisible = false, IsLightDismissEnabled = false,
        };
        LogicalChildren.Add(_bubble);
    }

    /// <summary>Kullanıcı bir konum seçti (piksel cinsinden galeri kaydırma konumu).</summary>
    public event Action<double>? Scrubbed;
    public event Action? DragStarted;
    public event Action? DragEnded;

    public bool IsDragging => _dragging;

    public void SetLayout(GalleryLayout? layout, double viewport, double offset)
    {
        _layout = layout;
        _viewport = viewport;
        _offset = offset;
        // Gizli ama yer kaplar (WPF Hidden): kaydırılacak bir şey yoksa çizilmez.
        Opacity = layout is { TotalHeight: > 0 } l && l.TotalHeight > viewport ? 1 : 0;
        IsHitTestVisible = Opacity > 0;
        InvalidateVisual();
    }

    public void SetOffset(double offset)
    {
        _offset = offset;
        InvalidateVisual();
    }

    double Scrollable => Math.Max(1, (_layout?.TotalHeight ?? 0) - _viewport);
    double Track => Math.Max(1, Bounds.Height - 8);
    double PixelOf(double offset) => 4 + Math.Clamp(offset / Scrollable, 0, 1) * Track;
    double OffsetOf(double y) => Math.Clamp((y - 4) / Track, 0, 1) * Scrollable;

    IBrush Brush(string key, IBrush fallback) =>
        this.TryFindResource(key, ActualThemeVariant, out var v) && v is IBrush b ? b : fallback;

    public override void Render(DrawingContext dc)
    {
        var size = Bounds.Size;
        dc.FillRectangle(Brushes.Transparent, new Rect(size)); // her yere tıklanabilsin
        if (_layout is null) return;
        var fg = Brush("TextFillColorSecondaryBrush", Brushes.Gray);
        var tickPen = new Pen(Brush("ControlStrokeColorDefaultBrush", Brushes.Gray), 1);
        var accent = Brush("AccentFillColorDefaultBrush", Brushes.DodgerBlue);

        // Ay çentikleri
        for (int i = 0; i < _layout.Rows.Count; i++)
            if (_layout.Rows[i] is GalleryHeaderRow)
            {
                double y = PixelOf(_layout.OffsetOfRow(i));
                dc.DrawLine(tickPen, new Point(size.Width - 8, y), new Point(size.Width - 3, y));
            }

        // Yıl etiketleri (üst üste binenler atlanır)
        double last = double.NegativeInfinity;
        foreach (var (year, off) in _layout.YearMarks)
        {
            double y = PixelOf(off);
            if (y - last < MinLabelGap) continue;
            var text = new FormattedText(year.ToString(CultureInfo.InvariantCulture), CultureInfo.CurrentCulture,
                FlowDirection.LeftToRight, Typeface.Default, 11, fg);
            double ty = Math.Min(y, size.Height - text.Height);
            dc.DrawText(text, new Point(size.Width - 10 - text.Width, ty));
            last = y;
        }

        // Tutamaç: o anki konum
        double h = PixelOf(_offset);
        dc.DrawRectangle(accent, null, new Rect(size.Width - 10, h - 2, 9, 4), 2, 2);
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        if (_layout is null || !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;
        _dragging = true;
        e.Pointer.Capture(this);
        DragStarted?.Invoke();
        ScrubTo(e.GetPosition(this).Y);
        e.Handled = true;
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        if (_dragging) ScrubTo(e.GetPosition(this).Y);
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        if (!_dragging) return;
        EndDrag(); // önce: yakalamanın bırakılması OnPointerCaptureLost'u çağırır, bitiş iki kez bildirilmesin
        e.Pointer.Capture(null);
        e.Handled = true;
    }

    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        if (_dragging) EndDrag();
    }

    void EndDrag()
    {
        _dragging = false;
        _bubble.IsOpen = false;
        DragEnded?.Invoke();
    }

    void ScrubTo(double y)
    {
        double offset = OffsetOf(y);
        _offset = offset;
        Scrubbed?.Invoke(offset);
        if (_layout?.MonthAtOffset(offset) is { } m)
        {
            _bubbleText.Text = m.ShortTitle;
            _bubble.Child!.Measure(Size.Infinity);
            var size = _bubble.Child.DesiredSize;
            _bubble.HorizontalOffset = -6;
            _bubble.VerticalOffset = Math.Clamp(y - size.Height / 2, 0, Math.Max(0, Bounds.Height - size.Height));
            _bubble.IsOpen = true;
        }
        InvalidateVisual();
    }
}
