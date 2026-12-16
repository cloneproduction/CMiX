// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Threading;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Studio.Avalonia.Notices
{
    // Keeps the latest notice of the session. A caller on any thread can add; the add runs on the UI thread.
    public sealed partial class NoticeLog : ObservableObject
    {
        public static readonly TimeSpan LatestDuration = TimeSpan.FromSeconds(5);

        private readonly TimeProvider time;
        private ITimer? latestTimer;
        private int latestVersion;

        // The notice that the footer shows. An Info or a Warning goes away after LatestDuration. An Error stays until the next notice.
        [ObservableProperty]
        private Notice? latest;

        public NoticeLog(TimeProvider time)
        {
            this.time = time;
        }

        public void Info(string text) => Add(NoticeLevel.Info, text);

        public void Warning(string text) => Add(NoticeLevel.Warning, text);

        public void Error(string text) => Add(NoticeLevel.Error, text);

        private void Add(NoticeLevel level, string text) => RunOnUiThread(() => AddOnUiThread(level, text));

        private void AddOnUiThread(NoticeLevel level, string text)
        {
            if (IsRepeatOfLatest(level, text))
            {
                Latest!.Count++;
                Latest.Time = time.GetLocalNow();
            }
            else
            {
                Latest = new Notice(level, text, time.GetLocalNow());
            }

            StopLatestTimer();
            if (level != NoticeLevel.Error)
                StartLatestTimer();
        }

        private bool IsRepeatOfLatest(NoticeLevel level, string text)
        {
            if (Latest is null)
                return false;

            return Latest.Level == level && Latest.Text == text;
        }

        private void StartLatestTimer()
        {
            var version = ++latestVersion;
            latestTimer = time.CreateTimer(_ => RunOnUiThread(() => EndLatest(version)), null, LatestDuration, Timeout.InfiniteTimeSpan);
        }

        private void StopLatestTimer()
        {
            latestVersion++;
            latestTimer?.Dispose();
            latestTimer = null;
        }

        private void EndLatest(int version)
        {
            if (version != latestVersion)
                return;

            StopLatestTimer();
            Latest = null;
        }

        private static void RunOnUiThread(Action action)
        {
            if (Dispatcher.UIThread.CheckAccess())
                action();
            else
                Dispatcher.UIThread.Post(action);
        }
    }
}
