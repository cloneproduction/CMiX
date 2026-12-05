// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Controls;
using CMiX.Studio.Avalonia.Views.Controls.Layer;
using CMiX.Studio.Avalonia.Views;
using CMiX.UI.Controls.Collection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests
{
    // The list of each slot has the kind colour on the icons of its rows. The colour list has no kind.
    public class ListPrefabSlotItemIconBrushTests : IDisposable
    {
        private readonly TestWindows windows = new();

        public void Dispose() => windows.Dispose();

        private static Color Token(string key)
        {
            var application = Application.Current!;

            Assert.True(application.TryGetResource(key, application.ActualThemeVariant, out var value), $"The token {key} is missing.");
            return ((ISolidColorBrush)value!).Color;
        }

        private ListBoxCMiX ListOf(Control view)
        {
            windows.Add(new Window { Content = view, Width = 400, Height = 800 }).Show();
            Dispatcher.UIThread.RunJobs();
            return view.GetVisualDescendants().OfType<ListBoxCMiX>().First();
        }

        private static Color ColorOf(IBrush? brush) => Assert.IsAssignableFrom<ISolidColorBrush>(brush).Color;

        [AvaloniaFact]
        public void Show_TheEntityList_HasTheEntityColour() =>
            Assert.Equal(Token("CategoryEntityBrush"), ColorOf(ListOf(new TabLayerEntity()).ItemIconBrush));

        [AvaloniaFact]
        public void Show_TheCameraList_HasTheCameraColour() =>
            Assert.Equal(Token("CategoryCameraBrush"), ColorOf(ListOf(new TabLayerCamera()).ItemIconBrush));

        [AvaloniaFact]
        public void Show_TheLightList_HasTheLightColour() =>
            Assert.Equal(Token("CategoryLightBrush"), ColorOf(ListOf(new TabLayerLight()).ItemIconBrush));

        [AvaloniaFact]
        public void Show_TheTextureList_HasTheTextureColour() =>
            Assert.Equal(Token("CategoryTextureBrush"), ColorOf(ListOf(new DiffuseTexture()).ItemIconBrush));

        [AvaloniaFact]
        public void Show_TheColourList_HasNoBrush() =>
            Assert.Null(ListOf(new ColorPaletteModifier()).ItemIconBrush);
    }
}
