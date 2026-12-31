// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Prefabs;
using CMiX.Core.Presets;
using CMiX.Core.Texturing;
using CMiX.Foundation;
using CMiX.Foundation.BaseControls;
using Microsoft.Extensions.DependencyInjection;

namespace CMiX.Core.Factories;

public class ControlFactory
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ControlRegistry _registry;
    private readonly PrefabNames _prefabNames;
    private readonly FactoryPresets _factoryPresets;

    public ControlFactory(
        ControlRegistry registry,
        PrefabNames prefabNames,
        FactoryPresets factoryPresets,
        IServiceProvider services)
    {
        _serviceProvider = services;
        _registry = registry;
        _prefabNames = prefabNames;
        _factoryPresets = factoryPresets;
    }

    public IControl Create(Type viewModelType)
    {
        if (viewModelType is null)
            throw new ArgumentNullException(nameof(viewModelType));
        var modelTypeName = viewModelType.FullName + "Model";
        var modelType = viewModelType.Assembly.GetType(modelTypeName)
                        ?? throw new InvalidOperationException($"No model type found for {viewModelType.Name}");
        var controlModel = (IControlModel)Activator.CreateInstance(modelType)!;

        // A new shader shows its first factory preset, which holds the defaults of its model.
        if (controlModel is TextureShaderModel shaderModel)
            shaderModel.PresetName = new(_factoryPresets.For(modelType)[0].Name);

        return Create(controlModel);
    }

    public IControl Create(IControlModel model)
    {
        var first = _registry.PendingCount;
        IControl control = null;
        _depth++;
        try
        {
            control = CreateControlInstance(model);

            // The default model gives each new value the default that Reset restores.
            var defaults = CreateDefaultModel(model.GetType());
            if (defaults is not null)
            {
                control.FromModel(defaults);
                SetNewDefaults(first);
            }

            control.FromModel(model);
            ItemIds.Assign(control);

            _prefabNames.NameControl(control);
        }
        catch
        {
            (control as Item)?.Release();
            throw;
        }
        finally
        {
            _depth--;
        }

        // A nested Create activates only its own controls. The outer Create keeps its pending controls.
        if (_depth == 0)
            _registry.ActivateAll();
        else
            _registry.ActivateFrom(first);
        return control;
    }

    // The number of Create calls that run now. It is more than 1 when a Create runs inside another.
    private int _depth;

    private static IControlModel CreateDefaultModel(Type modelType) =>
        modelType.GetConstructor(Type.EmptyTypes) is not null
            ? (IControlModel)Activator.CreateInstance(modelType)
            : null;

    // Only the values built since "first" belong to this control. Outer controls keep their own.
    private void SetNewDefaults(int first)
    {
        var pending = _registry.Pending;
        for (var i = first; i < pending.Count; i++)
            pending[i].SetDefaults();
    }

    private IControl CreateControlInstance(IControlModel model)
    {
        var modelType = model.GetType();
        var viewModelTypeName = modelType.FullName!.Replace("Model", "");
        var viewModelType = modelType.Assembly.GetType(viewModelTypeName)
            ?? throw new NotSupportedException($"No control type found for {modelType.Name}");
        var scope = _serviceProvider.CreateScope();
        try
        {
            var services = scope.ServiceProvider;
            var control = (IControl)services.GetRequiredService(viewModelType);
            if (control is Item item)
            {
                item.TakeScope(scope);
                item.TakeValues(
                    services.GetRequiredService<GenericValue<string>>(),
                    services.GetRequiredService<GenericValue<bool>>(),
                    services.GetRequiredService<GenericValue<bool>>());
            }
            return control;
        }
        catch
        {
            scope.Dispose();
            throw;
        }
    }
}
