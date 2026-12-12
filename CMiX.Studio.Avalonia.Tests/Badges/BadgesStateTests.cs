// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Studio.Avalonia.Badges;
using CMiX.Studio.Avalonia.Tree.Kinds;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Badges
{
    public class BadgesStateTests
    {
        [Fact]
        public void SetKindCounts_FourKinds_ShowsThreeAndPlusOneWithTheFourth()
        {
            var badges = new BadgesState();

            badges.SetKindCounts(new[]
            {
                new KindCount(TreeCategory.Entity, 2),
                new KindCount(TreeCategory.Filter, 1),
                new KindCount(TreeCategory.Modifier, 3),
                new KindCount(TreeCategory.Camera, 1),
            });

            Assert.Equal(new[] { TreeCategory.Entity, TreeCategory.Filter, TreeCategory.Modifier }, badges.ShownKindCounts.Select(count => count.Category));
            Assert.True(badges.HasMoreKinds);
            Assert.Equal(1, badges.MoreKindsCount);
            Assert.Equal("1 Camera", badges.MoreKindsDescription);
            Assert.True(badges.ShowsBadges);
        }

        [Fact]
        public void SetKindCounts_NoKinds_ShowsNothing()
        {
            var badges = new BadgesState();

            badges.SetKindCounts(Array.Empty<KindCount>());

            Assert.Empty(badges.ShownKindCounts);
            Assert.False(badges.HasMoreKinds);
            Assert.False(badges.ShowsKindCounts);
            Assert.False(badges.ShowsMissingSign);
            Assert.False(badges.ShowsBadges);
        }

        [Fact]
        public void SetKindCounts_AClosedHost_RaisesPropertyChangedForWhatTheViewShows()
        {
            var badges = new BadgesState();
            var changes = new List<string?>();
            badges.PropertyChanged += (_, e) => changes.Add(e.PropertyName);

            badges.SetKindCounts(new[] { new KindCount(TreeCategory.Filter, 2) });

            Assert.Contains(nameof(BadgesState.KindCounts), changes);
            Assert.Contains(nameof(BadgesState.ShownKindCounts), changes);
            Assert.Contains(nameof(BadgesState.ShowsKindCounts), changes);
            Assert.Contains(nameof(BadgesState.ShowsBadges), changes);
        }

        [Fact]
        public void IsOpen_AHostWithKindsAndAMissingAsset_HidesTheBadgesUnlessTheHostMissesItsAsset()
        {
            var badges = new BadgesState();
            badges.SetKindCounts(new[] { new KindCount(TreeCategory.Filter, 1) });
            badges.SetMissingCount(1);

            badges.IsOpen = true;
            Assert.False(badges.ShowsKindCounts);
            Assert.False(badges.ShowsMissingSign);

            badges.IsMissingAsset = true;
            Assert.True(badges.ShowsMissingSign);
            Assert.True(badges.ShowsBadges);
        }
    }
}
