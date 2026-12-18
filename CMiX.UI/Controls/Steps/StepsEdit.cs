// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace CMiX.UI.Controls.Steps
{
    // The values of the steps from 0 to 1, the count of the shown steps and the active step.
    // The values after the count stay and show again when the count grows.
    public sealed class StepsEdit
    {
        public const int ValueCount = 64;
        public const int MinimumCount = 1;
        public const int DefaultCount = 16;

        private readonly float[] _values = new float[ValueCount];
        private readonly ReadOnlyCollection<float> _valuesReadOnly;
        private int _count = DefaultCount;
        private int _activeIndex;

        public StepsEdit()
        {
            _valuesReadOnly = Array.AsReadOnly(_values);
        }

        public event EventHandler? Changed;

        // Always ValueCount values. Only the first Count values show.
        public IReadOnlyList<float> Values => _valuesReadOnly;

        public int Count => _count;

        // The index of the active step, always less than Count.
        public int ActiveIndex => _activeIndex;

        // Replaces the values in their order. A missing value becomes 0, a value after ValueCount is ignored.
        public void Load(IReadOnlyList<float> values)
        {
            var loaded = new float[ValueCount];
            for (var i = 0; i < Math.Min(values.Count, ValueCount); i++)
                loaded[i] = Clamped(values[i]);

            if (_values.SequenceEqual(loaded))
                return;

            Array.Copy(loaded, _values, ValueCount);
            OnChanged();
        }

        // Sets the value of one shown step.
        public void SetValue(int index, float value)
        {
            if (index < 0 || index >= _count || float.IsNaN(value))
                return;

            var clamped = Clamped(value);
            if (_values[index] == clamped)
                return;

            _values[index] = clamped;
            OnChanged();
        }

        // Sets the value of each shown step from the start index to the end index, in either order.
        public void SetValuesBetween(int startIndex, int endIndex, float value)
        {
            if (float.IsNaN(value))
                return;

            var first = Math.Clamp(Math.Min(startIndex, endIndex), 0, _count - 1);
            var last = Math.Clamp(Math.Max(startIndex, endIndex), 0, _count - 1);
            var clamped = Clamped(value);
            var changed = false;
            for (var i = first; i <= last; i++)
            {
                if (_values[i] == clamped)
                    continue;
                _values[i] = clamped;
                changed = true;
            }

            if (changed)
                OnChanged();
        }

        // Sets the number of shown steps, from MinimumCount to ValueCount, as the Core clamps it. The active index stays a shown step.
        public void SetCount(int count)
        {
            var clamped = Math.Clamp(count, MinimumCount, ValueCount);
            if (_count == clamped)
                return;

            _count = clamped;
            _activeIndex = Math.Min(_activeIndex, clamped - 1);
            OnChanged();
        }

        // Makes the shown step at the index the active step.
        public void Select(int index)
        {
            if (index < 0 || index >= _count || index == _activeIndex)
                return;

            _activeIndex = index;
            OnChanged();
        }

        // The step to light for a playhead from 0 to 1, or -1 when the playhead is NaN or out of the range.
        public int PlayheadIndexAt(double playhead)
        {
            if (double.IsNaN(playhead) || playhead < 0 || playhead >= 1)
                return -1;
            return (int)Math.Floor(playhead * _count);
        }

        private static float Clamped(float value)
        {
            if (float.IsNaN(value))
                return 0f;
            return Math.Clamp(value, 0f, 1f);
        }

        private void OnChanged() => Changed?.Invoke(this, EventArgs.Empty);
    }
}
