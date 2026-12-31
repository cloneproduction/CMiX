// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using CMiX.Core;
using CMiX.Core.Assets.Mesh;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Text;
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
    }
}
