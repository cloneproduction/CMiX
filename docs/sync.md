# Sync over Redis

This file is a part of the development notes. The start is [DEVELOPMENT.md](DEVELOPMENT.md).

## The three parts

A sync has three parts: the Studio, one or more engines, and one Redis server.
A **peer** is one running process that connects to Redis: the Studio, one vvvv
engine, or one CMiX.Console.

Redis is the source of truth. All peers connect to Redis. No peer connects to
another peer.

There is one writer. Only the Studio appends to the stream and writes the
snapshot. Engines read and apply. An engine never appends and never pushes.

Two Studios on one show are not supported. When both change the same list at the
same moment, a Studio can keep another order than the engines, and it still
shows "In sync". A Studio writes a warning to the Log when it sees another
Studio on its show.

## The keys

All keys live under one prefix. The default prefix is `cmix:default`. Give each
show its own prefix if several shows share one server. Another Redis database number does not separate them,
because the pub/sub channels ignore the database number.

| Key | Type | Content |
|---|---|---|
| `{prefix}:updates` | stream | one entry per message, field `env` with the MessagePack bytes of a `MessageEnvelope` |
| `{prefix}:snapshot` | hash | `model` (the MessagePack bytes of the `ProjectModel`), `streamId` (the stream position the model is valid for), `writtenBy` (the peer ID), `writtenAt` (the UTC time), `protocol` (`SyncProtocol.Version` of the writer, 1 when missing). A write replaces the whole hash |
| `{prefix}:tail` | string | the ID of the newest entry, written in one step with the entry |
| `{prefix}:peers:{peerId}` | hash with a 6 s TTL | `name`, `role`, `host`, `lastAppliedId`, `protocol`. An engine can add its numbers: `primary` (`1` or `0`), `fps`, `slowestFrame` (milliseconds), `gpu` and `cpu` (percent), `vramUsed` and `vramTotal` (bytes). A number that is missing has no field. A write replaces the whole hash and sets the TTL, in one step |
| `{prefix}:wake` | pub/sub channel | an empty message after each append, to wake the readers |
| `{prefix}:modulators:ModulatorOutput:{modulatorId}:{output}` | pub/sub channel | the outputs of a modulator, sent by the primary engine once per frame. Not a part of the sync, see The outputs of the modulators |
| `{prefix}:engine:{name}:{id}` | pub/sub channel | a message of a source, sent by the primary engine once per frame, for example `engine:playhead:{modulatorId}`. Not a part of the sync, see The playheads of the engine |
| `{prefix}:engine:beat` | pub/sub channel | the beats that the primary engine has played, sent once per frame. It has no ID, because one engine has one beat. Not a part of the sync, see The beats of the engine |

## The rules

**Send.** The messenger gives the message to the peer. A transaction ends with one message: a `MessageTransaction` when it holds two or more. A peer that is not a
writer drops it. A writer wraps the message in an envelope with its peer ID and
a new message ID, serializes the envelope, and puts the bytes in one queue. One
task appends the entries in queue order, so a slider drag keeps its order. A
failed append waits 500 ms and tries the same entry again. The queue appends
only while the peer is joined and connected, and not during a push. The edits of a push
wait and go out after the project. Each edit carries the position of the Studio. Redis
refuses an edit, a snapshot or a trim when its tail is below that position. A Lua script
(`RedisScripts`) checks it and writes in one step. The entry of a push is never refused.

**Receive.** One follower task reads the entries after the last applied
position. It waits for the wake signal, or for 250 ms, whichever comes first.
The follower skips an entry that the peer sent itself, but it still moves its position
forward. The peer also skips an entry with a message ID that it applied before.
It remembers the last 1000 message IDs for this. The follower applies one read
batch, up to 256 entries, in one action on the dispatcher. On the Studio that
is the UI thread. On the vvvv engine it is the mainloop.

**Join.** The peer reads the snapshot and applies the model. It then replays
the stream from the snapshot position to the tail, in batches of 256 entries.
The replay after a snapshot also applies the entries that the peer sent itself, because the snapshot can be older.
Then it starts the follower. An engine joins by itself and tries again until it
succeeds.

**Push.** Only the Studio pushes. It drops the queue, captures the loaded
project, appends it as one snapshot entry, writes the snapshot key with the ID
of that entry, and trims the stream to that ID. The running peers get the
entry. A late peer gets the snapshot. A push that fails while the Studio is connected
shows "Not in sync". A push that fails in an outage is sent again at the reconnect.
A project that the user opens during a push is pushed after it.

**Pull.** Only the Studio pulls, and only while it is not joined. A pull is a
join: the Redis state replaces the loaded project. A pull of older data also pushes (see Gap).
A pull of an empty store pushes the loaded project, but not when an engine still plays a show (see Start check).
The menu entry Load from engine calls `SyncSetup.PullCommand`, which asks about unsaved changes first, as Open does.
After the pull the project has no file, also when the pull fails after it applied the snapshot. So a save never writes the project of Redis over the old file.

**Compaction.** Only the Studio compacts. After a structural edit it writes a
new snapshot at once. A `MessageTransaction` is structural when one of its parts is. After a value change or a selection it writes a new snapshot 5 s later.
More of these messages in that window do not restart the timer. The compactor then
trims the stream. It keeps every entry that is younger than 60 s, so a peer
that lags a little does not lose entries. The compactor waits with the capture
while own entries are not applied yet, so the snapshot position is never below
the entries of the edits that the snapshot holds.

**Gap.** A peer has a gap when the snapshot position is ahead of its own
position, and the oldest entry in the stream is newer than its own position.
The entries in between are trimmed, and only the snapshot has the state. An
empty stream has no gap. A tail below the own position is older data, for example
after Redis restarts on an old file. Every peer checks both on each store check.
On older data the Studio and the engines keep their project and leave the joined state.
An engine joins again when the tail is above its position again, after a push.
A pull of older data pushes the project at once, before any edit, so it reaches every engine. When that push
fails, the Studio shows "Not in sync" and the next pull pushes again. A start check that finds the same project in
older data pushes it too. A joined Studio that sees an engine ahead of the tail, for example after a restart of the
Studio or a clock that went back, pushes the project one time more. After a gap an engine joins again by itself from the store. The Studio keeps
its project, leaves the joined state and shows "Not in sync", until the user pushes or pulls. A push that waits
for its retry goes first. Data of another version shows "Update needed" or "Older data in Redis".

**Stale pause.** A follower that made no read for 30 s checks the gap before it
applies anything. This catches a process that was suspended.

**Reconnect.** The Redis client reconnects by itself. The follower waits with a
backoff from 1 s to 10 s and checks the gap before it reads again. It never replaces
the project of the Studio. A joined Studio runs the store check before it shows "Connected" and sends
the edits of the outage, so no edit hides older data. A reconnect
wakes the follower, so it does not sleep out the backoff. An engine that shows a project
runs the store check first, then it reads on, joins or waits. A compaction that
failed during the outage runs again when the store is back. A push of a joined
Studio that failed stays pending, and the Studio pushes again with the state
at the reconnect. A Stop and a Start forget it. The Studio also
writes the snapshot again when the store check finds no snapshot, for example
after a Redis restart without the data.

**Store check.** Every peer writes its own peer key every 2 s with a 6 s TTL. The
Studio reads the peer list, see The engines in the Network panel. Engines do not read the list.

**Follower.** After a join or a push that failed, a joined peer reads again. It
checks the gap first.

**Start check.** The Studio runs a check after it connects. On an empty store it
pushes without a click, because there is no show to lose. When an engine is above position zero on an empty store, Redis
lost its data and the engine still plays the show. The Studio then shows "Not in sync" with the reason, and pushes nothing.
It keeps this state over a reconnect, also when that engine stops, until the user clicks Send to engine or the peer stops.
An engine that is not back yet when the Studio starts is not seen, and the push reaches it. When the stored state
equals the loaded project, the Studio is in sync and empties the queue. In every other case the state
shows "Not in sync", sending is blocked, and the user clicks Send to engine (a push) or Load from engine (a pull).

**Protocol.** `SyncProtocol.Version` is the version of the data in the store. A peer
loads only a snapshot of its own version, and it ignores a message of another version. A peer of an older version ignores a `MessageTransaction`. On a newer one it shows "Update needed", until the store holds
a version that it can load. On an
older one it shows "Older data in Redis": the Studio can push over it and cannot pull, and
an engine joins by itself after the push.
The numbers in the key of an engine did not raise the version: a peer skips a field that it does not know, and a missing field is a missing number.

**Type names on the wire.** MessagePack writes assembly-qualified type names. A move of a message type or a model type
between projects changes the wire. Studio and engine update together, and `SyncProtocol.Version` goes up.

**In sync.** A peer is in sync when it is connected, joined, and its position
equals the tail.

**The UI and the engine mainloop.** No Redis call runs on the UI thread. The
one accepted UI pause is the apply of a large snapshot, because the controls
are bound to the UI. The engine patch uses one `EngineHost` object. `Create`
makes it. `Start (Options, Read Batch)` builds the services and starts the
engine peer with a `MainloopQueue`. The getters `ServiceProvider` and
`MainloopQueue` give the rest of the patch what it needs. `Start` runs once,
and a second call throws. The patch drains the queue once per frame with
`Drain`. Every apply, every event and every property change of the peer then
run on the mainloop. The read batch is the number of entries that one such
action applies. The default is 256. A larger value gives a faster catch-up and
a longer frame. A patch that stops draining stalls the peer. `Dispose` calls
`SyncPeer.Stop` and then `Close` on the queue, so the peer stops at once. `Stop`
ends the `SyncRun` of the last `Start`. The `Dispose` of the patch must call it. `CMiX.Console` has no mainloop, has no
`EngineHost`, and applies inline.

## Load

Up to 42 peers send about 255 commands per second while the show is idle, and
about 3,000 commands per second while the user drags a slider.

The Studio finds the peers with a SCAN over the whole database. Give CMiX its
own database number in `connection.json` if other tools fill the same database
with many keys.

## The headless engine

`CMiX.Console` is an engine without a window. It takes these arguments:

    --ip <address>      Redis server address. Default 127.0.0.1.
    --port <number>     Redis server port. Default 6379.
    --db <number>       Redis database index. Default 0.
    --user <name>       Redis user name. Default default.
    --password <text>   Redis password. Default empty.
    --prefix <text>     Key prefix for the store. Default cmix:default.
    --name <text>       Peer name. Default is the machine name.
    --credential <text> Name of a generic credential in the Windows Credential Manager.
                        Its user name and password replace --user and --password. Default empty.
    --help              Show this usage text.

The Console prints the user name and its source after it reads the arguments.

It prints the status, the applied count and the positions when they change.

To run two engines for a test, start it twice with two names:

    CMiX.Console --name Engine-1
    CMiX.Console --name Engine-2

Both join, and the Network panel of the Studio shows both.

## The engines in the Network panel

**Numbers.** Each engine writes its numbers in its peer key every 2 s. The table of The keys lists the fields.
`FrameTimes` counts the calls of `Drain`, so `fps` and `slowestFrame` are the numbers of the main loop, not of the output
window. `MachineLoad` reads the first NVIDIA card with `nvml.dll` of the driver, and the CPU of the whole machine. A
machine with no NVIDIA card gives no GPU number and no VRAM number.

**Primary.** `EngineHost.IsPrimary` says that the engine is the primary. The patch sets it, and it is false until then.
When engines run and none says primary, the panel shows `No primary`.
A show has one primary. All the other engines are `replica`. CMiX does not refuse a second primary: it is an error of the
setup, and the panel shows the names, for example `2 primaries: DL-WALL-01, DL-WALL-02`. In the show patch, the role is
`assignment.role` in the settings of each machine. A machine with no role is primary, so set `replica` on the others.

**Late.** `EngineLateness` measures, on the clock of the Studio, the age of the first stream position above the position
of the engine. An engine is late after two readings in a row with an age above two times the store check interval. An
engine at the tail is never late.

**Frozen.** The main loop of the engine made no frame for 5 s (`EngineRow.FrozenLimit`), but its sync still writes the
peer key. The picture stands still, and the engine follows no edit. The Frame column shows the time since the last frame.
A long load of a project can show it too. An engine that is frozen and late shows Frozen.
The `Log` gets one line for the freeze and one line for the return.

**Lost.** `EngineList` remembers each engine. An engine that is not in the last reading is lost, 4 to 9 s after it stops.
A crash and a normal close look the same. An engine that starts again on the same machine with the same name takes its
line (`EngineRestarts`). After an outage of Redis, the engines have some seconds to come back before they are lost (`EngineGrace`).
Until then their state is Unknown. The `Log` gets one line for a loss and one line for the return.

**Other version.** The protocol of the engine differs from the protocol of the Studio, so the engine does not follow the
project.

**Response.** The time of the last write of the peer key of the Studio (`SyncPeer.ResponseTime`). It is null when the
store gave no answer.

**A key with no end.** An old build can leave a peer key with no TTL. The Studio shows it as an engine for ever. For such
a key, `redis-cli TTL` gives -1, and `redis-cli DEL` removes it:

    redis-cli TTL cmix:default:peers:{peerId}
    redis-cli DEL cmix:default:peers:{peerId}

## The tests

`CMiX.Core.Tests/README-redis.md` tells you how to run the sync tests. The fast
set skips the tests that need a server:

    dotnet test CMiX.Core.Tests\CMiX.Core.Tests.csproj --filter "Category!=Redis"

The Redis set needs a Redis or a Memurai on `127.0.0.1:6379`:

    dotnet test CMiX.Core.Tests\CMiX.Core.Tests.csproj --filter "Category=Redis"

The tests skip when no server answers.

## The outputs of the modulators

The Studio shows the value that the engine plays for a modulated control: a number field, a whole number, a slider, a
toggle and a held button. This path is not the sync: it changes no project data, and nothing is stored.

1. The primary engine publishes each output of a `Bound` modulator on its own channel. The message is the MessagePack
   bytes of the time of the engine and the list of values.
2. `RedisLatestMessages` has its own connection to Redis, for the outputs and the messages of the engine. It
   subscribes to two narrow prefixes, `{prefix}:modulators:ModulatorOutput:` and `{prefix}:engine:`, and keeps only the
   newest message of each channel. It counts the messages: the Network panel shows them as Received.
3. `EngineMessages` is the shared reader. It starts the subscription again when the `Options` of the peer change, for
   example with Connect in Preferences. `Attach` takes the peer that it follows. Only the Studio calls `Attach`, so an
   engine opens no connection for these messages. `Fresh` gives the newest message of a name, or null when it is older than 0.5 s.
4. `ModulatorOutputReader` gives the first value of an output, of the kind that the control asks for: a number, a whole
   number, or an on or off. It gives null when no fresh message holds a value of that kind.
5. `ModulatorOutputFollower` reads that value once per frame while the control is in the window, and sets the
   `ShownValue` of the control. With null, the control shows its stored value.

The Studio must use the server and the prefix of the engine. FFT, Tracking, VisitorData and the Redis modulators are not
`Bound`, so the engine does not publish them. Two primary engines on one prefix make the value jump, see Primary in The
engines in the Network panel.

## The playheads of the engine

The LFO, the Curve and the Step send the place that the engine plays in their loop. It is the message `playhead`, not an
output: the user cannot assign it. In the patch, `LFOModulator`, `StepModulator` and `CurveModulator` implement the
interface `IEngineMessageSource` and give the list `Messages`. A message has a name and a value of any type. One loop in
the patch Sync sends all the messages, and only the primary engine sends. No modulator knows the network.

The payload of `playhead` is a list of two `Float64` numbers:

1. The place in the loop, from 0 to 1, before the Phase knob. The Studio adds the Phase itself.
2. The number of loops.

`ModulatorPlayheadReader.PlayheadOf` gives both numbers and the age of the message, or null when there is no fresh message
with two good numbers. A modulator calls it when the graph asks for the place of the line. In Pause the age does not count.

| Modulator | What the Studio takes from the message |
|---|---|
| LFO, Curve in Loop and Step, in Seconds | The time that the first loop started, on the clock of the Studio. |
| Step in Beats | The loops of the engine minus the loops of the beat, as a whole number. The light bar changes with the beat. |
| Curve in Once | The time that the run started, on the clock of the Studio. |
| LFO and Curve in Loop, in Beats | Nothing. They follow the beats of the engine. |

When the messages stop, the last value stays. The line goes on from its place on the clock of the Studio, and a run in Once
goes to the end and holds. The next message aligns it again. After a Resync, the loops in Seconds and the step number
start at 0 until a message comes that is newer than the Resync. A run in Once does the same after a Play, and a Resync does not change it.

An engine that does not have this message sends no playhead, and the modulator runs on the clock of the Studio.

## The beats of the engine

The line of a modulator graph and the BPM pulse of the Studio follow the beat clock of the engine. As the outputs, this
path is not the sync.

1. The primary engine sends one number on `{prefix}:engine:beat`, each frame. It is one MessagePack double: the beats that
   it has played, with the fraction. The node `EngineMessagePublisher` in the patch Sync sends it.
2. `MasterBeatReader` reads the message with `EngineMessageReader` and adds the age of the message in beats. In Pause it adds
   no age.
3. `BeatAnimations` takes this number at each tick. With no fresh message, the clock of the Studio goes on from its last
   place.

After 1 s with no beat, the lit beat pad and the flash of beat 1 turn orange, and the line of a modulator graph goes dim.
The clock of the Studio goes on. The next beat removes the sign. The sign also works in Pause. Before the first beat there is no sign.

An engine that does not have this message sends no beats, and the Studio runs on its own clock.

To add a message:

1. In the engine, add it to the `Messages` of its source. For a value of the whole engine, add a publisher in the patch
   Sync, as for the beat.
2. In the Studio, call `EngineMessageReader.Read<T>` with the same name and the same type. For a message of a source,
   the name is `{name}:{id}`.

It needs no new prefix and no new subscription. The message must go out each frame, also when the value is the same,
because it is old after 0.5 s. Use a message only for a value of each frame. A message can get lost, so an event, for
example "the clip ended", must not use it. The compiler does not check the name and the type.
`EngineMessageNamesTests` checks the names of the playhead and the beat.

## An engine does not write to the stream

Do not make an engine a writer to get a value back. An engine with `IsWriter` on an empty store pushes its own empty
project, and the Studio then starts as not in sync. Publish the value on a channel, as the outputs of the modulators.
