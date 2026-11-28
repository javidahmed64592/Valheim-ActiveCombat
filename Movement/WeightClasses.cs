using System.Collections.Generic;

using ActiveCombat.Core;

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
/// The items' shared data is changed in place, so the tooltips show the new values and items already in inventories
/// follow. The vanilla values are kept, so turning the setting off puts them back.
/// </para>
/// </summary>
internal static class WeightClasses
{
    /// <summary>Without it, weapons and shields keep their vanilla movement penalties.</summary>
    public const string Feature = "Weight classes";

    private const float Greatsword = -0.10f;
    private const float Massive = -0.15f;
    private const float Buckler = -0.02f;

    /// <summary>The vanilla penalty of every item changed, to put back.</summary>
    private static readonly Dictionary<ItemDrop.ItemData.SharedData, float> Vanilla = [];

    /// <summary>Applies or removes the weight classes for every item in the object database.</summary>
    public static void Apply(ObjectDB db)
    {
        if (db == null || db.m_items == null)
        {
            return;
        }

        bool on = CombatConfig.WeightClasses.Value && SafePatcher.IsOn(Feature);
        foreach (UnityEngine.GameObject prefab in db.m_items)
        {
            ItemDrop.ItemData.SharedData shared = prefab != null ? prefab.GetComponent<ItemDrop>()?.m_itemData?.m_shared : null;
            if (shared == null)
            {
                continue;
            }

            if (!Vanilla.TryGetValue(shared, out float vanilla))
            {
                vanilla = shared.m_movementModifier;
            }

            float? target = on ? Target(prefab.name, shared, vanilla) : null;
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
    private static float? Target(string prefab, ItemDrop.ItemData.SharedData shared, float vanilla)
    {
        if (shared.m_itemType == ItemDrop.ItemData.ItemType.Shield)
        {
            // Only bucklers that slow you like a round shield.
            return prefab.Contains("Buckler") && vanilla <= -0.05f ? Buckler : null;
        }

        return shared.m_itemType == ItemDrop.ItemData.ItemType.TwoHandedWeapon
            ? shared.m_attack?.m_attackAnimation switch
            {
                "greatsword" => Greatsword,
                "battleaxe_attack" or "swing_sledge" => Massive,
                _ => null,
            }
            : null;
    }
}
