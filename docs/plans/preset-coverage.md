# Preset coverage

This table maps every old node of VL.Addons to its uber shader, its README row and its factory preset in the Studio.
Every presets step of docs/plans/studio-filters-plan.md adds its rows in the same commit as the presets.
A row with no factory preset is a finding. The owner fills the column Live check (same, accepted or wrong).

| Old node (VL.Addons) | Uber shader | Preset | README row | Factory preset | Studio filter | Accepted difference | Live check |
|---|---|---|---|---|---|---|---|
| `Utils/SetAlpha_Internal_TextureFX.sdsl` | CMiXSetAlpha | SetAlpha | SetAlpha | `SetAlphaPresets` SetAlpha | SetAlpha | The read runs on encoded values in place of linear values. The old Lightness was the max of the channels, which is Value. Invert is 0 in place of the old default true. The old node multiplied the alpha: Alpha Blend Multiply gives the old look, Normal replaces the alpha | open |
| `Utils/UnPremultiply_Internal_TextureFX.sdsl` | CMiXSetAlpha | UnPremultiply | UnPremultiply | `SetAlphaPresets` UnPremultiply | SetAlpha | A pixel with alpha 0 keeps its color, so it gives no division by zero. The old Power 0.5 divided by the square root of the alpha: Premultiply -0.5 gives it | open |
| none, new | CMiXSetAlpha | Premultiply | Premultiply | `SetAlphaPresets` Premultiply | SetAlpha | The color is multiplied by the final alpha only when the user asks, so the layer composite gets straight alpha by default | open |
| `Filters/ShiftRGB_Internal_TextureFX.sdsl` | CMiXShiftRGB | ShiftRGB | ShiftRGB | `ShiftRGBPresets` ShiftRGB | ShiftRGB | One Shift in composition heights moves x and y alike: the old offset was a part of the width in x and of the height in y, so the split changed with the direction on a wide composition. The hue turn runs on encoded values in place of linear values | open |
| `Filters/LEDPanel_Internal_TextureFX.sdsl` | CMiXLEDPanel | LEDPanel | LEDPanel | `LEDPanelPresets` LEDPanel | LEDPanel | The read is at the center of the lit sub pixel, at a texel center: the old read was at a corner of the moved grid with a linear sampler, so the picture moved half a cell and bled across cells. The old `+ 0.005` on every channel is gone, so black stays black and the alpha stays the alpha of the cell. The mask stays at 0 and above: the old MaskIntensity 1.25 gave negative colors on the border. The grid starts next to the composition center in place of the composition origin, so it can move by half a cell | open |
