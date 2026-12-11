// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Compositing;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Texturing.Sources;

namespace CMiX.Core.Processors
{
    // Gives the texture sources that a composition shows.
    public class TextureListProcessor
    {
        private readonly ControlRepository repository;
        private readonly VisibilityProcessor visibility;

        // The engine asks for the textures each frame, so one set serves every call.
        private readonly HashSet<ITextureSource> shownTextures = new();

        public TextureListProcessor(ControlRepository repository, VisibilityProcessor visibility)
        {
            this.repository = repository;
            this.visibility = visibility;
        }

        // The visible texture sources of one composition, in the order of the repository.
        public IReadOnlyList<Guid> GetTextureSourceIds(Guid compositionId)
        {
            FindShownTextures(compositionId);

            var ids = new List<Guid>(shownTextures.Count);
            foreach (var texture in repository.Textures)
                if (shownTextures.Contains(texture) && !visibility.IsHidden(texture.ID))
                    ids.Add(texture.ID);

            return ids;
        }

        // The textures in a visible list of the composition, and the textures that their filters read.
        private void FindShownTextures(Guid compositionId)
        {
            shownTextures.Clear();
            foreach (var texture in repository.Textures)
                if (IsInAListOf(texture, compositionId))
                    AddWithFilterInputs(texture);
        }

        private bool IsInAListOf(ITextureSource texture, Guid compositionId)
        {
            foreach (var list in repository.ListsOf(texture))
                if (list.Hidden?.Value != true && IsUnder(list, compositionId))
                    return true;

            return false;
        }

        private bool IsUnder(CollectionManager list, Guid compositionId)
        {
            if (list.Owner is Composition composition)
                return composition.ID == compositionId;

            // A filter of a texture reads its inputs with that texture (see AddWithFilterInputs).
            if (list.Owner is null or ITextureSource)
                return false;

            foreach (var parent in repository.ListsOf(list.Owner))
                if (IsUnder(parent, compositionId))
                    return true;

            return false;
        }

        private void AddWithFilterInputs(ITextureSource texture)
        {
            if (!shownTextures.Add(texture))
                return;

            foreach (var filter in TextureSourceFilters.Of(texture))
                foreach (var input in filter.TextureSelectors)
                    if (!input.Hidden.Value)
                        foreach (var read in input.ManagerData.Items.OfType<ITextureSource>())
                            AddWithFilterInputs(read);
        }
    }
}
