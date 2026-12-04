// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using Avalonia.Media;
using CMiX.UI.ColorMath;
using CMiX.UI.Values;

namespace CMiX.UI.Controls.ColorRamp
{
    // The color stops of a gradient, in the order of the position, two at least, and the active stop.
    public sealed class RampEdit
    {
        private const string Black = "#FF000000";
        private const string White = "#FFFFFFFF";
        internal const int MinimumCount = 2;

        private readonly List<RampStop> _stops;
        private readonly ReadOnlyCollection<RampStop> _stopsReadOnly;
        private int _activeIndex;

        private RampEdit(List<RampStop> stops, int activeIndex)
        {
            _stops = stops;
            _stopsReadOnly = stops.AsReadOnly();
            _activeIndex = activeIndex;
        }

        public event EventHandler? Changed;

        public IReadOnlyList<RampStop> Stops => _stopsReadOnly;

        public int ActiveIndex => _activeIndex;

        public RampStop Active => _stops[_activeIndex];

        public static RampEdit Default() => new RampEdit(DefaultStops(), 1);

        public void Add(float position)
        {
            if (float.IsNaN(position))
                return;

            var clamped = Math.Clamp(position, 0f, 1f);
            var stop = new RampStop(clamped, ColorAt(clamped));
            _activeIndex = Insert(stop);
            OnChanged();
        }

        // Halfway between the active stop and the stop after it. The last stop takes the stop before it.
        public void AddBetween()
        {
            var leftIndex = _activeIndex;
            if (leftIndex == _stops.Count - 1)
                leftIndex = _stops.Count - 2;

            var left = _stops[leftIndex];
            var right = _stops[leftIndex + 1];
            var position = (left.Position + right.Position) / 2f;
            _stops.Insert(leftIndex + 1, new RampStop(position, ColorAt(position)));
            _activeIndex = leftIndex + 1;
            OnChanged();
        }

        public void Remove()
        {
            if (_stops.Count <= MinimumCount)
                return;

            _stops.RemoveAt(_activeIndex);
            _activeIndex = Math.Max(_activeIndex - 1, 0);
            OnChanged();
        }

        // The active stop stays active, also when the move changes its index.
        public void Move(int index, float position)
        {
            if (index < 0 || index >= _stops.Count || float.IsNaN(position))
                return;

            var stop = _stops[index];
            var clamped = Math.Clamp(position, 0f, 1f);
            if (stop.Position == clamped)
                return;

            var active = Active;
            _stops.RemoveAt(index);
            var moved = stop with { Position = clamped };
            Insert(moved);
            if (ReferenceEquals(active, stop))
                active = moved;

            _activeIndex = _stops.IndexOf(active);
            OnChanged();
        }

        // A text that is not a color changes nothing. The stop keeps the color as #AARRGGBB.
        public void SetColor(string text)
        {
            if (!Color.TryParse(text, out var parsed))
                return;

            var color = ValueText.Format(parsed);
            if (Active.Color == color)
                return;

            _stops[_activeIndex] = Active with { Color = color };
            OnChanged();
        }

        public void Select(int index)
        {
            var clamped = Math.Clamp(index, 0, _stops.Count - 1);
            if (clamped == _activeIndex)
                return;

            _activeIndex = clamped;
            OnChanged();
        }

        // Replaces the stops in their order. Fewer than two stops change nothing. The active index stays in range.
        public void Load(IReadOnlyList<RampStop> stops)
        {
            if (stops.Count < MinimumCount || _stops.SequenceEqual(stops))
                return;

            _stops.Clear();
            foreach (var stop in stops)
                Insert(stop);

            _activeIndex = Math.Min(_activeIndex, _stops.Count - 1);
            OnChanged();
        }

        // Linear on the encoded bytes, alpha included. Before the first stop and after the last stop, their color.
        public string ColorAt(float position)
        {
            var first = _stops[0];
            if (position <= first.Position)
                return first.Color;

            var last = _stops[_stops.Count - 1];
            if (position >= last.Position)
                return last.Color;

            var rightIndex = 1;
            while (_stops[rightIndex].Position <= position)
                rightIndex++;

            var left = _stops[rightIndex - 1];
            var right = _stops[rightIndex];
            var amount = (position - left.Position) / (right.Position - left.Position);
            return ValueText.Format(ColorMix.Lerp(Color.Parse(left.Color), Color.Parse(right.Color), amount));
        }

        private static List<RampStop> DefaultStops() => new List<RampStop>
        {
            new RampStop(0f, Black),
            new RampStop(1f, White),
        };

        // Puts the stop after every stop at the same position or before it, and gives its index.
        private int Insert(RampStop stop)
        {
            var index = 0;
            while (index < _stops.Count && _stops[index].Position <= stop.Position)
                index++;

            _stops.Insert(index, stop);
            return index;
        }

        private void OnChanged() => Changed?.Invoke(this, EventArgs.Empty);
    }
}
