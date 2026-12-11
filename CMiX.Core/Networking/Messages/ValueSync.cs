// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;
using CMiX.Core.Transactions;
using CMiX.Core.Undo;

namespace CMiX.Core.Networking.Messages
{
    public sealed class ValueSync : IValueSync
    {
        private readonly UndoManager _undoManager;
        private readonly ControlMessenger _messenger;
        private readonly TimeProvider _time;
        private readonly ChangeOrigins _origins;
        private readonly long _sendIntervalTicks;

        private IControl _value;
        private IControlModel _before;
        private DragHandle _drag;
        private long _lastSendTicks;
        private bool _sendPending;
        private bool _cancelling;

        public ValueSync(UndoManager undoManager, ControlMessenger messenger, TimeProvider time, ChangeOrigins origins)
        {
            _undoManager = undoManager;
            _messenger = messenger;
            _time = time;
            _origins = origins;
            _sendIntervalTicks = time.TimestampFrequency / 60;
        }

        public IValueDrag BeginDrag()
        {
            if (_drag != null) EndDrag();
            _drag = new DragHandle(this);
            _lastSendTicks = _time.GetTimestamp() - _sendIntervalTicks;
            _sendPending = false;
            _before = null;
            return _drag;
        }

        // Ends the drag that opened it. A stale handle ends nothing.
        private sealed class DragHandle : IValueDrag
        {
            private readonly ValueSync _owner;

            public DragHandle(ValueSync owner) => _owner = owner;

            public void Dispose()
            {
                if (_owner._drag == this) _owner.EndDrag();
            }

            public void Cancel()
            {
                if (_owner._drag == this) _owner.CancelDrag();
            }
        }

        public void Changing(IControl value)
        {
            if (!_origins.SendsMessages) return;
            _value = value;
            // In a drag the model before the first write is the before of the undo step.
            if (_drag == null || _before == null)
                _before = _value.ToModel();
        }

        public void Changed(IControl value)
        {
            if (!_origins.SendsMessages) return;
            _value = value;
            if (_drag != null)
            {
                WriteInDrag();
                return;
            }

            Record(_before, _value.ToModel());
            _before = null;
            SendNow();
        }

        public void Send(IControl value)
        {
            if (!_origins.SendsMessages) return;
            _value = value;
            if (_drag != null)
            {
                _before = null;
                WriteInDrag();
                return;
            }

            SendNow();
        }

        // A write during a drag rate limits the messages. The handle records the undo step at the end.
        private void WriteInDrag()
        {
            if (_cancelling) return;

            var now = _time.GetTimestamp();
            if (now - _lastSendTicks >= _sendIntervalTicks)
            {
                _lastSendTicks = now;
                _sendPending = false;
                SendNow();
            }
            else
                _sendPending = true;
        }

        // Always sends the value the gesture ended on, so a throttled write is never the last one.
        private void EndDrag()
        {
            if (_drag == null) return;
            _drag = null;

            if (_sendPending)
            {
                _sendPending = false;
                SendNow();
            }

            if (_before != null)
            {
                var before = _before;
                _before = null;
                Record(before, _value.ToModel());
            }
        }

        // Puts back the model of the start, sends it once and records no undo step. A drag with no undoable write ends as usual.
        private void CancelDrag()
        {
            var before = _before;
            if (before == null)
            {
                EndDrag();
                return;
            }

            _cancelling = true;
            try
            {
                _value.FromModel(before);
            }
            finally
            {
                _cancelling = false;
            }

            _drag = null;
            _before = null;
            _sendPending = false;
            SendNow();
        }

        private void Record(IControlModel before, IControlModel after) =>
            _undoManager.Push(new ValueChangedUndoCommand(_value, before, after));

        private void SendNow() =>
            _messenger.SendMessage(new MessageValueChanged(_value.ID, _value.ToModel()));
    }
}
