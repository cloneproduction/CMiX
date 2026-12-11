// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Threading.Tasks;
using CMiX.Core;
using CMiX.Core.Compositing;
using CMiX.Core.Networking;
using CMiX.Core.Persistence;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Transactions;
using CMiX.Core.Undo;
using Microsoft.Extensions.DependencyInjection;

namespace CMiX.Studio.Avalonia.Persistence
{
    // The running session: the project, its six repository lists, and the way a file replaces them.
    public sealed class ProjectSession
    {
        private readonly Project _project;
        private readonly UndoManager _undoManager;
        private readonly ISyncTarget _syncTarget;
        private readonly SyncPeer _sync;
        private readonly ChangeOrigins _origins;
        private readonly TransactionManager _transactions;
        private readonly PrefabManager[] _lists;

        public ProjectSession(Project project,
                              PrefabManager textures,
                              PrefabManager entities,
                              PrefabManager cameras,
                              PrefabManager lights,
                              PrefabManager beats,
                              PrefabManager colorPalettes,
                              UndoManager undoManager,
                              ISyncTarget syncTarget,
                              SyncPeer sync,
                              ChangeOrigins origins,
                              TransactionManager transactions)
        {
            _project = project;
            Textures = textures;
            Entities = entities;
            Cameras = cameras;
            Lights = lights;
            Beats = beats;
            ColorPalettes = colorPalettes;
            _undoManager = undoManager;
            _syncTarget = syncTarget;
            _sync = sync;
            _origins = origins;
            _transactions = transactions;
            _lists = new[] { textures, entities, cameras, lights, beats, colorPalettes };
        }

        // The six lists are transient in the container, so the session is the one place that holds the live ones.
        public static ProjectSession Create(IServiceProvider provider)
        {
            var session = ActivatorUtilities.CreateInstance<ProjectSession>(provider);
            session.Start();
            return session;
        }

        public PrefabManager Textures { get; }
        public PrefabManager Entities { get; }
        public PrefabManager Cameras { get; }
        public PrefabManager Lights { get; }
        public PrefabManager Beats { get; }
        public PrefabManager ColorPalettes { get; }

        private void Start()
        {
            SetupList(Textures, nameof(Textures));
            SetupList(Entities, nameof(Entities));
            SetupList(Cameras, nameof(Cameras));
            SetupList(Lights, nameof(Lights));
            SetupList(Beats, nameof(Beats));
            SetupList(ColorPalettes, nameof(ColorPalettes));
            _sync.SnapshotApplied += OnSnapshotApplied;
        }

        // The IDs are on the wire.
        private void SetupList(PrefabManager list, string name)
        {
            list.ManagerData.ID = DerivedId.Of(ManagerIDs.Project, name);
            list.Activate();
        }

        // A snapshot carries the project only. The undo manager stays untouched here, because ProjectSyncTarget clears it.
        private void OnSnapshotApplied(object? sender, EventArgs e)
        {
            using (_origins.Enter(ChangeOrigin.Load))
                ClearLists();
        }

        private void ClearLists()
        {
            foreach (var list in _lists)
                list.ClearItems();
        }

        // One message. The undo clear comes last: it releases the removed controls that its commands still hold.
        public void ClearAll()
        {
            using (_transactions.Begin())
            {
                _project.CompositionManager.ClearItems();
                ClearLists();
                _project.Reset();
            }
            _undoManager.Clear();
        }

        // The file replaces the session. It sends no message and records no undo step. A failed apply leaves an empty session.
        public void LoadProject(ProjectModel model)
        {
            using (_origins.Enter(ChangeOrigin.Load))
            {
                ClearAll();
                try
                {
                    _syncTarget.ApplySnapshot(model);
                }
                catch
                {
                    ClearAll();
                    throw;
                }
            }
        }

        // A peer that is not joined adopts the store state when it joins. A push failure is a sync failure.
        public async Task PushToPeersAsync()
        {
            try
            {
                if (_sync.IsJoined && _sync.IsWriter)
                    await _sync.PushAsync();
            }
            catch (Exception ex)
            {
                _sync.ErrorMessage = ex.Message;
            }
        }

        public ProjectModel CaptureProject() => (ProjectModel)_project.ToModel();

        public Task<ProjectModel> ReadAsync(string path) => Task.Run(() => ProjectSerializer.Load(path));

        public Task WriteAsync(ProjectModel model, string path) => Task.Run(() => ProjectSerializer.Save(model, path));
    }
}
