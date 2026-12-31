// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.ComponentModel;
using CMiX.Core.Modulation.Modifiers;
using CMiX.Core.Prefabs;
using CMiX.Foundation;
using CMiX.Foundation.BaseControls;
using CMiX.Foundation.Factories;

namespace CMiX.Core.Factories;

public class PrefabNames
{
    public PrefabNames(ControlRepository controlRepository)
    {
        _controlRepository = controlRepository;
        _tracker = new CollectionTracker<IPrefab>(controlRepository.Controls, Track, Untrack);
        _tracker.Start();
    }

    private readonly ControlRepository _controlRepository;
    private readonly CollectionTracker<IPrefab> _tracker;

    // The names of the prefabs in the repository. A removal or a rename marks them stale, and the next search rebuilds them.
    private readonly HashSet<string> _names = [];
    private bool _namesAreStale;

    private void Track(IPrefab prefab)
    {
        prefab.Name.PropertyChanged += OnTrackedNameChanged;
        var name = prefab.Name.Value;
        if (name is not null)
            _names.Add(name);
    }

    private void Untrack(IPrefab prefab)
    {
        prefab.Name.PropertyChanged -= OnTrackedNameChanged;
        _namesAreStale = true;
    }

    private void OnTrackedNameChanged(object sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(GenericValue<string>.Value))
            _namesAreStale = true;
    }

    private void RebuildNames()
    {
        _names.Clear();
        foreach (var control in _controlRepository.Controls)
        {
            if (control is not IPrefab prefab)
                continue;
            var name = prefab.Name.Value;
            if (name is not null)
                _names.Add(name);
        }
        _namesAreStale = false;
    }

    // The first free name of the form "Base.001" for a name that is already used, as in Blender.
    // A number the name already ends with is dropped first: "Layer.001" gives "Layer.002".
    public string UniqueName(string name)
    {
        var baseName = System.Text.RegularExpressions.Regex.Replace(name ?? string.Empty, @"\.\d{3,}$", "");
        if (_namesAreStale)
            RebuildNames();
        return UniqueNameRules.FirstFree(baseName, _names.Contains);
    }

    public void NameControl(IControl control)
    {
        if (control is not IPrefab prefab)
            return;

        // A model with a name comes from a load or a duplicate. Its name is user data and stays.
        if (!string.IsNullOrEmpty(prefab.Name.Value))
        {
            _names.Add(prefab.Name.Value);
            return;
        }

        var typeName = TypeDisplayName.DefaultNameOf(control.GetType());
        prefab.Name.Value = control is IModifier ? typeName : FreeName(typeName);
    }

    private string FreeName(string name)
    {
        if (_namesAreStale)
            RebuildNames();
        return _names.Contains(name) ? UniqueNameRules.FirstFree(name, _names.Contains) : name;
    }
}
