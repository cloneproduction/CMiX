// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Colors;
using CMiX.Core.Curves;
using CMiX.Core.Modulation.Modulators;

namespace CMiX.Core.Tests.Support
{
    // A value found in a control graph, with the path that leads to it.
    internal sealed class WalkedValue
    {
        private readonly object _instance;

        public WalkedValue(object instance) => _instance = instance;

        public Type ValueType => _instance.GetType().GetGenericArguments()[0];

        public Guid ID => ((IControl)_instance).ID;

        public void Reset() => _instance.GetType().GetMethod("Reset", Type.EmptyTypes)!.Invoke(_instance, null);

        // Sets a value that differs from the current one. The number n keeps two values of one control apart.
        // A value that cannot change throws, so a theory never passes on a value it did not test.
        public void Change(int n)
        {
            var before = Value;
            Value = before switch
            {
                float f => f + 0.37f + n * 0.001f,
                int i => i + 3,
                bool b => !b,
                string s => s + "x",
                Guid => new Guid(n + 1, 0, 0, new byte[8]),
                Enum e => NextValue(e),
                Ramp r => WithStopInTheMiddle(r),
                Curve c => WithPointInTheMiddle(c),
                StepPattern p => WithFirstValueFlipped(p),
                null when ValueType == typeof(string) => "x",
                null when ValueType == typeof(Guid?) => new Guid(n + 1, 0, 0, new byte[8]),
                _ => throw new InvalidOperationException($"ValueWalker cannot change a value of type {ValueType.Name}.")
            };

            // A float at its maximum is clamped back, so it goes the other way.
            if (before is float && Equals(Value, before))
                Value = (float)before - 0.37f - n * 0.001f;

            if (Equals(Value, before))
                throw new InvalidOperationException($"ValueWalker could not change a {ValueType.Name} value of {before}.");
        }

        // A new ramp with one more stop between the first two stops.
        private static Ramp WithStopInTheMiddle(Ramp ramp)
        {
            var stops = ramp.Stops.ToList();
            stops.Insert(1, new RampStop((stops[0].Position + stops[1].Position) / 2f, "#FF808080"));
            return new Ramp(stops);
        }

        // A new curve with one more point between the first two points.
        private static Curve WithPointInTheMiddle(Curve curve)
        {
            var points = curve.Points.ToList();
            var x = (points[0].X + points[1].X) / 2f;
            var y = (points[0].Y + points[1].Y) / 2f;
            points.Insert(1, new CurvePoint(x, y, CurvePointShape.Smooth, 0f));
            return new Curve(points);
        }

        // A new pattern with the first value v changed to 1 - v.
        private static StepPattern WithFirstValueFlipped(StepPattern pattern)
        {
            var values = pattern.Values.ToArray();
            values[0] = 1f - values[0];
            return new StepPattern(values);
        }

        private static object NextValue(Enum value)
        {
            var values = Enum.GetValues(value.GetType());
            return values.GetValue((Array.IndexOf(values, value) + 1) % values.Length);
        }

        public object Value
        {
            get => _instance.GetType().GetProperty("Value")!.GetValue(_instance);
            set => _instance.GetType().GetProperty("Value")!.SetValue(_instance, value);
        }
    }
}
