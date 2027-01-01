// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using CMiX.Core;
using CMiX.Core.Assets.Mesh;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Text;
using CMiX.Studio.Avalonia.Preview.Guides;
using CMiX.UI.Themes;
using Material.Icons;

namespace CMiX.Studio.Avalonia.Shell.Themes;

// The icon keys of the Studio: the parts of the Studio and the message icons. App.Initialize calls Register before the XAML loads.
public static class StudioIcons
{
    public static void Register()
    {
        Icons.Register("NewLayer", MaterialIconKind.LayersPlus);
        Icons.Register("Coloration", MaterialIconKind.PaletteSwatch);
        Icons.Register("Geometry", MaterialIconKind.CubeOutline);
        Icons.Register("PostFX", MaterialIconKind.AutoFix);
        Icons.Register("Texture", MaterialIconKind.TextureBox);
        Icons.Register("HSL", MaterialIconKind.Tune);
        Icons.Register("Transform3D", MaterialIconKind.AxisArrow);
        Icons.Register("BrightnessContrast", MaterialIconKind.ContrastBox);
        Icons.Register("TexTransform", MaterialIconKind.Resize);
        Icons.Register("Network", MaterialIconKind.LanPending);
        Icons.Register("Resources", MaterialIconKind.Database);
        Icons.Register("Mask", MaterialIconKind.CircleBox);
        Icons.Register("MaskOff", MaterialIconKind.CheckboxBlank);
        Icons.Register("Cube", MaterialIconKind.Cube);
        Icons.Register("CubeCol", MaterialIconKind.CubeScan);
        Icons.Register("LayerScene", MaterialIconKind.Layers);
        Icons.Register("Entity", MaterialIconKind.Shape);
        Icons.Register("FullscreenQuad", MaterialIconKind.FitToScreenOutline);
        Icons.Register("Composition", MaterialIconKind.ViewQuilt);
        Icons.Register("Scene", MaterialIconKind.MovieOpen);
        Icons.Register("Scheduler", MaterialIconKind.CalendarClock);
        Icons.Register("Playlist", MaterialIconKind.PlaylistMusic);
        Icons.Register("World", MaterialIconKind.Earth);
        Icons.Register("MeshLight", MaterialIconKind.Lightbulb);
        Icons.Register("Camera", MaterialIconKind.Camera);
        Icons.Register("Beat", MaterialIconKind.Metronome);
        Icons.Register("TextIcon", MaterialIconKind.FormatText);
        Icons.Register("Inspector", MaterialIconKind.TuneVariant);
        Icons.Register("Tree", MaterialIconKind.FileTree);
        Icons.Register("TreeFilter", MaterialIconKind.FilterOutline);
        Icons.Register("Tabs", MaterialIconKind.TabUnselected);
        Icons.Register("Filter", MaterialIconKind.ImageFilterBlackWhite);
        Icons.Register("Modifier", MaterialIconKind.Wrench);
        Icons.Register("Modulator", MaterialIconKind.SineWave);
        Icons.Register("Error", MaterialIconKind.AlertCircle);
        Icons.Register("Info", MaterialIconKind.Information);
        Icons.Register("Preview", MaterialIconKind.Monitor);
        Icons.Register("Fit", MaterialIconKind.FitToScreenOutline);
        Icons.Register("View", MaterialIconKind.SetCenter);
        Icons.Register("Lock", MaterialIconKind.Lock);
        Icons.Register("ClockLink", MaterialIconKind.LinkVariant);
        Icons.Register("ClockMidi", MaterialIconKind.Midi);
        Icons.Register("Bipolar", MaterialIconKind.PlusMinusVariant);
        Icons.Register("AlignTop", MaterialIconKind.FormatVerticalAlignTop);
        Icons.Register("AlignMiddle", MaterialIconKind.FormatVerticalAlignCenter);
        Icons.Register("AlignBottom", MaterialIconKind.FormatVerticalAlignBottom);

        Icons.RegisterValue(TextHorizontalAlignment.Left, "AlignLeft");
        Icons.RegisterValue(TextHorizontalAlignment.Center, "AlignCenter");
        Icons.RegisterValue(TextHorizontalAlignment.Right, "AlignRight");

        Icons.RegisterValue(TextAlignment.Leading, "AlignLeft");
        Icons.RegisterValue(TextAlignment.Trailing, "AlignRight");
        Icons.RegisterValue(TextAlignment.Center, "AlignCenter");
        Icons.RegisterValue(TextAlignment.Justified, "AlignJustify");

        Icons.RegisterValue(ParagraphAlignment.Near, "AlignTop");
        Icons.RegisterValue(ParagraphAlignment.Center, "AlignMiddle");
        Icons.RegisterValue(ParagraphAlignment.Far, "AlignBottom");

        Icons.RegisterValue(TextAnchor.TopLeft, "AnchorTopLeft");
        Icons.RegisterValue(TextAnchor.TopCenter, "AnchorTop");
        Icons.RegisterValue(TextAnchor.TopRight, "AnchorTopRight");
        Icons.RegisterValue(TextAnchor.MiddleLeft, "AnchorLeft");
        Icons.RegisterValue(TextAnchor.Center, "AnchorCenter");
        Icons.RegisterValue(TextAnchor.MiddleRight, "AnchorRight");
        Icons.RegisterValue(TextAnchor.BottomLeft, "AnchorBottomLeft");
        Icons.RegisterValue(TextAnchor.BottomCenter, "AnchorBottom");
        Icons.RegisterValue(TextAnchor.BottomRight, "AnchorBottomRight");

        Icons.RegisterValues(new Dictionary<MeshType, MaterialIconKind>
        {
            [MeshType.Plane] = MaterialIconKind.Square,
            [MeshType.Box] = MaterialIconKind.Cube,
            [MeshType.Sphere] = MaterialIconKind.Sphere,
            [MeshType.Torus] = MaterialIconKind.CircleOutline,
            [MeshType.Cone] = MaterialIconKind.Cone,
            [MeshType.Cylinder] = MaterialIconKind.Cylinder,
            [MeshType.FromFile] = MaterialIconKind.FileOutline,
            [MeshType.Text] = MaterialIconKind.FormatText,
        });

        Icons.RegisterValues(new Dictionary<StepDirection, MaterialIconKind>
        {
            [StepDirection.Forward] = MaterialIconKind.ArrowRight,
            [StepDirection.Backward] = MaterialIconKind.ArrowLeft,
            [StepDirection.PingPong] = MaterialIconKind.SwapHorizontal,
            [StepDirection.Random] = MaterialIconKind.Shuffle,
        });

        Icons.RegisterValues(new Dictionary<PreviewGuide, MaterialIconKind>
        {
            [PreviewGuide.Center] = MaterialIconKind.GridLarge,
            [PreviewGuide.Thirds] = MaterialIconKind.Grid,
            [PreviewGuide.Grid] = MaterialIconKind.ViewComfy,
        });
        RegisterPath(PreviewGuide.GoldenRatio, "M4,2H20A2,2 0 0,1 22,4V20A2,2 0 0,1 20,22H4A2,2 0 0,1 2,20V4A2,2 0 0,1 4,2M4,4V9H9V4ZM11,4V9H13V4ZM15,4V9H20V4ZM4,11V13H9V11ZM11,11V13H13V11ZM15,11V13H20V11ZM4,15V20H9V15ZM11,15V20H13V15ZM15,15V20H20V15Z");
        RegisterPath(PreviewGuide.InnerSquares, "M4,4H20A2,2 0 0,1 22,6V18A2,2 0 0,1 20,20H4A2,2 0 0,1 2,18V6A2,2 0 0,1 4,4M4,6V18H9V6ZM11,6V18H13V6ZM15,6V18H20V6Z");
        RegisterPath(PreviewGuide.Diagonals, "M4,2H20A2,2 0 0,1 22,4V20A2,2 0 0,1 20,22H4A2,2 0 0,1 2,20V4A2,2 0 0,1 4,2M5.41,4H18.59L12,10.59ZM20,5.41V18.59L13.41,12ZM18.59,20H5.41L12,13.41ZM4,18.59V5.41L10.59,12Z");
        RegisterPath(PreviewGuide.DynamicSymmetry, "M4,4H20A2,2 0 0,1 22,6V18A2,2 0 0,1 20,20H4A2,2 0 0,1 2,18V6A2,2 0 0,1 4,4M5.67,6H18.75L14.04,12.28ZM20,7.67V16.75L15.64,13.48ZM18.33,18H5.25L9.96,11.72ZM4,16.33V7.25L8.36,10.52Z");
        RegisterPath(PreviewGuide.Radial, "M12,2A10,10 0 0,1 22,12A10,10 0 0,1 12,22A10,10 0 0,1 2,12A10,10 0 0,1 12,2M13,10.27L13,4.06A8,8 0 0,1 18.37,7.17ZM14,12L19.37,8.9A8,8 0 0,1 19.37,15.1ZM13,13.73L18.37,16.83A8,8 0 0,1 13,19.94ZM11,13.73L11,19.94A8,8 0 0,1 5.63,16.83ZM10,12L4.63,15.1A8,8 0 0,1 4.63,8.9ZM11,10.27L5.63,7.17A8,8 0 0,1 11,4.06Z");
    }

    // The guides that no MaterialIconKind shows.
    private static void RegisterPath(PreviewGuide guide, string path)
    {
        var key = $"{nameof(PreviewGuide)}.{guide}";
        Icons.Register(key, path);
        Icons.RegisterValue(guide, key);
    }
}
