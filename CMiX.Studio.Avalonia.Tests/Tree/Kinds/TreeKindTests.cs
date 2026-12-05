// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Linq;
using CMiX.Core.Compositing;
using CMiX.Core.Modulation.Modifiers;
using CMiX.Core.Rendering.Cameras;
using CMiX.Core.Rendering.Lights;
using CMiX.Studio.Avalonia.Tree.Add;
using CMiX.Studio.Avalonia.Tree.Kinds;
using CMiX.Studio.Avalonia.Tree.Nodes;
using Xunit;
using Composition = CMiX.Core.Compositing.Composition;
using Layer = CMiX.Core.Compositing.Layer;

namespace CMiX.Studio.Avalonia.Tests.Tree.Kinds
{
    // One line of TreeKinds gives the kind, the icon, the add id and the label of a closed content type.
    public class TreeKindTests
    {
        [Theory]
        [InlineData(typeof(Composition), TreeCategory.Composable, TreeIcons.CompositionKey, "entry.add-composition", "Composition")]
        [InlineData(typeof(Layer), TreeCategory.Composable, TreeIcons.LayerKey, "entry.add-layer", "Layer")]
        [InlineData(typeof(Entity), TreeCategory.Entity, TreeIcons.EntityKey, "entry.add-entity", "Entity")]
        [InlineData(typeof(FullscreenQuad), TreeCategory.Entity, TreeIcons.FullscreenQuadKey, "entry.add-fullscreen-quad", "Fullscreen Quad")]
        [InlineData(typeof(TextEntity), TreeCategory.Entity, TreeIcons.TextEntityKey, "entry.add-text-entity", "Text")]
        [InlineData(typeof(Camera), TreeCategory.Camera, TreeIcons.CameraKey, "entry.add-camera", "Camera")]
        [InlineData(typeof(LightEntity), TreeCategory.Light, TreeIcons.LightKey, "entry.add-light", "Light")]
        public void Of_AClosedContentType_GivesItsLine(Type type, TreeCategory category, string iconKey, string addId, string label)
        {
            Assert.Equal(new TreeKind(type, category, iconKey, addId, label), TreeKinds.Of(type));
        }

        [Fact]
        public void All_TheTable_HasSevenTypesOnce()
        {
            Assert.Equal(7, TreeKinds.All.Select(kind => kind.Type).Distinct().Count());
            Assert.Equal(7, TreeKinds.All.Count);
        }

        [Fact]
        public void Of_AnOpenType_GivesNoLine()
        {
            Assert.Null(TreeKinds.Of(typeof(TranslateModifier)));
            Assert.Null(TreeIcons.OfType(typeof(TranslateModifier)));
        }

        [Fact]
        public void OfContent_ATypeWithNoLine_IsAnEntity()
        {
            Assert.Equal(TreeAddIds.Entity, TreeKinds.OfContent(typeof(TranslateModifier)).AddId);
            Assert.Equal(new AddEntry(TreeAddIds.Entity, "Entity"), AddableTypes.ContentEntryOf(typeof(TranslateModifier)));
        }
    }
}
