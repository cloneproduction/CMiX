// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;
using CMiX.Studio.Avalonia.Tests.Support;

namespace CMiX.Studio.Avalonia.Tests
{
    // The caption of a control shows the label of its value. A written caption fails this test, unless the control
    // is a ContentCaptioned, the view is in Skipped, or the caption is in Allowed with its reason.
    public class CaptionBindingTests
    {
        private const string ViewsFolder = "CMiX.Studio.Avalonia/Views";

        private static readonly Regex Comment = new("<!--.*?-->", RegexOptions.Singleline | RegexOptions.Compiled);
        private static readonly Regex Tag = new(@"<([\w:.]+)((?:\s+[\w:.]+\s*=\s*""[^""]*"")*)\s*/?>", RegexOptions.Compiled);
        private static readonly Regex Caption = new(@"(?<![\w:.])Caption\s*=\s*""([^""]*)""", RegexOptions.Compiled);

        private const string NoLabelYet = "The owner sets no label yet.";
        private const string NotACoreValue = "Not a Core value.";
        private const string TextDiffers = "The caption text differs from the label of the value.";
        private const string ShortCaption = "The card shows the short name under the full name, as Blender shows X, Y and Z under Location.";
        private const string NoVectorLabel = "The vector has no label, or the view shows values that no vector holds.";
        private const string VectorPart = "In a filter the label of the part holds the name of the vector.";

        // A folder (ends with /) or a file under Views, a caption or null for every caption, and why the scan skips it.
        private static readonly (string Path, string? Caption, string Reason)[] Skipped =
        {
            ("Assets/Mesh/", null, NoLabelYet),
            ("Compositing/", null, NoLabelYet),
            ("Entities/", null, NoLabelYet),
            ("Materials/", null, NoLabelYet),
            ("Modulation/Modifiers/Color/ColorPaletteModifier.axaml", null, NoLabelYet),
            ("Modulation/Modifiers/Text/SplitModifier.axaml", null, NoLabelYet),
            ("Modulation/Modifiers/Transform/FlipModifier.axaml", null, NoLabelYet),
            ("Rendering/", null, NoLabelYet),
            ("Texturing/MaskTexture.axaml", null, NoLabelYet),
            ("Texturing/SamplerState.axaml", null, NoLabelYet),
            ("Texturing/Sources/TouchBlob.axaml", null, NoLabelYet),
            ("Texturing/Sources/TypeWriter.axaml", null, NoLabelYet),
            ("Texturing/Texture.axaml", null, NoLabelYet),
            ("Texturing/TextureResolution.axaml", null, NoLabelYet),
            ("Transformation/Transform2D.axaml", null, NoLabelYet),
            ("Transformation/TransformSRT.axaml", null, NoLabelYet),
            ("Modulation/Modifiers/Color/ColorModifier.axaml", "Color Mode", NoLabelYet),
            ("Modulation/Modifiers/Layer/RenderRandomEntityModifier.axaml", "Entity Type", NoLabelYet),
            ("Modulation/Modifiers/Layer/RenderSequenceEntityModifier.axaml", "Entity Type", NoLabelYet),
            ("Modulation/Modifiers/ModifierModeSelector.axaml", "Type", NoLabelYet),
            ("Modulation/Modifiers/Transform/TransformSRTModifier.axaml", "Flip", NoLabelYet),
            ("Texturing/Sources/BubbleNoise.axaml", "Background", NoLabelYet),
            ("Texturing/Sources/BubbleNoise.axaml", "Bubble", NoLabelYet),
            ("Texturing/Sources/CheckerBoard.axaml", "Color A", NoLabelYet),
            ("Texturing/Sources/CheckerBoard.axaml", "Color B", NoLabelYet),
            ("Texturing/Sources/Gradient.axaml", "From", NoLabelYet),
            ("Texturing/Sources/Gradient.axaml", "To", NoLabelYet),
            ("Texturing/Sources/Gradient.axaml", "Horizontal", NoLabelYet),
            ("Texturing/Sources/GradientMesh.axaml", "Color 1", NoLabelYet),
            ("Texturing/Sources/GradientMesh.axaml", "Color 2", NoLabelYet),
            ("Texturing/Sources/GradientMesh.axaml", "Color 3", NoLabelYet),
            ("Texturing/Sources/GradientMesh.axaml", "Color 4", NoLabelYet),
            ("Texturing/Sources/GradientMesh.axaml", "Type", NoLabelYet),
            ("Texturing/Sources/Liquish.axaml", "Color A", NoLabelYet),
            ("Texturing/Sources/Liquish.axaml", "Color B", NoLabelYet),
            ("Texturing/Sources/Liquish.axaml", "Color C", NoLabelYet),
            ("Texturing/Sources/SequencePlayer.axaml", "Image Folder", NoLabelYet),
            ("Texturing/Sources/SequencePlayer.axaml", "FPS", NoLabelYet),
            ("Texturing/Filters/TransformTexture.axaml", "Sample Mode", NoLabelYet),
            ("Modulation/Modulators/", null, NoLabelYet),
            ("Areas/PanelInspector.axaml", null, NotACoreValue),
            ("Dialogs/", null, NotACoreValue),
            ("Modulation/PanelModulatable.axaml", null, NotACoreValue),
            ("Modulation/SectionEntityModifiers.axaml", null, NotACoreValue),
            ("Networking/", null, NotACoreValue),
            ("Tempo/", null, NotACoreValue),
            ("Texturing/PanelFilter.axaml", null, NotACoreValue),
        };

        // A file under Views, the caption, and why it stays written text.
        private static readonly (string File, string Caption, string Reason)[] Allowed =
        {
            ("Texturing/Filters/Pixelate.axaml", "Factor", "The control shows the X and the Y of the filter, and no vector holds them."),
            ("Texturing/Filters/ShiftRGB.axaml", "Factors", "The expander Channels already says what the factors move."),
            ("Texturing/Filters/Convolution.axaml", "Top", "The card names the place of the row Row0 in the kernel grid."),
            ("Texturing/Filters/Convolution.axaml", "Middle", "The card names the place of the row Row1 in the kernel grid."),
            ("Texturing/Filters/Convolution.axaml", "Bottom", "The card names the place of the row Row2 in the kernel grid."),
            ("Texturing/PlayerTransport.axaml", "Play", TextDiffers),
            ("Texturing/PlayerTransport.axaml", "Loop", TextDiffers),
            ("Texturing/UVTransform.axaml", "Translate", TextDiffers),
            ("Modulation/Modifiers/Compositing/AlphaModifier.axaml", "Alpha", TextDiffers),
            ("Modulation/Modifiers/Transform/GridModifier.axaml", "Y", ShortCaption),
            ("Modulation/Modifiers/Transform/GridModifier.axaml", "Z", ShortCaption),
            ("Modulation/Modifiers/Transform/TransformSRTModifier.axaml", "Uniform", ShortCaption),
            ("Modulation/Modifiers/Transform/TransformSRTModifier.axaml", "Y", ShortCaption),
            ("Modulation/Modifiers/Transform/TransformSRTModifier.axaml", "Z", ShortCaption),
            ("Texturing/Sources/SequencePlayer.axaml", "Seek Frame", TextDiffers),
            ("Texturing/Sources/VideoPlayer.axaml", "Seek Frame", TextDiffers),
            ("Modulation/Modifiers/Camera/TargetModifier.axaml", "Target", NoVectorLabel),
            ("Modulation/Modifiers/Transform/CircularSpreadModifier.axaml", "Width", NoVectorLabel),
            ("Modulation/Modifiers/Transform/RotationModifier.axaml", "Rotation", NoVectorLabel),
            ("Modulation/Modifiers/Transform/ScaleModifier.axaml", "Scale", NoVectorLabel),
            ("Modulation/Modifiers/Transform/TexCoordModifier.axaml", "Translate", TextDiffers),
            ("Modulation/Modifiers/Transform/TranslateModifier.axaml", "Position", NoVectorLabel),
            ("Texturing/Sources/CheckerBoard.axaml", "Cell Count", NoVectorLabel),
            ("Texturing/Sources/Liquish.axaml", "Scale", NoVectorLabel),
            ("Modulation/Editors/Vector2Modulatable.axaml", "Y", VectorPart),
            ("Modulation/Editors/Vector3Modulatable.axaml", "Y", VectorPart),
            ("Modulation/Editors/Vector3Modulatable.axaml", "Z", VectorPart),
            ("Modulation/Editors/Vector4Modulatable.axaml", "Y", VectorPart),
            ("Modulation/Editors/Vector4Modulatable.axaml", "Z", VectorPart),
            ("Modulation/Editors/Vector4Modulatable.axaml", "W", VectorPart),
        };

        private static IEnumerable<(string File, string Element, string Caption)> WrittenCaptions()
        {
            var folder = Path.Combine(SourceTree.Root(), ViewsFolder);
            foreach (var file in Directory.GetFiles(folder, "*.axaml", SearchOption.AllDirectories))
            {
                var relative = Path.GetRelativePath(folder, file).Replace('\\', '/');
                var text = Comment.Replace(File.ReadAllText(file), match => new string(' ', match.Length));
                foreach (Match tag in Tag.Matches(text))
                {
                    var caption = Caption.Match(tag.Groups[2].Value);
                    if (!caption.Success)
                        continue;

                    if (caption.Groups[1].Value.StartsWith("{Binding", StringComparison.Ordinal))
                        continue;

                    if (tag.Groups[1].Value.EndsWith("ContentCaptioned", StringComparison.Ordinal))
                        continue;

                    yield return (relative, tag.Groups[1].Value, caption.Groups[1].Value);
                }
            }
        }

        private static bool Covers((string Path, string? Caption, string Reason) skip, (string File, string Element, string Caption) written)
        {
            if (skip.Caption != null && skip.Caption != written.Caption)
                return false;

            if (skip.Path.EndsWith('/'))
                return written.File.StartsWith(skip.Path, StringComparison.Ordinal);

            return written.File == skip.Path;
        }

        private static bool IsSkipped((string File, string Element, string Caption) written) =>
            Skipped.Any(s => Covers(s, written));

        private static bool IsAllowed((string File, string Element, string Caption) written) =>
            Allowed.Any(a => a.File == written.File && a.Caption == written.Caption);

        [Fact]
        public void Scan_EveryView_BindsEveryCaptionOfAValue()
        {
            var wrong = WrittenCaptions()
                .Where(w => !IsSkipped(w) && !IsAllowed(w))
                .Select(w => $"{w.Element} Caption=\"{w.Caption}\" in {w.File}")
                .ToList();

            Assert.True(wrong.Count == 0,
                "Bind the caption to the label of the value, or add it to the list with its reason:" + Environment.NewLine + string.Join(Environment.NewLine, wrong));
        }

        [Fact]
        public void Allowed_EveryEntry_IsStillInTheFiles()
        {
            var all = WrittenCaptions().ToList();
            var staleAllowed = Allowed
                .Where(a => !all.Any(w => w.File == a.File && w.Caption == a.Caption))
                .Select(a => $"{a.Caption} in {a.File}");
            var staleSkipped = Skipped
                .Where(s => !all.Any(w => Covers(s, w)))
                .Select(s => $"{s.Caption ?? "every caption"} in {s.Path}");
            var stale = staleAllowed.Concat(staleSkipped).ToList();

            Assert.True(stale.Count == 0, "Take these out of the list, they are gone from the files:" + Environment.NewLine + string.Join(Environment.NewLine, stale));
        }
    }
}
