// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Networking.Messages;
using CMiX.Core.Texturing.Filters;

namespace CMiX.Core.Prefabs.Managers
{
    public class ListMessageApplier
    {
        public ListMessageApplier()
        { 

        }

        public bool Handle(CollectionManager collection, IMessage message)
        {
            switch (message)
            {
                case null:
                    throw new ArgumentNullException(nameof(message));

                case MessageSelectItem messageSelectItem:
                    collection.Select(messageSelectItem.ControlID);
                    return true;

                case MessageAddItem messageAddItem:
                    // A late peer can see an add for an item its snapshot already holds.
                    if (messageAddItem.Model is IItemModel model && collection.ManagerData.Items.Any(item => item.ID == model.ID))
                    {
                        collection.ManagerData.SelectAt(messageAddItem.SelectedIndex);
                        return true;
                    }
                    collection.InsertItem(messageAddItem.Model, messageAddItem.SelectedIndex);
                    return true;

                case MessageRemoveItem messageRemoveItem:
                    collection.RemoveItem(messageRemoveItem.ModelID);
                    collection.ManagerData.SelectAt(messageRemoveItem.SelectedIndex);
                    return true;

                case MessageMoveItem messageMoveItem:
                    collection.ManagerData.Move(messageMoveItem.OldIndex, messageMoveItem.NewIndex);
                    return true;

                case MessageClearSelection:
                    collection.ManagerData.ClearSelection();
                    return true;

                case MessageSetPresetName messageSetPresetName:
                    if (collection.ControlRepository.GetControl(messageSetPresetName.ControlID) is TextureFilterBase filter)
                        filter.PresetName = messageSetPresetName.Name;
                    return true;

                default:
                    return false;
            }
        }
    }
}
