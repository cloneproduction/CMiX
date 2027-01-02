// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Text.Json;
using CMiX.Core.Compositing;
using CMiX.Core.Persistence;
using CMiX.Core.Prefabs;
using CMiX.Core.Rendering;
using CMiX.Core.Rendering.RenderSteps;
using CMiX.Core.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Core.Tests.Persistence;

// Writes the files of the stack cases for the owner. Set CMIX_STACK_CASES to the folder of the files, and CMIX_STACK_BASE
// to a .cmix file that gives the output mappings. The test is skipped when a variable is not set.
public class StackCasesFileTests
{
    private const string FolderVariable = "CMIX_STACK_CASES";
    private const string BaseVariable = "CMIX_STACK_BASE";

    [SkippableFact]
    public void Write_TheCases_SavesTheProjectFiles()
    {
        var folder = Environment.GetEnvironmentVariable(FolderVariable);
        var baseFile = Environment.GetEnvironmentVariable(BaseVariable);
        Skip.If(string.IsNullOrWhiteSpace(folder), $"{FolderVariable} is not set.");
        Skip.If(string.IsNullOrWhiteSpace(baseFile), $"{BaseVariable} is not set.");

        var outputMappings = ReadOutputMappings(baseFile);
        Directory.CreateDirectory(folder);

        foreach (var (file, fill) in StackCasesProject.Files)
        {
            var provider = TestServiceProviderFactory.Create();
            var project = provider.GetRequiredService<Project>();
            project.OutputMappingManager.FromModel(outputMappings);
            fill(project);

            var path = Path.Combine(folder, file);
            ProjectSerializer.Save((ProjectModel)project.ToModel(), path);
            var saved = ProjectSerializer.Load(path);

            // The steps of the file as the Studio opens it: the load moves the filters of each group into its stack.
            var opened = TestServiceProviderFactory.Create();
            opened.GetRequiredService<Project>().ApplySnapshot(saved);
            var steps = RenderStepText.Of(opened.GetRequiredService<RenderStepProcessor>(), opened.GetRequiredService<ControlRepository>());
            File.WriteAllText(Path.ChangeExtension(path, ".steps.txt"), steps);

            Assert.Equal(project.CompositionManager.ManagerData.Items.Count, saved.CompositionManager.ManagerData.Items.Count);
            Assert.Equal(outputMappings.Items, saved.OutputMappingManager.Items);
        }
    }

    // Reads only the output mappings, so a base file that holds a type that no longer exists still gives them.
    private static OutputMappingManagerModel ReadOutputMappings(string path)
    {
        using var document = JsonDocument.Parse(ProjectArchive.ReadProject(path));
        return document.RootElement
            .GetProperty(nameof(ProjectModel.OutputMappingManager))
            .Deserialize<OutputMappingManagerModel>(ProjectSerializer.Options);
    }
}
