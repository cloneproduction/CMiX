// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using CMiX.UI.Controls.Parts;

namespace CMiX.UI.Controls.Choices
{
    public partial class ListBoxCaptioned : SelectorCaptioned
    {
        public ListBoxCaptioned()
        {
            InitializeComponent();
            Follow(this.FindControl<ListBox>("innerListBox"));
        }
    }
}
