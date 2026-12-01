// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Linq;

namespace CMiX.Core.Prefabs
{
    // Holds the rules of the solo action. It writes only Solo, never Visibility.
    public class SoloRules
    {
        private readonly ControlRepository repository;

        public SoloRules(ControlRepository repository)
        {
            this.repository = repository;
        }

        public bool IsAnyOn => SoloedPrefabs().Any();

        public void ClearAll()
        {
            foreach (var prefab in SoloedPrefabs().ToList())
                prefab.PrefabService.Solo.Value = false;
        }

        private IEnumerable<IPrefab> SoloedPrefabs() =>
            repository.Controls.OfType<IPrefab>().Where(prefab => prefab.PrefabService?.Solo?.Value == true);
    }
}
