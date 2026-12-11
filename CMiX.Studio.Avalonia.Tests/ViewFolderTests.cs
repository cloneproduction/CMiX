// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using CMiX.Studio.Avalonia.Tests.Support;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests
{
    // A view with the name of a Core class is in the folder that the class has in CMiX.Core.
    public class ViewFolderTests
    {
        private const string ViewsFolder = "CMiX.Studio.Avalonia/Views/";
        private const string CoreFolder = "CMiX.Core/";

        private static readonly Regex ViewClass = new(@"x:Class=""CMiX\.Studio\.Avalonia\.Views\.(\w+)""", RegexOptions.Compiled);

        // A view that is not in the folder of its class, and the step of docs/plans/core-folders-plan.md that takes it out.
        private static readonly (string View, string Step)[] Exceptions =
        {
            ("Modifiers/Camera/OrbitModifier.axaml", "step 1.1"),
            ("Modifiers/Camera/TargetModifier.axaml", "step 1.1"),
            ("Modifiers/Camera/ZoomModifier.axaml", "step 1.1"),
            ("Modifiers/Color/ColorModifier.axaml", "step 1.1"),
            ("Modifiers/Compositing/AlphaModifier.axaml", "step 1.1"),
            ("Modifiers/Compositing/ComposableVisibilityModifier.axaml", "step 1.1"),
            ("Modifiers/Layer/RenderRandomEntityModifier.axaml", "step 1.1"),
            ("Modifiers/Layer/RenderSequenceEntityModifier.axaml", "step 1.1"),
            ("Modifiers/Text/CharWriterModifier.axaml", "step 1.1"),
            ("Modifiers/Transform/CircularSpreadModifier.axaml", "step 1.1"),
            ("Modifiers/Transform/FlipModifier.axaml", "step 1.1"),
            ("Modifiers/Transform/GridModifier.axaml", "step 1.1"),
            ("Modifiers/Transform/LinearModifier.axaml", "step 1.1"),
            ("Modifiers/Transform/RandomModifier.axaml", "step 1.1"),
            ("Modifiers/Transform/RotationModifier.axaml", "step 1.1"),
            ("Modifiers/Transform/ScaleModifier.axaml", "step 1.1"),
            ("Modifiers/Transform/TexCoordModifier.axaml", "step 1.1"),
            ("Modifiers/Transform/TranslateModifier.axaml", "step 1.1"),
            ("Modifiers/Transform/VisibilityModifier.axaml", "step 1.1"),
            ("Compositing/AmbientOcclusion.axaml", "step 1.2"),
            ("Compositing/LocalReflection.axaml", "step 1.2"),
            ("Entities/Camera/Camera.axaml", "step 1.2"),
            ("Entities/Camera/CameraSettings.axaml", "step 1.2"),
            ("Entities/Light/LightEntity.axaml", "step 1.2"),
            ("Entities/Light/LightSettings.axaml", "step 1.2"),
            ("Entities/Material/Material.axaml", "step 1.2"),
            ("Entities/Material/MaterialSettings.axaml", "step 1.2"),
            ("Entities/Mesh/Mesh.axaml", "step 1.2"),
            ("Entities/Mesh/Text3DSettings.axaml", "step 1.2"),
            ("Modifiers/Transform/TransformSRT.axaml", "step 1.2"),
            ("Texturing/Transform2D.axaml", "step 1.2"),
            ("Modifiers/Color/ColorPaletteModifier.axaml", "step 2.4"),
            ("Modifiers/Text/SplitModifier.axaml", "step 2.4"),
            ("Modifiers/Transform/BillboardModifier.axaml", "step 2.4"),
            ("Modifiers/Transform/TransformSRTModifier.axaml", "step 2.4"),
            ("Tempo/Easing.axaml", "step 2.5"),
            ("Tempo/Quantize.axaml", "step 2.5"),
            ("Entities/FullscreenQuad.axaml", "step 2.7"),
            ("Entities/TextEntity.axaml", "step 2.7"),
        };

        private static string Relative(string file) => SourceTree.Relative(file).Replace('\\', '/');

        private static string FolderOf(string file)
        {
            var end = file.LastIndexOf('/');
            if (end < 0)
                return "";

            return file[..end];
        }

        private static ILookup<string, string> CoreFolders() =>
            SourceTree.CSharpFiles()
                .Select(Relative)
                .Where(file => file.StartsWith(CoreFolder, StringComparison.Ordinal))
                .Select(file => file[CoreFolder.Length..])
                .ToLookup(file => Path.GetFileNameWithoutExtension(file), FolderOf);

        // The views of a Core class: the path of each view from the folder Views, with the folders of its class.
        private static Dictionary<string, List<string>> CoreFoldersOfViews()
        {
            var coreFolders = CoreFolders();
            var views = new Dictionary<string, List<string>>();

            foreach (var file in SourceTree.AxamlFiles())
            {
                var path = Relative(file);
                if (!path.StartsWith(ViewsFolder, StringComparison.Ordinal))
                    continue;

                var view = ViewClass.Match(File.ReadAllText(file));
                if (view.Success && coreFolders.Contains(view.Groups[1].Value))
                    views[path[ViewsFolder.Length..]] = coreFolders[view.Groups[1].Value].ToList();
            }

            return views;
        }

        private static List<string> ViewsInAnotherFolder(Dictionary<string, List<string>> views) =>
            views.Where(view => !view.Value.Contains(FolderOf(view.Key))).Select(view => view.Key).ToList();

        [Fact]
        public void Folder_OfEachView_IsTheFolderOfItsCoreClass()
        {
            var views = CoreFoldersOfViews();

            var wrong = ViewsInAnotherFolder(views)
                .Where(view => !Exceptions.Any(exception => exception.View == view))
                .Select(view => $"{view}, its class is in {string.Join(" and ", views[view])}")
                .ToList();

            Assert.True(views.Count > 50, $"Only {views.Count} views of a Core class were found. The scan is broken.");
            Assert.True(wrong.Count == 0,
                $"{wrong.Count} views are not in the folder of their Core class:{Environment.NewLine}{string.Join(Environment.NewLine, wrong)}");
        }

        [Fact]
        public void Exceptions_EveryEntry_IsStillNeeded()
        {
            var views = CoreFoldersOfViews();

            var needed = ViewsInAnotherFolder(views);
            var stale = Exceptions.Where(exception => !needed.Contains(exception.View)).Select(exception => exception.View).ToList();

            Assert.True(views.Count > 50, $"Only {views.Count} views of a Core class were found. The scan is broken.");
            Assert.True(stale.Count == 0,
                $"Take these out of the exceptions, the view is gone or in the right folder:{Environment.NewLine}{string.Join(Environment.NewLine, stale)}");
        }
    }
}
