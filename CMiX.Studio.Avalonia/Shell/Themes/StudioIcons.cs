// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using CMiX.Core;
using CMiX.Core.Assets.Mesh;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Rendering.Lights;
using CMiX.Core.Text;
using CMiX.Core.Texturing;
using CMiX.Hap.Playback;
using CMiX.Studio.Avalonia.Preview.Guides;
using CMiX.UI.Themes;
using Material.Icons;
using VL.Lib.Mathematics;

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
        Icons.Register("SendToEngine", MaterialIconKind.Upload);
        Icons.Register("LoadFromEngine", MaterialIconKind.Download);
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
        Icons.Register("Home", MaterialIconKind.Home);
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

        Icons.Register("Seek", "M2,11H7.1A5,5 0 0,1 16.9,11H22V13H16.9A5,5 0 0,1 7.1,13H2Z");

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

        RegisterPath(TweenerTransition.Linear, "M3.41,22L2,20.59L20.59,2L22,3.41Z");
        RegisterPath(TweenerTransition.Sine, "M2,20C3.67,20 5.91,18.76 9.02,15.71C12.08,12.7 15.78,8.15 20.39,1.98L21.99,3.18C17.38,9.36 13.6,14.01 10.42,17.13C7.3,20.2 4.55,22 2,22Z");
        RegisterPath(TweenerTransition.Quad, "M2,20C5.57,20 8.56,18.93 11.42,16.21C14.33,13.44 17.13,8.93 20.16,1.99L22,2.79C18.93,9.81 16,14.61 12.8,17.65C9.56,20.75 6.06,22 2,22Z");
        RegisterPath(TweenerTransition.Cubic, "M2,20C6.65,20 10.17,19.22 12.99,16.71C15.85,14.17 18.17,9.72 20.06,2L22,2.47C20.08,10.32 17.64,15.26 14.32,18.21C10.96,21.19 6.86,22 2,22Z");
        RegisterPath(TweenerTransition.Quart, "M2,20C7.9,20 11.82,19.41 14.55,17.03C17.29,14.65 19.07,10.27 20.01,2L22,2.23C21.05,10.57 19.21,15.64 15.87,18.54C12.52,21.46 7.89,22 2,22Z");
        RegisterPath(TweenerTransition.Quint, "M2,20C9.53,20 13.59,19.62 16.03,17.4C18.46,15.18 19.52,10.89 20,2L22,2.11C21.53,10.84 20.5,16.02 17.38,18.87C14.26,21.72 9.29,22 2,22Z");
        RegisterPath(TweenerTransition.Expo, "M2,20C11.06,20 15.23,19.83 17.4,17.76C19.55,15.7 19.95,11.51 20,2L22,2.01C21.95,11.11 21.69,16.42 18.78,19.21C15.89,21.98 10.61,22 2,22Z");
        RegisterPath(TweenerTransition.Circular, "M2,22V20A18,18 0 0,0 20,2H22A20,20 0 0,1 2,22Z");
        RegisterPath(TweenerTransition.Elastic, "M2,13C3.31,13 3.96,13.95 4.3,14.4C4.67,14.9 4.25,15 5,15C6.25,15 5.93,13.91 6.56,12.16C7.03,10.83 7.86,8 10,8C12.76,8 13.61,12.33 14.2,14.77C15.07,18.38 15.66,20 16.3,20C17.12,20 18.2,18.77 18.98,15.04C19.7,11.64 20,6.98 20,2L22,2C22,7.02 21.7,11.86 20.94,15.46C20.25,18.73 18.98,22 16.3,22C13.64,22 12.83,17.62 12.25,15.23C11.39,11.67 10.74,10 10,10C8.75,10 9.07,11.09 8.44,12.84C7.97,14.17 7.14,17 5,17C3.69,17 3.04,16.05 2.7,15.6C2.33,15.1 2.75,15 2,15Z");
        RegisterPath(TweenerTransition.Back, "M2,14C4.71,14 6.62,15.82 8.13,17.28C9.79,18.87 10.98,20 12.5,20C14.66,20 16.52,18.46 17.89,15.23C19.26,12.03 20,7.43 20,2L22,2C22,7.57 21.24,12.47 19.73,16.02C18.23,19.54 15.84,22 12.5,22C10.02,22 8.21,20.13 6.74,18.72C5.13,17.18 3.79,16 2,16Z");
        RegisterPath(TweenerTransition.Bounce, "M2,22A3.5,5.5 0 0,1 7.38,17.36A4.5,11.5 0 0,1 14.69,13.88A8,20 0 0,1 22,2V4A6,18 0 0,0 16,22H14A2.5,9.5 0 0,0 9,22H7A1.5,3.5 0 0,0 4,22Z");
        RegisterPath(TweenerMode.In, "M6.79,18.5C10.61,18.5 13.88,17 16.21,14.23C18.55,11.45 20,7.32 20,2L22,2C22,7.68 20.45,12.3 17.74,15.52C15.01,18.75 11.18,20.5 6.79,20.5A2.5,2.5 0 1,1 6.79,18.5Z");
        RegisterPath(TweenerMode.Out, "M17.21,5.5C13.39,5.5 10.12,7 7.79,9.77C5.45,12.55 4,16.68 4,22L2,22C2,16.32 3.55,11.7 6.26,8.48C8.99,5.25 12.82,3.5 17.21,3.5A2.5,2.5 0 1,1 17.21,5.5Z");
        RegisterPath(TweenerMode.InOut, "M6.79,18.5C9.19,18.5 10.01,15.89 11.03,11.76C11.86,8.39 12.9,3.5 17.21,3.5A2.5,2.5 0 1,1 17.21,5.5C14.81,5.5 13.99,8.11 12.97,12.24C12.14,15.61 11.1,20.5 6.79,20.5A2.5,2.5 0 1,1 6.79,18.5Z");
        RegisterPath(TweenerMode.OutIn, "M2,22C2,18.41 2.64,15.67 3.96,13.8C5.33,11.87 7.34,11 9.71,11A2.5,2.5 0 0,1 14.29,11C16.13,11 17.47,10.37 18.41,9.05C19.39,7.67 20,5.41 20,2L22,2C22,5.59 21.36,8.33 20.04,10.2C18.67,12.13 16.66,13 14.29,13A2.5,2.5 0 0,1 9.71,13C7.87,13 6.53,13.63 5.59,14.95C4.61,16.33 4,18.59 4,22Z");

        Icons.RegisterValues(new Dictionary<WaveType, MaterialIconKind>
        {
            [WaveType.Cosine] = MaterialIconKind.CosineWave,
            [WaveType.Sine] = MaterialIconKind.SineWave,
            [WaveType.Sawtooth] = MaterialIconKind.SawtoothWave,
            [WaveType.Triangle] = MaterialIconKind.TriangleWave,
            [WaveType.Rectangle] = MaterialIconKind.SquareWave,
        });

        Icons.RegisterValues(new Dictionary<LightType, MaterialIconKind>
        {
            [LightType.SpotLight] = MaterialIconKind.SpotlightBeam,
            [LightType.PointLight] = MaterialIconKind.LightbulbOn,
            [LightType.AmbientLight] = MaterialIconKind.BlurRadial,
            [LightType.DirectionalLight] = MaterialIconKind.WhiteBalanceSunny,
        });

        Icons.RegisterValues(new Dictionary<PlayMode, MaterialIconKind>
        {
            [PlayMode.Loop] = MaterialIconKind.Repeat,
            [PlayMode.PingPong] = MaterialIconKind.SwapHorizontal,
            [PlayMode.PlayOnceAndEject] = MaterialIconKind.Eject,
            [PlayMode.PlayOnceAndHold] = MaterialIconKind.ArrowCollapseRight,
        });

        Icons.RegisterValues(new Dictionary<PlayDirection, MaterialIconKind>
        {
            [PlayDirection.Forward] = MaterialIconKind.ArrowRight,
            [PlayDirection.Backward] = MaterialIconKind.ArrowLeft,
        });

        // The ramp of a texture, then what the address mode shows beside it.
        RegisterPath(TextureAddressMode.Clamp, "M2,19L11,5V19ZM13,5H22V19H13Z");
        RegisterPath(TextureAddressMode.Mirror, "M2,19L11,5V19ZM13,5L22,19H13Z");
        RegisterPath(TextureAddressMode.Wrap, "M2,19L11,5V19ZM13,19L22,5V19Z");
        RegisterPath(TextureAddressMode.Border, "M2,19L11,5V19ZM13,5H22V19H13ZM15,7V17H20V7Z");
        RegisterPath(TextureAddressMode.MirrorOnce, "M2,5H5V19H2ZM6,5L11.5,19H6ZM12.5,19L18,5V19ZM19,5H22V19H19Z");
    }

    // A value that no MaterialIconKind shows.
    private static void RegisterPath<TEnum>(TEnum value, string path) where TEnum : struct, Enum
    {
        var key = $"{typeof(TEnum).Name}.{value}";
        Icons.Register(key, path);
        Icons.RegisterValue(value, key);
    }
}
