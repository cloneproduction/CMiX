// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.VisualTree;
using CMiX.UI.KeyHints;
using CMiX.UI.Modes;
using CMiX.UI.Themes;
using CMiX.UI.Values;

namespace CMiX.UI.Drag
{
    public static class ListBoxReorder
    {
        public static readonly AttachedProperty<IReorderTarget> TargetProperty =
            AvaloniaProperty.RegisterAttached<ItemsControl, IReorderTarget>(
                "Target",
                typeof(ListBoxReorder));

        public static void SetTarget(ItemsControl element, IReorderTarget value) => element.SetValue(TargetProperty, value);
        public static IReorderTarget GetTarget(ItemsControl element) => element.GetValue(TargetProperty);

        static ListBoxReorder()
        {
            TargetProperty.Changed.AddClassHandler<ItemsControl>(OnTargetChanged);
        }

        public static bool IsDragging(ItemsControl element) => element.GetValue(DragProperty) != null;

        public static readonly IReadOnlyList<KeyHint> IdleHints = new[]
        {
            new KeyHint(ValueKeyHints.Drag, "move"),
        };

        public static readonly IReadOnlyList<KeyHint> IdleHintsWithMenu = new[]
        {
            new KeyHint(ValueKeyHints.Drag, "move"),
            new KeyHint(ValueKeyHints.RightClick, "menu"),
        };

        public static readonly IReadOnlyList<KeyHint> DraggingHints = new[]
        {
            new KeyHint(new[] { ValueKeyHints.RightClick, ValueKeyHints.Escape }, "cancel"),
        };

        // The hints of the part that moves an item. Null when the item is not the content of an item of a list that can move its items.
        public static IReadOnlyList<KeyHint>? IdleHintsOf(Control item)
        {
            if (!CanMove(item))
                return null;

            if (item.ContextMenu != null)
                return IdleHintsWithMenu;

            return IdleHints;
        }

        // The logical parent of the content of an item is the container of the item.
        private static bool CanMove(Control item)
        {
            if (item.Parent is not Control container || item.FindAncestorOfType<ItemsControl>() is not { } list)
                return false;

            return GetTarget(list) != null && list.IndexFromContainer(container) >= 0;
        }

        private static void OnTargetChanged(ItemsControl listBox, AvaloniaPropertyChangedEventArgs e)
        {
            if (e.NewValue != null)
            {
                listBox.AddHandler(InputElement.PointerPressedEvent, OnPointerPressed, global::Avalonia.Interactivity.RoutingStrategies.Tunnel);
                listBox.AddHandler(InputElement.PointerMovedEvent, OnPointerMoved, global::Avalonia.Interactivity.RoutingStrategies.Tunnel);
                listBox.AddHandler(InputElement.PointerReleasedEvent, OnPointerReleased, global::Avalonia.Interactivity.RoutingStrategies.Tunnel);
                listBox.AddHandler(InputElement.PointerCaptureLostEvent, OnPointerCaptureLost, global::Avalonia.Interactivity.RoutingStrategies.Tunnel);
                listBox.DetachedFromVisualTree += OnListBoxDetachedFromVisualTree;
            }
            else
            {
                listBox.RemoveHandler(InputElement.PointerPressedEvent, OnPointerPressed);
                listBox.RemoveHandler(InputElement.PointerMovedEvent, OnPointerMoved);
                listBox.RemoveHandler(InputElement.PointerReleasedEvent, OnPointerReleased);
                listBox.RemoveHandler(InputElement.PointerCaptureLostEvent, OnPointerCaptureLost);
                listBox.DetachedFromVisualTree -= OnListBoxDetachedFromVisualTree;
                listBox.GetValue(DragProperty)?.CancelMode();
                RemoveIndicator(listBox);
            }
        }

        private static void OnListBoxDetachedFromVisualTree(object? sender, VisualTreeAttachmentEventArgs e)
        {
            var listBox = (ItemsControl)sender!;
            listBox.GetValue(DragProperty)?.CancelMode();
            RemoveIndicator(listBox);
        }

        private static readonly AttachedProperty<Point?> PressPointProperty =
            AvaloniaProperty.RegisterAttached<ItemsControl, Point?>("PressPoint", typeof(ListBoxReorder));

        private static readonly AttachedProperty<int> PressIndexProperty =
            AvaloniaProperty.RegisterAttached<ItemsControl, int>("PressIndex", typeof(ListBoxReorder), -1);

        private static readonly AttachedProperty<ReorderDrag?> DragProperty =
            AvaloniaProperty.RegisterAttached<ItemsControl, ReorderDrag?>("Drag", typeof(ListBoxReorder));

        private static void OnPointerPressed(object? sender, PointerPressedEventArgs e)
        {
            var listBox = (ItemsControl)sender!;
            if (!e.GetCurrentPoint(listBox).Properties.IsLeftButtonPressed)
                return;

            // Walk up until an ancestor is recognized as an item container of this items control.
            var index = -1;
            for (var visual = e.Source as Visual; visual != null; visual = visual.GetVisualParent())
            {
                if (visual is Control candidate)
                {
                    var candidateIndex = listBox.IndexFromContainer(candidate);
                    if (candidateIndex >= 0)
                    {
                        index = candidateIndex;
                        break;
                    }
                }
            }

            if (index < 0)
                return;

            listBox.SetValue(PressPointProperty, e.GetPosition(listBox));
            listBox.SetValue(PressIndexProperty, index);
        }

        private static void OnPointerMoved(object? sender, PointerEventArgs e)
        {
            var listBox = (ItemsControl)sender!;
            var target = GetTarget(listBox);
            if (target == null)
                return;

            if (listBox.GetValue(DragProperty) is { } drag)
            {
                if (!e.GetCurrentPoint(listBox).Properties.IsLeftButtonPressed)
                    return;

                drag.Track(e.GetPosition(listBox));
                return;
            }

            var pressPoint = listBox.GetValue(PressPointProperty);
            var pressIndex = listBox.GetValue(PressIndexProperty);

            if (pressPoint == null || pressIndex < 0)
                return;

            if (!e.GetCurrentPoint(listBox).Properties.IsLeftButtonPressed)
            {
                listBox.SetValue(PressPointProperty, null);
                listBox.SetValue(PressIndexProperty, -1);
                return;
            }

            // The drag handle sets DragHandleIsPressed, matching the WPF gong StartDrag guard.
            if (!target.DragHandleIsPressed)
                return;

            var current = e.GetPosition(listBox);
            if (!DragStartRules.IsDrag(pressPoint.Value, current))
                return;

            listBox.SetValue(PressPointProperty, null);
            listBox.SetValue(PressIndexProperty, -1);
            listBox.SetValue(DragProperty, ReorderDrag.Start(listBox, target, pressIndex, e.Pointer, current));
            e.Pointer.Capture(listBox);
        }

        // The release can come at another point than the last move, so the place is read again.
        private static void OnPointerReleased(object? sender, PointerReleasedEventArgs e)
        {
            var listBox = (ItemsControl)sender!;
            if (listBox.GetValue(DragProperty) is not { } drag)
                return;

            drag.Track(e.GetPosition(listBox));
            drag.CommitMode();
        }

        // Capture can be lost without a normal release - e.g. the window loses focus mid-drag.
        // Cancels cleanly rather than leaving the drag state stuck.
        private static void OnPointerCaptureLost(object? sender, PointerCaptureLostEventArgs e)
        {
            var listBox = (ItemsControl)sender!;
            listBox.GetValue(DragProperty)?.CancelMode();
        }

        private static int ComputeInsertIndex(ItemsControl listBox, Point position)
        {
            var count = listBox.ItemCount;
            for (var i = 0; i < count; i++)
            {
                if (listBox.ContainerFromIndex(i) is not Control container)
                    continue;

                var bounds = container.Bounds;
                var topLeft = container.TranslatePoint(new Point(0, 0), listBox) ?? bounds.TopLeft;
                var midY = topLeft.Y + bounds.Height / 2;
                if (position.Y < midY)
                    return i;
            }
            return count;
        }

        private static double IndicatorY(ItemsControl listBox, int insertIndex)
        {
            if (listBox.ItemCount == 0)
                return 0;

            if (insertIndex < listBox.ItemCount && listBox.ContainerFromIndex(insertIndex) is Control container)
            {
                var top = container.TranslatePoint(new Point(0, 0), listBox)?.Y ?? 0;

                // The line is in the middle of the gap that the panel puts between two items.
                if (insertIndex > 0 && listBox.ContainerFromIndex(insertIndex - 1) is Control previous)
                {
                    var previousBottom = (previous.TranslatePoint(new Point(0, 0), listBox)?.Y ?? 0) + previous.Bounds.Height;
                    return (previousBottom + top) / 2;
                }

                return top;
            }

            if (listBox.ContainerFromIndex(listBox.ItemCount - 1) is Control last)
            {
                var topLeft = last.TranslatePoint(new Point(0, 0), listBox) ?? default;
                return topLeft.Y + last.Bounds.Height;
            }
            return 0;
        }

        private static readonly AttachedProperty<InsertionIndicator> IndicatorProperty =
            AvaloniaProperty.RegisterAttached<ItemsControl, InsertionIndicator>("Indicator", typeof(ListBoxReorder));

        private static void ShowIndicator(ItemsControl listBox, double y)
        {
            var indicator = listBox.GetValue(IndicatorProperty);
            if (indicator == null)
            {
                var layer = AdornerLayer.GetAdornerLayer(listBox);
                if (layer == null)
                    return;

                indicator = new InsertionIndicator();
                AdornerLayer.SetAdornedElement(indicator, listBox);
                layer.Children.Add(indicator);
                listBox.SetValue(IndicatorProperty, indicator);
            }

            indicator.LineY = y;
            indicator.IsVisible = true;
            indicator.InvalidateVisual();
        }

        private static void HideIndicator(ItemsControl listBox)
        {
            var indicator = listBox.GetValue(IndicatorProperty);
            if (indicator != null)
                indicator.IsVisible = false;
        }

        // The adorner layer is a different subtree from the listBox, so its ancestor lookup
        // (AdornerLayer.GetAdornerLayer) cannot be relied on once the listBox itself has already
        // detached; the indicator's own former parent is used instead.
        private static void RemoveIndicator(ItemsControl listBox)
        {
            var indicator = listBox.GetValue(IndicatorProperty);
            if (indicator == null)
                return;

            if (indicator.Parent is Panel layer)
                layer.Children.Remove(indicator);
            listBox.ClearValue(IndicatorProperty);
        }

        // One drag of an item. A drop commits it. Escape, a right press or a lost capture cancels it and moves nothing.
        private sealed class ReorderDrag : IModeTemporary
        {
            private readonly Cursor moveCursor = DragCursorMove.Create();
            private readonly ItemsControl listBox;
            private readonly IReorderTarget target;
            private readonly int sourceIndex;
            private readonly IPointer pointer;
            private Point position;
            private PressEndsMode? pressEnds;
            private IReadOnlyList<KeyHint>? listHints;
            private bool ended;

            private ReorderDrag(ItemsControl listBox, IReorderTarget target, int sourceIndex, IPointer pointer, Point position)
            {
                this.listBox = listBox;
                this.target = target;
                this.sourceIndex = sourceIndex;
                this.pointer = pointer;
                this.position = position;
            }

            public static ReorderDrag Start(ItemsControl listBox, IReorderTarget target, int sourceIndex, IPointer pointer, Point position)
            {
                var drag = new ReorderDrag(listBox, target, sourceIndex, pointer, position);
                drag.ShowDraggingHints();
                drag.pressEnds = PressEndsMode.StartTakingClick(listBox, drag);
                return drag;
            }

            // The list is the owner of the mode, so the footer shows its hints until the drag ends.
            private void ShowDraggingHints()
            {
                listHints = KeyHintSource.GetHints(listBox);
                KeyHintSource.SetHints(listBox, DraggingHints);
            }

            public bool IsInMode => !ended;

            // The position is in the units of the list.
            public void Track(Point at)
            {
                position = at;
                var insertIndex = ComputeInsertIndex(listBox, position);
                if (target.CanDrop(sourceIndex, insertIndex))
                {
                    ShowIndicator(listBox, IndicatorY(listBox, insertIndex));
                    listBox.Cursor = moveCursor;
                }
                else
                {
                    HideIndicator(listBox);
                    listBox.Cursor = null;
                }
            }

            public void CommitMode()
            {
                if (ended)
                    return;

                var insertIndex = ComputeInsertIndex(listBox, position);
                var canDrop = target.CanDrop(sourceIndex, insertIndex);
                End();
                if (canDrop)
                    target.Dropped(sourceIndex, insertIndex);
            }

            public void CancelMode()
            {
                if (ended)
                    return;

                End();
            }

            // The release of the capture comes back as a capture lost, which then does nothing.
            private void End()
            {
                ended = true;
                listBox.ClearValue(DragProperty);
                pressEnds?.Dispose();
                pressEnds = null;
                KeyHintSource.SetHints(listBox, listHints);
                HideIndicator(listBox);
                listBox.Cursor = null;
                target.DragHandleIsPressed = false;
                if (ReferenceEquals(pointer.Captured, listBox))
                    pointer.Capture(null);
            }
        }

        private class InsertionIndicator : Control
        {
            public double LineY { get; set; }

            public InsertionIndicator()
            {
                IsHitTestVisible = false;
            }

            public override void Render(DrawingContext context)
            {
                var brush = ThemeResource.Find<IBrush>(this, "AccentBrush") ?? Brushes.Gray;
                var pen = new Pen(brush, 2);
                context.DrawLine(pen, new Point(0, LineY), new Point(Bounds.Width, LineY));
            }
        }
    }
}
