// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using CMiX.Core.Factories;
using CMiX.Core.Texturing;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.UI.Controls.Choices;
using CMiX.UI.Positioning;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using CoreMaskTexture = CMiX.Core.Texturing.MaskTexture;

namespace CMiX.Studio.Avalonia.Tests.Views.Texturing;

// The two address modes are one stitched column.
public class SamplerStateViewTests : IDisposable
{
    private readonly TestWindows windows = new();
    private readonly CMiX.Core.Texturing.SamplerState sampler =
        ((CoreMaskTexture)TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(typeof(CoreMaskTexture))).SamplerState;

    public void Dispose() => windows.Dispose();

    private List<ComboBoxCaptioned> RowsOf(Control view)
    {
        windows.Add(new Window { Content = view, Width = 400, Height = 400 }).Show();
        TestServiceProviderFactory.Pump();
        return view.GetVisualDescendants().OfType<ComboBoxCaptioned>().ToList();
    }

    private List<ComboBoxCaptioned> ShowRows() =>
        RowsOf(new CMiX.Studio.Avalonia.Views.SamplerState { DataContext = sampler });

    private static ComboBox BoxOf(ComboBoxCaptioned row) => row.GetVisualDescendants().OfType<ComboBox>().Single();

    // The place of the box of the second row, from the box of the first row.
    private static Rect SecondBoxFromTheFirst(List<ComboBoxCaptioned> rows) =>
        new(BoxOf(rows[1]).TranslatePoint(default, BoxOf(rows[0]))!.Value, BoxOf(rows[1]).Bounds.Size);

    [AvaloniaFact]
    public void Show_TheAddressModes_KeepTheirCaptions()
    {
        Assert.Equal(new[] { "Address U", "V" }, ShowRows().Select(row => row.Caption));
    }

    [AvaloniaFact]
    public void Show_TheAddressModes_AreStitchedAsTwoComboBoxes()
    {
        var plain = RowsOf(new StackPanelPositioned { Children = { new ComboBoxCaptioned { Caption = "Address U" }, new ComboBoxCaptioned { Caption = "V" } } });

        var rows = ShowRows();

        Assert.Equal(ControlPosition.Top, PositionedControl.GetPosition(BoxOf(rows[0])));
        Assert.Equal(ControlPosition.Bottom, PositionedControl.GetPosition(BoxOf(rows[1])));
        Assert.Equal(BoxOf(plain[0]).Bounds.Size, BoxOf(rows[0]).Bounds.Size);
        Assert.Equal(SecondBoxFromTheFirst(plain), SecondBoxFromTheFirst(rows));
    }

    [AvaloniaFact]
    public void Pick_AnAddressMode_WritesOnlyItsValue()
    {
        var rows = ShowRows();

        BoxOf(rows[0]).SelectedItem = TextureAddressMode.Wrap;
        BoxOf(rows[1]).SelectedItem = TextureAddressMode.Clamp;

        Assert.Equal(TextureAddressMode.Wrap, sampler.AddressU.Value);
        Assert.Equal(TextureAddressMode.Clamp, sampler.AddressV.Value);
    }
}
