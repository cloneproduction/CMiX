// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Studio.Avalonia.Badges
{
    // What the badges of a tree entry, a section or a card show. The host sets the counts and IsOpen.
    public sealed partial class BadgesState : ObservableObject
    {
        public const int MaxShownKindCounts = 3;

        private IReadOnlyList<KindCount> kindCounts = Array.Empty<KindCount>();
        private int missingCount;

        // An open host leaves the badges to what it shows below.
        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(ShowsKindCounts))]
        [NotifyPropertyChangedFor(nameof(ShowsMissingSign))]
        [NotifyPropertyChangedFor(nameof(ShowsBadges))]
        private bool isOpen;

        // A hidden entry under a closed host shows the kinds too.
        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(ShowsKindCounts))]
        [NotifyPropertyChangedFor(nameof(ShowsBadges))]
        private bool hasHiddenEntries;

        // The host itself misses its asset: the sign shows also when the host is open.
        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(ShowsMissingSign))]
        [NotifyPropertyChangedFor(nameof(ShowsBadges))]
        private bool isMissingAsset;

        public IReadOnlyList<KindCount> KindCounts => kindCounts;

        public bool HasKindCounts => kindCounts.Count > 0;

        public IReadOnlyList<KindCount> ShownKindCounts =>
            kindCounts.Count <= MaxShownKindCounts ? kindCounts : kindCounts.Take(MaxShownKindCounts).ToList();

        public int MoreKindsCount => Math.Max(0, kindCounts.Count - MaxShownKindCounts);

        public bool HasMoreKinds => MoreKindsCount > 0;

        public string MoreKindsDescription =>
            string.Join(Environment.NewLine, kindCounts.Skip(MaxShownKindCounts).Select(count => count.Description));

        public int MissingCount => missingCount;

        public bool HasMissingAssets => missingCount > 0;

        public bool ShowsKindCounts => (HasKindCounts || HasHiddenEntries) && !IsOpen;

        public bool ShowsMissingSign => HasMissingAssets && (IsMissingAsset || !IsOpen);

        public bool ShowsBadges => ShowsKindCounts || ShowsMissingSign;

        public void SetKindCounts(IReadOnlyList<KindCount> counts)
        {
            kindCounts = counts;
            OnPropertyChanged(nameof(KindCounts));
            OnPropertyChanged(nameof(HasKindCounts));
            OnPropertyChanged(nameof(ShownKindCounts));
            OnPropertyChanged(nameof(MoreKindsCount));
            OnPropertyChanged(nameof(HasMoreKinds));
            OnPropertyChanged(nameof(MoreKindsDescription));
            OnPropertyChanged(nameof(ShowsKindCounts));
            OnPropertyChanged(nameof(ShowsBadges));
        }

        public void SetMissingCount(int count)
        {
            if (count == missingCount)
                return;

            missingCount = count;
            OnPropertyChanged(nameof(MissingCount));
            OnPropertyChanged(nameof(HasMissingAssets));
            OnPropertyChanged(nameof(ShowsMissingSign));
            OnPropertyChanged(nameof(ShowsBadges));
        }
    }
}
