// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia;
using Avalonia.Animation;
using Avalonia.Controls;
using Avalonia.Media.Transformation;
using CMiX.UI.Themes;

namespace CMiX.Studio.Avalonia.Views.Tree
{
    // Slides an entry of the tree with a render offset: the entry has its new top for the layout, and only the render moves, so a frame costs no layout.
    internal static class TreeEntrySlide
    {
        // The offset of the render from the top of the entry, also while it slides.
        public static double OffsetOf(Visual entry) => entry.RenderTransform?.Value.M32 ?? 0;

        // The top where the entry shows now.
        public static double ShownTopOf(Control entry) => PanelTreeEntries.GetTop(entry) + OffsetOf(entry);

        // The entry shows at shownTop at once, then slides to its top in the given time.
        public static void From(Control entry, double shownTop, TimeSpan duration)
        {
            var offset = shownTop - PanelTreeEntries.GetTop(entry);
            entry.Transitions = null;
            if (duration <= TimeSpan.Zero || offset == 0)
            {
                entry.RenderTransform = null;
                return;
            }

            entry.RenderTransform = TranslateBy(offset);
            entry.Transitions = new Transitions
            {
                new TransformOperationsTransition { Property = Visual.RenderTransformProperty, Duration = duration, Easing = ThemeMotion.Easing }
            };
            entry.RenderTransform = TransformOperations.Identity;
        }

        public static void Snap(Control entry)
        {
            entry.Transitions = null;
            entry.RenderTransform = null;
        }

        private static TransformOperations TranslateBy(double y)
        {
            var builder = TransformOperations.CreateBuilder(1);
            builder.AppendTranslate(0, y);
            return builder.Build();
        }
    }
}
