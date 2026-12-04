// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.UI.Controls.ColorPicker
{
    // Shows the color state of a storage as RGB, HSV and HSL values for the bindings of a color picker.
    public class ObservableColor : ObservableObject
    {

        public ObservableColor(IColorStateStorage colorStateStorage)
        {
            storage = colorStateStorage;
        }

        private readonly IColorStateStorage storage;
        private bool isUpdating = false;



        public void UpdateEverything()
        {
            if (isUpdating) return;
            isUpdating = true;

            OnPropertyChanged(nameof(Alpha));
            OnPropertyChanged(nameof(Red));
            OnPropertyChanged(nameof(Green));
            OnPropertyChanged(nameof(Blue));
            OnPropertyChanged(nameof(HsvHue));
            OnPropertyChanged(nameof(HsvSaturation));
            OnPropertyChanged(nameof(HsvValue));
            OnPropertyChanged(nameof(HslHue));
            OnPropertyChanged(nameof(HslSaturation));
            OnPropertyChanged(nameof(HslLightness));

            isUpdating = false;
        }


        public double Alpha
        {
            get => storage.ColorState.Alpha * 255;
            set
            {
                if (isUpdating) return;
                var state = storage.ColorState;
                state.Alpha = value / 255;
                storage.ColorState = state;
            }
        }

        public double Red
        {
            get => storage.ColorState.Red * 255;
            set
            {
                if (isUpdating) return;
                var state = storage.ColorState;
                state.Red = value / 255;
                storage.ColorState = state;
            }
        }

        public double Green
        {
            get => storage.ColorState.Green * 255;
            set
            {
                if (isUpdating) return;
                var state = storage.ColorState;
                state.Green = value / 255;
                storage.ColorState = state;
            }
        }

        public double Blue
        {
            get => storage.ColorState.Blue * 255;
            set
            {
                if (isUpdating) return;
                var state = storage.ColorState;
                state.Blue = value / 255;
                storage.ColorState = state;
            }
        }

        public double HsvHue
        {
            get => storage.ColorState.HsvHue;
            set
            {
                if (isUpdating) return;
                var state = storage.ColorState;
                state.HsvHue = value;
                storage.ColorState = state;
            }
        }

        public double HsvSaturation
        {
            get => storage.ColorState.HsvSaturation;
            set
            {
                if (isUpdating) return;
                var state = storage.ColorState;
                state.HsvSaturation = value;
                storage.ColorState = state;
            }
        }

        public double HsvValue
        {
            get => storage.ColorState.HsvValue * 100;
            set
            {
                if (isUpdating) return;
                var state = storage.ColorState;
                state.HsvValue = value / 100;
                storage.ColorState = state;
            }
        }
        public double HslHue
        {
            get => storage.ColorState.HslHue;
            set
            {
                if (isUpdating) return;
                var state = storage.ColorState;
                state.HslHue = value;
                storage.ColorState = state;
            }
        }

        public double HslSaturation
        {
            get => storage.ColorState.HslSaturation * 100;
            set
            {
                if (isUpdating) return;
                var state = storage.ColorState;
                state.HslSaturation = value / 100;
                storage.ColorState = state;
            }
        }

        public double HslLightness
        {
            get => storage.ColorState.HslLightness * 100;
            set
            {
                if (isUpdating) return;
                var state = storage.ColorState;
                state.HslLightness = value / 100;
                storage.ColorState = state;
            }
        }
    }
}
