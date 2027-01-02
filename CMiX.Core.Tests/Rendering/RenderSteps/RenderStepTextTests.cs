// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Compositing;
using CMiX.Core.Prefabs;
using CMiX.Core.Rendering.RenderSteps;
using CMiX.Core.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Core.Tests.Rendering.RenderSteps;

public class RenderStepTextTests
{
    [Fact]
    public void Of_CaseC1_GivesTheLinesOfThePlan()
    {
        var provider = TestServiceProviderFactory.Create();
        var project = provider.GetRequiredService<Project>();
        StackCasesProject.AddFilterBetweenTwoItems(project.CompositionManager);

        var text = RenderStepText.Of(provider.GetRequiredService<RenderStepProcessor>(), provider.GetRequiredService<ControlRepository>());

        Assert.Equal(
            """
            Output 1
            Texture Checker Board.001 -> 0
            Blend   (run)             -> 1    Source -1, ItemIds [Checker Board.001], Targets [0]
            Filter  [Mosaic.001]      -> 2    Source 1
            Texture Rectangle.001     -> 3
            Blend   C1                -> 4    Source 2, ItemIds [Rectangle.001], Targets [3]
            Picture C1, target 4, output 1

            Scene   T1 CheckerBoard   -> 5
            Scene   T1 Rectangle      -> 6
            Blend   T1                -> 7    Source -1, ItemIds [T1 CheckerBoard, T1 Rectangle], Targets [5, 6]
            Picture T1, target 7, output 1
            """.ReplaceLineEndings(),
            text.ReplaceLineEndings());
    }

    [Fact]
    public void StepsText_OfTheProcessor_EqualsTheTextOfTheList()
    {
        var provider = TestServiceProviderFactory.Create();
        var project = provider.GetRequiredService<Project>();
        StackCasesProject.AddFilterBetweenTwoItems(project.CompositionManager);
        var processor = provider.GetRequiredService<RenderStepProcessor>();

        Assert.Equal(RenderStepText.Of(processor, provider.GetRequiredService<ControlRepository>()), processor.StepsText);
    }
}
