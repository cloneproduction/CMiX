// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Compositing;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Prefabs.Visibility;
using CMiX.Core.Texturing.Sources;

namespace CMiX.Core.Rendering.RenderSteps;

// Gives the texture sources that a composition or a set of items shows.
public class TextureListProcessor
{
    private readonly ControlRepository repository;
    private readonly VisibilityProcessor visibility;

    // The engine asks for the textures each frame, so one set serves every call.
    private readonly HashSet<ITextureSource> shownTextures = [];

    public TextureListProcessor(ControlRepository repository, VisibilityProcessor visibility)
    {
        this.repository = repository;
        this.visibility = visibility;
    }

    // The visible texture sources of one composition, in the order of the repository.
    public IReadOnlyList<Guid> GetTextureSourceIds(Guid compositionId) => GetTextureSourceIds(new HashSet<Guid> { compositionId });

    // The visible texture sources that the items show, in the order of the repository: the textures among the items,
    // the textures in a visible list under an item, and the textures that their filters read.
    // A group that is not among the items stops the search.
    public IReadOnlyList<Guid> GetTextureSourceIds(IReadOnlySet<Guid> itemIds)
    {
        FindShownTextures(itemIds);

        var ids = new List<Guid>(shownTextures.Count);
        foreach (var texture in repository.Textures)
            if (shownTextures.Contains(texture) && !visibility.IsHidden(texture.ID))
                ids.Add(texture.ID);

        return ids;
    }

    private void FindShownTextures(IReadOnlySet<Guid> itemIds)
    {
        shownTextures.Clear();
        foreach (var texture in repository.Textures)
            if (itemIds.Contains(texture.ID) || IsInAListOf(texture, itemIds))
                AddWithFilterInputs(texture);
    }

    private bool IsInAListOf(ITextureSource texture, IReadOnlySet<Guid> itemIds)
    {
        foreach (var list in repository.ListsOf(texture))
            if (!list.Hidden.Value && IsUnder(list, itemIds))
                return true;

        return false;
    }

    private bool IsUnder(CollectionManager list, IReadOnlySet<Guid> itemIds)
    {
        if (list.Owner is null)
            return false;

        if (itemIds.Contains(list.Owner.ID))
            return true;

        // A filter of a texture reads its inputs with that texture (see AddWithFilterInputs).
        if (list.Owner is Composition or ITextureSource)
            return false;

        foreach (var parent in repository.ListsOf(list.Owner))
            if (IsUnder(parent, itemIds))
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
