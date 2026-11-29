namespace ActiveCombat.Movesets;

/// <summary>
/// The melee weapon classes that get movesets, told apart by skill, hands and primary attack. Bows, crossbows,
/// staffs, tools and torches have none.
/// </summary>
internal enum WeaponClass
{
    None = 0,
    Fists = 1,
    Knives = 2,
    DualKnives = 3,
    Swords = 4,
    Greatswords = 5,
    Axes = 6,
    DualAxes = 7,
    Battleaxes = 8,
    Maces = 9,
    Sledges = 10,
    Spears = 11,
    Atgeirs = 12,
}

internal static class WeaponClasses
{
    public static WeaponClass Of(ItemDrop.ItemData weapon)
    {
        if (weapon == null)
        {
            return WeaponClass.None;
        }

        ItemDrop.ItemData.SharedData shared = weapon.m_shared;
        ItemDrop.ItemData.ItemType type = shared.m_itemType;
        if (type is ItemDrop.ItemData.ItemType.Torch or ItemDrop.ItemData.ItemType.Tool)
        {
            return WeaponClass.None;
        }

        bool twoHanded = type is ItemDrop.ItemData.ItemType.TwoHandedWeapon or ItemDrop.ItemData.ItemType.TwoHandedWeaponLeft;
        string attack = shared.m_attack?.m_attackAnimation ?? "";
        return shared.m_skillType switch
        {
            Skills.SkillType.Unarmed => WeaponClass.Fists,
            Skills.SkillType.Knives => twoHanded ? WeaponClass.DualKnives : WeaponClass.Knives,
            Skills.SkillType.Swords when attack == "greatsword" => WeaponClass.Greatswords,
            Skills.SkillType.Swords when attack == "swing_longsword" => WeaponClass.Swords,
            Skills.SkillType.Axes when attack == "dualaxes" => WeaponClass.DualAxes,
            Skills.SkillType.Axes when attack == "battleaxe_attack" => WeaponClass.Battleaxes,
            Skills.SkillType.Axes when attack == "swing_axe" => WeaponClass.Axes,
            Skills.SkillType.Clubs when attack == "swing_sledge" => WeaponClass.Sledges,
            Skills.SkillType.Clubs when attack == "swing_longsword" => WeaponClass.Maces,
            Skills.SkillType.Spears when attack == "spear_poke" => WeaponClass.Spears,
            Skills.SkillType.Polearms => WeaponClass.Atgeirs,
            _ => WeaponClass.None,
        };
    }
}
