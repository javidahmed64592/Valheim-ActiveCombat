using System.Collections.Generic;

using ActiveCombat.Core;
using ActiveCombat.Movesets;

using Jotunn.Managers;

namespace ActiveCombat.Movement;

/// <summary>
/// <para>
/// Evens out the movement penalties of weapons and shields so each weight class slows you the same: light weapons
/// (knives, fists) none, standard weapons 5%, greatswords 10%, battleaxes and sledges 15%. Vanilla gives greatswords
/// only 5% though they weigh as much as sledges, raises the Deep North battleaxes and sledges to 20%, and slows you
/// as much with a buckler as with a round shield; here greatswords are 10%, every battleaxe and sledge 15%, and
/// bucklers 2%.
/// </para>
/// <para>
/// Two-handed weapons are matched by weapon class, so another mod's two-handed weapon gets a weight class only when
/// it is one of those classes. A weapon class another mod adds can set its own penalty for every weapon in it.
/// </para>
/// <para>
/// The items' shared data is changed in place, so the tooltips show the new values and items already in inventories
/// follow. The vanilla values are kept, so turning the setting off puts them back.
/// </para>
/// <para>
/// It runs from Jotunn's item events rather than patches on ObjectDB: Jotunn wraps every patch on ObjectDB.Awake and
/// CopyOtherDB to see which mod added which prefabs, and that wrapping reached SafePatcher's shared guard, slowing
/// every patched method in the mod.
/// </para>
/// </summary>
internal static class WeightClasses
{
    private const float Greatsword = -0.10f;
    private const float Massive = -0.15f;
    private const float Buckler = -0.02f;

    /// <summary>The vanilla penalty of every item changed, to put back.</summary>
    private static readonly Dictionary<ItemDrop.ItemData.SharedData, float> Vanilla = [];

    /// <summary>Applies the weight classes whenever the game's items are loaded: in the main menu and in each world.</summary>
    public static void Subscribe()
    {
        ItemManager.OnItemsRegisteredFejd += ApplyToCurrent;
        ItemManager.OnItemsRegistered += ApplyToCurrent;
    }

    public static void Unsubscribe()
    {
        ItemManager.OnItemsRegisteredFejd -= ApplyToCurrent;
        ItemManager.OnItemsRegistered -= ApplyToCurrent;
    }

    private static void ApplyToCurrent()
    {
        Apply(ObjectDB.instance);
    }

    /// <summary>Applies or removes the weight classes for every item in the object database.</summary>
    public static void Apply(ObjectDB db)
    {
        if (db == null || db.m_items == null)
        {
            return;
        }

        bool on = CombatConfig.WeightClasses.Value;
        foreach (UnityEngine.GameObject prefab in db.m_items)
        {
            ItemDrop.ItemData item = prefab != null ? prefab.GetComponent<ItemDrop>()?.m_itemData : null;
            ItemDrop.ItemData.SharedData shared = item?.m_shared;
            if (shared == null)
            {
                continue;
            }

            if (!Vanilla.TryGetValue(shared, out float vanilla))
            {
                vanilla = shared.m_movementModifier;
            }

            float? target = on ? Target(prefab.name, item, vanilla) : null;
            if (target.HasValue && target.Value != vanilla)
            {
                Vanilla[shared] = vanilla;
                shared.m_movementModifier = target.Value;
            }
            else if (Vanilla.Remove(shared))
            {
                shared.m_movementModifier = vanilla;
            }
        }
    }

    /// <summary>The item's penalty in its weight class, or null to leave it as it is.</summary>
    private static float? Target(string prefab, ItemDrop.ItemData item, float vanilla)
    {
        ItemDrop.ItemData.SharedData shared = item.m_shared;
        if (shared.m_itemType == ItemDrop.ItemData.ItemType.Shield)
        {
            // Only bucklers that slow you like a round shield.
            return prefab.Contains("Buckler") && vanilla <= -0.05f ? Buckler : null;
        }

        WeaponClass weapon = WeaponClasses.Of(item, prefab);
        return shared.m_itemType switch
        {
            _ when weapon.MovementModifier.HasValue => weapon.MovementModifier,
            ItemDrop.ItemData.ItemType.TwoHandedWeapon when weapon == WeaponClass.Greatswords => Greatsword,
            ItemDrop.ItemData.ItemType.TwoHandedWeapon when weapon == WeaponClass.Battleaxes || weapon == WeaponClass.Sledges => Massive,
            _ => null,
        };
    }
}
