using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.VisualTree;
using CMiX.UI.Modes;
using CMiX.UI.Themes;
using CMiX.UI.Wheel;

namespace CMiX.UI.Controls.Collection
{
    public partial class ListBoxCMiX : ListBox
    {
        protected override Type StyleKeyOverride => typeof(ListBoxCMiX);

        static ListBoxCMiX()
        {
            MinItemCountProperty.Changed.AddClassHandler<ListBoxCMiX>((list, _) => list.UpdateHeight());
        }

        // The least number of whole entries that the list shows, for example the token ListVisibleItems. The user
        // can make the list taller, entry by entry, but not below this. Zero leaves the height to MinHeight.
        public static readonly StyledProperty<int> MinItemCountProperty =
            AvaloniaProperty.Register<ListBoxCMiX, int>(nameof(MinItemCount));

        public int MinItemCount
        {
            get => GetValue(MinItemCountProperty);
            set => SetValue(MinItemCountProperty, value);
        }

        // The colour of the icon of each entry. Null keeps the grey icon.
        public static readonly StyledProperty<IBrush?> ItemIconBrushProperty =
            AvaloniaProperty.Register<ListBoxCMiX, IBrush?>(nameof(ItemIconBrush));

        public IBrush? ItemIconBrush
        {
            get => GetValue(ItemIconBrushProperty);
            set => SetValue(ItemIconBrushProperty, value);
        }

        // The height of an entry, the space between two entries and the space above and below the entries, from the
        // tokens ControlHeightMD, SpacingItem and ListScrollMargin. Before the list is in a window the tokens
        // are not found.
        private bool TryGetMetrics(out double entryHeight, out double spacing, out double verticalMargin)
        {
            entryHeight = 0;
            spacing = 0;
            verticalMargin = 0;

            if (!ThemeResource.TryGet<double>(this, "ControlHeightMD", out var height))
                return false;

            if (!ThemeResource.TryGet<Thickness>(this, "ListScrollMargin", out var thickness))
                return false;

            if (!ThemeResource.TryGet<double>(this, "SpacingItem", out var gap))
                return false;

            entryHeight = height;
            spacing = gap;
            verticalMargin = thickness.Top + thickness.Bottom;
            return true;
        }

        // The height of count entries, the gaps between them and the padding above and below them.
        public static double HeightOfEntries(int count, double entryHeight, double gap, double padding) =>
            count * entryHeight + Math.Max(0, count - 1) * gap + padding;

        private void UpdateHeight()
        {
            if (MinItemCount <= 0 || !TryGetMetrics(out var entryHeight, out var spacing, out var verticalMargin))
                return;

            MinHeight = HeightOfEntries(MinItemCount, entryHeight, spacing, verticalMargin);

            if (Bd is not null)
                Bd.Height = MinHeight;
        }

        // The nearest height that shows a whole number of entries, and not less than the minimum.
        private double SnapHeight(double height, double minimum)
        {
            if (TryGetMetrics(out var entryHeight, out var spacing, out var verticalMargin) && entryHeight > 0)
            {
                var entries = (int)Math.Max(0, Math.Round((height - verticalMargin + spacing) / (entryHeight + spacing)));
                height = HeightOfEntries(entries, entryHeight, spacing, verticalMargin);
            }

            return Math.Max(height, minimum);
        }

        Border? Border { get; set; }
        Border? Bd { get; set; }

        private ResizeDrag? _resize;

        protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
        {
            base.OnApplyTemplate(e);

            if (Border is not null)
            {
                Border.PointerMoved -= Border_PointerMoved;
                Border.PointerCaptureLost -= Border_PointerCaptureLost;
                Border.RemoveHandler(PointerPressedEvent, Border_PointerPressed);
                Border.RemoveHandler(PointerReleasedEvent, Border_PointerReleased);
            }

            if (Bd is not null)
                Bd.RemoveHandler(PointerWheelChangedEvent, Bd_PointerWheelChanged);

            Border = e.NameScope.Find<Border>("resizeBorder");
            Bd = e.NameScope.Find<Border>("Bd");

            if (Border is not null)
            {
                Border.PointerMoved += Border_PointerMoved;
                Border.PointerCaptureLost += Border_PointerCaptureLost;
                Border.AddHandler(PointerPressedEvent, Border_PointerPressed, RoutingStrategies.Tunnel);
                Border.AddHandler(PointerReleasedEvent, Border_PointerReleased, RoutingStrategies.Tunnel);
            }

            if (Bd is not null)
            {
                UpdateHeight();
                Bd.Height = Bd.MinHeight;
                Bd.AddHandler(PointerWheelChangedEvent, Bd_PointerWheelChanged, RoutingStrategies.Tunnel);
            }
        }

        // Scroll the parent when the inner scroll viewer is at its limit.
        private void Bd_PointerWheelChanged(object? sender, PointerWheelEventArgs e)
        {
            if (WheelStepRules.IsStep(e))
                return;

            var scrollViewer = Bd?.GetVisualDescendants().OfType<ScrollViewer>().FirstOrDefault();

            if (scrollViewer is null)
                return;

            var scrollPos = scrollViewer.Offset.Y;
            var scrollableHeight = Math.Max(0, scrollViewer.Extent.Height - scrollViewer.Viewport.Height);

            if ((scrollPos >= scrollableHeight && e.Delta.Y < 0)
                || (scrollPos <= 0 && e.Delta.Y > 0))
            {
                e.Handled = true;
                var parentScrollViewer = this.FindAncestorOfType<ScrollViewer>();
                if (parentScrollViewer is not null)
                {
                    var offset = parentScrollViewer.Offset;
                    parentScrollViewer.Offset = offset.WithY(offset.Y - e.Delta.Y * 50);
                }
            }
        }

        private void Border_PointerPressed(object? sender, PointerPressedEventArgs e)
        {
            if (Bd is null || !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
                return;

            e.Pointer.Capture(Border);
            _resize = ResizeDrag.Start(this, Bd, e.Pointer, e.GetPosition(this));
        }

        private void Border_PointerMoved(object? sender, PointerEventArgs e) => _resize?.Track(e.GetPosition(this));

        // The resize ends when the pointer is taken away without a release.
        private void Border_PointerCaptureLost(object? sender, PointerCaptureLostEventArgs e) => _resize?.CommitMode();

        private void Border_PointerReleased(object? sender, PointerReleasedEventArgs e)
        {
            _resize?.CommitMode();
            e.Pointer.Capture(null);
        }

        // One resize of the list. A release or a lost capture commits it. Escape or a right press gives back the height of the press.
        private sealed class ResizeDrag : IModeTemporary
        {
            private readonly ListBoxCMiX list;
            private readonly Border bd;
            private readonly IPointer pointer;
            private readonly Point startPoint;
            private readonly double startBoundsHeight;
            private readonly double startHeight;
            private PressEndsMode? pressEnds;
            private bool ended;

            private ResizeDrag(ListBoxCMiX list, Border bd, IPointer pointer, Point startPoint, double startBoundsHeight, double startHeight)
            {
                this.list = list;
                this.bd = bd;
                this.pointer = pointer;
                this.startPoint = startPoint;
                this.startBoundsHeight = startBoundsHeight;
                this.startHeight = startHeight;
            }

            public static ResizeDrag Start(ListBoxCMiX list, Border bd, IPointer pointer, Point startPoint)
            {
                var resize = new ResizeDrag(list, bd, pointer, startPoint, bd.Bounds.Height, bd.Height);
                resize.pressEnds = PressEndsMode.StartTakingClick(list, resize);
                return resize;
            }

            public bool IsInMode => !ended;

            // The position is in the units of the list.
            public void Track(Point at)
            {
                if (ended)
                    return;

                bd.Height = list.SnapHeight(at.Y - startPoint.Y + startBoundsHeight, bd.MinHeight);
            }

            public void CommitMode()
            {
                if (ended)
                    return;

                End();
            }

            public void CancelMode()
            {
                if (ended)
                    return;

                bd.Height = startHeight;
                End();
            }

            // The release of the capture comes back as a capture lost, which then does nothing.
            private void End()
            {
                ended = true;
                list._resize = null;
                pressEnds?.Dispose();
                pressEnds = null;
                if (ReferenceEquals(pointer.Captured, list.Border))
                    pointer.Capture(null);
            }
        }
    }
}
