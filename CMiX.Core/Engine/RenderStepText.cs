// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Prefabs;

namespace CMiX.Core.Engine;

// Writes the render list as text, in the form of docs/plans/composable-tree-plan.md, with the names of the items.
// One block per output. Each picture line follows the step that writes its target, then an empty line.
// The blend of a split is "(run)". The blend and the picture of a hidden group are "(hidden)".
public static class RenderStepText
{
    private const string Run = "(run)";
    private const string Hidden = "(hidden)";

    public static string Of(RenderStepProcessor processor, ControlRepository repository)
    {
        var lines = new List<string>();
        var hiddenTargets = processor.OutputPictures
            .Where(picture => picture.ItemId == Guid.Empty)
            .Select(picture => picture.Target)
            .ToHashSet();

        foreach (var output in processor.Outputs)
        {
            if (lines.Count > 0 && lines[^1].Length > 0)
                lines.Add("");

            lines.Add($"Output {output}");
            AddSteps(processor, repository, output, hiddenTargets, lines);
        }

        if (lines.Count > 0 && lines[^1].Length == 0)
            lines.RemoveAt(lines.Count - 1);

        return string.Join(Environment.NewLine, lines);
    }

    private static void AddSteps(RenderStepProcessor processor, ControlRepository repository, int output, HashSet<int> hiddenTargets, List<string> lines)
    {
        var steps = processor.GetSteps(output);

        // The filter of a hidden group writes the target of its picture. Its source is the blend of the hidden group.
        var hiddenBlends = steps
            .Where(step => step.Kind == RenderStepKind.Filter && hiddenTargets.Contains(step.Target))
            .Select(step => step.Source)
            .ToHashSet();

        var labels = steps.Select(step => LabelOf(step, hiddenBlends, repository)).ToArray();
        var width = labels.Max(label => label.Length);

        for (var i = 0; i < steps.Count; i++)
        {
            var step = steps[i];
            lines.Add($"{step.Kind,-8}{labels[i].PadRight(width)} -> {step.Target}{DetailsOf(step, repository)}");

            foreach (var picture in processor.OutputPictures)
            {
                if (picture.Output != output || picture.Target != step.Target)
                    continue;

                lines.Add($"Picture {PictureNameOf(picture, repository)}, target {picture.Target}, output {picture.Output}");
                lines.Add("");
            }
        }
    }

    private static string LabelOf(RenderStep step, HashSet<int> hiddenBlends, ControlRepository repository)
    {
        if (step.Kind == RenderStepKind.Filter)
            return $"[{NamesOf(step.ItemIds, repository)}]";

        if (step.ItemId != Guid.Empty)
            return NameOf(step.ItemId, repository);

        if (hiddenBlends.Contains(step.Target))
            return Hidden;

        return Run;
    }

    private static string DetailsOf(RenderStep step, ControlRepository repository)
    {
        if (step.Kind == RenderStepKind.Blend)
            return $"    Source {step.Source}, ItemIds [{NamesOf(step.ItemIds, repository)}], Targets [{string.Join(", ", step.Targets)}]";

        if (step.Kind == RenderStepKind.Filter)
            return $"    Source {step.Source}";

        return "";
    }

    private static string PictureNameOf(RenderOutputPicture picture, ControlRepository repository)
    {
        if (picture.ItemId == Guid.Empty)
            return Hidden;

        return NameOf(picture.ItemId, repository);
    }

    private static string NamesOf(IEnumerable<Guid> ids, ControlRepository repository) =>
        string.Join(", ", ids.Select(id => NameOf(id, repository)));

    // The name of the item, or its id when the item has no name.
    private static string NameOf(Guid id, ControlRepository repository)
    {
        if (repository.GetControl(id) is IPrefab prefab)
            return prefab.Name.Value;

        return id.ToString();
    }
}
