using System.Collections.Generic;

namespace ActiveCombat.Actions;

/// <summary>
/// Sheathed weapons stay equipped across a logout. The game unequips weapons when it sheathes them (with the hide key,
/// or on its own at a crafting station) and only saves what is equipped, so a character that logs out sheathed comes
/// back empty-handed. While the character is saved, its sheathed weapons count as equipped, so they come back in hand,
/// and an off-hand weapon back in the left hand.
/// </summary>
internal static class SheathedWeaponsSaved
{
    /// <summary>Without it, sheathed weapons are unequipped after a logout, as in vanilla.</summary>
    public const string Feature = "Sheathed weapons saved";

    /// <summary>Before the save: marks the sheathed weapons as equipped. Returns them, to unmark afterwards.</summary>
    public static List<ItemDrop.ItemData> BeforeSave(Player player)
    {
        List<ItemDrop.ItemData> marked = [];
        foreach (ItemDrop.ItemData item in new[] { player.m_hiddenLeftItem, player.m_hiddenRightItem })
        {
            if (item != null && !item.m_equipped && player.m_inventory.ContainsItem(item))
            {
                item.m_equipped = true;
                marked.Add(item);
            }
        }

        return marked;
    }

    public static void AfterSave(List<ItemDrop.ItemData> marked)
    {
        if (marked == null)
        {
            return;
        }

        foreach (ItemDrop.ItemData item in marked)
        {
            item.m_equipped = false;
        }
    }
}
