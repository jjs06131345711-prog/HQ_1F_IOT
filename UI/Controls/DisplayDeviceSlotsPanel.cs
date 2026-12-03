using SANJET.Core.ViewModels;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Brush = System.Windows.Media.Brush;
using Point = System.Windows.Point;
using Size = System.Windows.Size;

namespace SANJET.UI.Controls
{
    public sealed class DisplayDeviceSlotsPanel : System.Windows.Controls.Panel
    {
        private const double MinimumSlotWidth = 300;
        private const double MinimumSlotHeight = 450;
        private readonly Dictionary<int, UIElement> _occupiedSlots = new();
        private Rect[] _slotBounds = Array.Empty<Rect>();
        private double[] _rowHeights = Array.Empty<double>();
        private int _columns;
        private int? _hoveredSlot;
        private int? _highlightedSlot;

        public static readonly DependencyProperty ShowDropSlotsProperty = DependencyProperty.Register(
            nameof(ShowDropSlots), typeof(bool), typeof(DisplayDeviceSlotsPanel),
            new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender));

        public bool ShowDropSlots
        {
            get => (bool)GetValue(ShowDropSlotsProperty);
            set => SetValue(ShowDropSlotsProperty, value);
        }

        protected override Size MeasureOverride(Size availableSize)
        {
            double width = double.IsPositiveInfinity(availableSize.Width) ? MinimumSlotWidth : availableSize.Width;
            _columns = Math.Max(1, (int)(width / MinimumSlotWidth));
            double slotWidth = width / _columns;

            _occupiedSlots.Clear();
            foreach (UIElement child in InternalChildren)
            {
                if (child is ContentPresenter { Content: DeviceViewModel { DisplaySlot: int slot } })
                    _occupiedSlots.Add(slot, child);
            }

            int lastSlot = _occupiedSlots.Keys.DefaultIfEmpty(-1).Max();
            int rows = Math.Max(1, lastSlot / _columns + 1);
            if (_occupiedSlots.Count == rows * _columns)
                rows++;

            _rowHeights = Enumerable.Repeat(MinimumSlotHeight, rows).ToArray();
            foreach (var (slot, child) in _occupiedSlots)
            {
                child.Measure(new Size(slotWidth, double.PositiveInfinity));
                int row = slot / _columns;
                _rowHeights[row] = Math.Max(_rowHeights[row], child.DesiredSize.Height);
            }

            return new Size(width, _rowHeights.Sum());
        }

        protected override Size ArrangeOverride(Size finalSize)
        {
            double slotWidth = finalSize.Width / _columns;
            _slotBounds = new Rect[_rowHeights.Length * _columns];
            double top = 0;
            for (int row = 0; row < _rowHeights.Length; row++)
            {
                for (int column = 0; column < _columns; column++)
                {
                    int slot = row * _columns + column;
                    var bounds = new Rect(column * slotWidth, top, slotWidth, _rowHeights[row]);
                    _slotBounds[slot] = bounds;
                    if (_occupiedSlots.TryGetValue(slot, out UIElement? child))
                        child.Arrange(bounds);
                }
                top += _rowHeights[row];
            }
            InvalidateVisual();
            return finalSize;
        }

        public int? GetEmptySlot(Point position)
        {
            for (int slot = 0; slot < _slotBounds.Length; slot++)
            {
                if (_slotBounds[slot].Contains(position) && !_occupiedSlots.ContainsKey(slot))
                    return slot;
            }
            return null;
        }

        public void SetHoveredSlot(int? slot)
        {
            if (_hoveredSlot == slot)
                return;

            _hoveredSlot = slot;
            InvalidateVisual();
        }

        public void HighlightSlot(int? slot)
        {
            _highlightedSlot = slot;
            InvalidateVisual();
            if (slot is int index && _occupiedSlots.GetValueOrDefault(index) is FrameworkElement child)
                child.BringIntoView();
        }

        protected override void OnRender(DrawingContext drawingContext)
        {
            base.OnRender(drawingContext);
            if (_highlightedSlot is int highlighted && highlighted < _slotBounds.Length && _occupiedSlots.ContainsKey(highlighted))
                DrawOutline(drawingContext, _slotBounds[highlighted], Brushes.DodgerBlue, false);

            if (!ShowDropSlots)
                return;

            double pixelsPerDip = VisualTreeHelper.GetDpi(this).PixelsPerDip;
            for (int slot = 0; slot < _slotBounds.Length; slot++)
            {
                if (_occupiedSlots.ContainsKey(slot))
                    continue;

                Rect bounds = _slotBounds[slot];
                bool hovered = slot == _hoveredSlot;
                Brush brush = hovered ? Brushes.DodgerBlue : Brushes.SlateGray;
                DrawOutline(drawingContext, bounds, brush, !hovered);
                var hint = new FormattedText(hovered ? "放開以新增設備" : "拖曳 ESP32 到此格",
                    CultureInfo.CurrentUICulture, System.Windows.FlowDirection.LeftToRight,
                    new Typeface("Microsoft JhengHei UI"), 15, Brushes.DarkSlateGray, pixelsPerDip);
                drawingContext.DrawText(hint, new Point(bounds.X + (bounds.Width - hint.Width) / 2, bounds.Y + 24));
            }
        }

        private static void DrawOutline(DrawingContext drawingContext, Rect bounds, Brush brush, bool dashed)
        {
            if (bounds.Width <= 6)
                return;

            bounds.Inflate(-3, -3);
            var pen = new System.Windows.Media.Pen(brush, 2);
            if (dashed)
                pen.DashStyle = DashStyles.Dash;
            drawingContext.DrawRoundedRectangle(null, pen, bounds, 8, 8);
        }
    }
}
