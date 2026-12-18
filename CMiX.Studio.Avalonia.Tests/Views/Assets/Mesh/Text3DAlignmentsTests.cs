// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Assets.Mesh;
using CMiX.Studio.Avalonia.Views.Assets.Mesh;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Assets.Mesh
{
    public class Text3DAlignmentsTests
    {
        [Fact]
        public void Horizontal_Values_HoldEveryValueOnce()
        {
            Assert.Equal(Enum.GetValues<Text3DHorizontalAlignment>().OrderBy(v => v), Text3DAlignments.Horizontal.OrderBy(v => v));
        }

        [Fact]
        public void Paragraph_Values_HoldEveryValueOnce()
        {
            Assert.Equal(Enum.GetValues<ParagraphAlignment>().OrderBy(v => v), Text3DAlignments.Paragraph.OrderBy(v => v));
        }

        [Fact]
        public void Horizontal_Values_AreInTheOrderOnScreen()
        {
            Assert.Equal(
                new[]
                {
                    Text3DHorizontalAlignment.Leading,
                    Text3DHorizontalAlignment.Center,
                    Text3DHorizontalAlignment.Trailing,
                    Text3DHorizontalAlignment.Justified,
                },
                Text3DAlignments.Horizontal);
        }

        [Fact]
        public void Paragraph_Values_AreInTheOrderOnScreen()
        {
            Assert.Equal(
                new[]
                {
                    ParagraphAlignment.Leading,
                    ParagraphAlignment.Center,
                    ParagraphAlignment.Trailing,
                    ParagraphAlignment.Justified,
                },
                Text3DAlignments.Paragraph);
        }
    }
}
