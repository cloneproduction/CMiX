// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Networking;
using CMiX.Foundation;
using CMiX.Foundation.Networking.Messages;
using CMiX.Foundation.Networking.Sync;
using Microsoft.Extensions.DependencyInjection;

namespace CMiX.Studio.Avalonia.Tests.Performance;

// The project of the Studio as the peer sees it. The copy of the project for the store and
// the change to the project of the store are steps of their own in the measure of the frames.
internal sealed class MeasuredSyncTarget(ProjectSyncTarget target) : ISyncTarget
{
    public const string ReplaceStep = "replace the project";

    // Null while no scene runs.
    public FrameMeasure? Measure { get; set; }

    public static void Use(IServiceCollection services)
    {
        services.AddSingleton(provider => new MeasuredSyncTarget(ActivatorUtilities.CreateInstance<ProjectSyncTarget>(provider)));
        services.AddSingleton<ISyncTarget>(provider => provider.GetRequiredService<MeasuredSyncTarget>());
    }

    public IControlModel Capture()
    {
        if (Measure is null)
            return target.Capture();

        IControlModel model = null!;
        Measure.Step("copy the project for the store", () => model = target.Capture());
        return model;
    }

    public void ApplySnapshot(IControlModel model)
    {
        if (Measure is null)
            target.ApplySnapshot(model);
        else
            Measure.Step(ReplaceStep, () => target.ApplySnapshot(model));
    }

    public void Apply(IMessage message) => target.Apply(message);

    public bool AreSame(IControlModel local, IControlModel stored) => target.AreSame(local, stored);
}
