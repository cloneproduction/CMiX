// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Studio.Avalonia.Tempo
{
    // One source of the clock. The UI reads the role and the state, never the name.
    public sealed class ClockSource
    {
        private ClockSource(string name, string iconKey, TempoRole role)
        {
            Name = name;
            IconKey = iconKey;
            Role = role;
        }

        // A source that CMiX can use. The state is null when the source has no settings.
        public static ClockSource Ready(string name, string iconKey, TempoRole role, ClockSourceState? state) =>
            new(name, iconKey, role) { IsAvailable = true, State = state };

        // A source that the list shows and that the user can not select yet.
        public static ClockSource Planned(string name, string iconKey, TempoRole role) => new(name, iconKey, role);

        // The text that the user sees.
        public string Name { get; }

        public string IconKey { get; }

        public TempoRole Role { get; }

        public ClockSourceState? State { get; private init; }

        public bool IsAvailable { get; private init; }
    }
}
