// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using CMiX.Core.Tests.Support;
using CMiX.Studio.Avalonia.Notices;
using CMiX.Studio.Avalonia.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Notices
{
    public class NoticeLogTests
    {
        private readonly FakeTimeProvider time = new();

        [AvaloniaFact]
        public void Services_TwoRequests_GiveTheSameLog()
        {
            var provider = TestServiceProviderFactory.Create();

            Assert.Same(provider.GetRequiredService<NoticeLog>(), provider.GetRequiredService<NoticeLog>());
        }

        [AvaloniaFact]
        public void Add_ThreeNotices_PutsTheNewestFirst()
        {
            var log = new NoticeLog(time);

            log.Info("one");
            log.Warning("two");
            log.Error("three");

            Assert.Equal(new[] { "three", "two", "one" }, log.Notices.Select(notice => notice.Text));
            Assert.Equal(new[] { NoticeLevel.Error, NoticeLevel.Warning, NoticeLevel.Info }, log.Notices.Select(notice => notice.Level));
            Assert.Equal("three", log.Latest?.Text);
        }

        [AvaloniaFact]
        public void Add_MoreThanTheLimit_KeepsTheNewest()
        {
            var log = new NoticeLog(time);

            for (var i = 0; i < NoticeLog.Limit + 5; i++)
                log.Info($"notice {i}");

            Assert.Equal(NoticeLog.Limit, log.Notices.Count);
            Assert.Equal($"notice {NoticeLog.Limit + 4}", log.Notices[0].Text);
            Assert.Equal("notice 5", log.Notices[^1].Text);
        }

        [AvaloniaFact]
        public void Add_TheSameLevelAndText_CountsTheNewest()
        {
            var log = new NoticeLog(time);

            log.Error("failed");
            log.Error("failed");
            log.Error("failed");

            var notice = Assert.Single(log.Notices);
            Assert.Equal(3, notice.Count);
            Assert.Same(notice, log.Latest);
        }

        [AvaloniaFact]
        public void Add_TheSameTextAtAnotherLevel_AddsALine()
        {
            var log = new NoticeLog(time);

            log.Warning("failed");
            log.Error("failed");

            Assert.Equal(2, log.Notices.Count);
            Assert.All(log.Notices, notice => Assert.Equal(1, notice.Count));
        }

        [AvaloniaFact]
        public void Info_AfterTheDuration_LeavesTheFooterAndStaysInTheLog()
        {
            var log = new NoticeLog(time);

            log.Info("saved");
            Pass(NoticeLog.LatestDuration.TotalSeconds - 1);
            Assert.NotNull(log.Latest);

            Pass(1);

            Assert.Null(log.Latest);
            Assert.Single(log.Notices);
        }

        [AvaloniaFact]
        public void Warning_ARepeatBeforeTheDuration_StartsTheDurationAgain()
        {
            var log = new NoticeLog(time);

            log.Warning("blocked");
            Pass(NoticeLog.LatestDuration.TotalSeconds - 1);
            log.Warning("blocked");
            Pass(NoticeLog.LatestDuration.TotalSeconds - 1);
            Assert.NotNull(log.Latest);

            Pass(1);

            Assert.Null(log.Latest);
        }

        [AvaloniaFact]
        public void Error_AfterTheDuration_Stays()
        {
            var log = new NoticeLog(time);

            log.Info("saved");
            log.Error("failed");
            Pass(NoticeLog.LatestDuration.TotalSeconds * 10);

            Assert.Equal("failed", log.Latest?.Text);
        }

        [AvaloniaFact]
        public void Error_ANewNotice_ReplacesIt()
        {
            var log = new NoticeLog(time);

            log.Error("failed");
            log.Info("saved");

            Assert.Equal("saved", log.Latest?.Text);
            Pass(NoticeLog.LatestDuration.TotalSeconds);
            Assert.Null(log.Latest);
        }

        [AvaloniaFact]
        public void ClearLatest_AnError_ClearsTheFooterAndKeepsTheLog()
        {
            var log = new NoticeLog(time);

            log.Error("failed");
            log.ClearLatest();

            Assert.Null(log.Latest);
            Assert.Single(log.Notices);
        }

        [AvaloniaFact]
        public void Clear_ANoticeOnTheFooter_EmptiesTheLogAndTheFooter()
        {
            var log = new NoticeLog(time);

            log.Info("saved");
            log.Error("failed");
            log.Clear();

            Assert.Empty(log.Notices);
            Assert.Null(log.Latest);
        }

        [AvaloniaFact]
        public void Error_FromAWorkerThread_AddsOnTheUiThread()
        {
            var log = new NoticeLog(time);

            Task.Run(() => log.Error("failed")).Wait();
            Assert.Empty(log.Notices);

            Dispatcher.UIThread.RunJobs();

            Assert.Equal("failed", Assert.Single(log.Notices).Text);
            Assert.Equal("failed", log.Latest?.Text);
        }

        private void Pass(double seconds)
        {
            time.Now += (long)(seconds * time.TimestampFrequency);
            time.FireDueTimers();
            Dispatcher.UIThread.RunJobs();
        }
    }
}
