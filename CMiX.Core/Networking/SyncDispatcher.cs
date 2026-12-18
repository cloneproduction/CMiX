// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Core.Networking
{
    // Runs an action on the thread of the host. With no dispatcher it runs at once, on the thread of the caller.
    internal sealed class SyncDispatcher
    {
        private Action<Action> _dispatcher;

        public void Set(Action<Action> dispatcher) => _dispatcher = dispatcher;

        public void Dispatch(Action action)
        {
            if (_dispatcher is not null)
                _dispatcher(action);
            else
                action();
        }

        public Task DispatchAsync(Action action) => DispatchAsync(() =>
        {
            action();
            return true;
        });

        // With no dispatcher, the error of the action is thrown at once and not in the task.
        public Task<T> DispatchAsync<T>(Func<T> func)
        {
            if (_dispatcher is null)
                return Task.FromResult(func());

            var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
            _dispatcher(() =>
            {
                try
                {
                    completion.SetResult(func());
                }
                catch (Exception ex)
                {
                    completion.SetException(ex);
                }
            });
            return completion.Task;
        }
    }
}
