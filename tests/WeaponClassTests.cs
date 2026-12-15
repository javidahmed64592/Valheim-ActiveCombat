using System;

using ActiveCombat.Movesets;

using Xunit;

using ItemType = ItemDrop.ItemData.ItemType;

namespace ActiveCombat.Tests;

public class WeaponClassTests
{
    [Theory]
    [InlineData(Skills.SkillType.Unarmed, ItemType.OneHandedWeapon, "unarmed_attack", "Fists")]
    [InlineData(Skills.SkillType.Knives, ItemType.OneHandedWeapon, "knife_stab", "Knives")]
    [InlineData(Skills.SkillType.Knives, ItemType.TwoHandedWeapon, "dual_knives", "DualKnives")]
    [InlineData(Skills.SkillType.Swords, ItemType.OneHandedWeapon, "swing_longsword", "Swords")]
    [InlineData(Skills.SkillType.Swords, ItemType.TwoHandedWeapon, "greatsword", "Greatswords")]
    [InlineData(Skills.SkillType.Axes, ItemType.OneHandedWeapon, "swing_axe", "Axes")]
    [InlineData(Skills.SkillType.Axes, ItemType.TwoHandedWeapon, "dualaxes", "DualAxes")]
    [InlineData(Skills.SkillType.Axes, ItemType.TwoHandedWeapon, "battleaxe_attack", "Battleaxes")]
    [InlineData(Skills.SkillType.Clubs, ItemType.OneHandedWeapon, "swing_longsword", "Maces")]
    [InlineData(Skills.SkillType.Clubs, ItemType.TwoHandedWeapon, "swing_sledge", "Sledges")]
    [InlineData(Skills.SkillType.Spears, ItemType.OneHandedWeapon, "spear_poke", "Spears")]
    [InlineData(Skills.SkillType.Polearms, ItemType.TwoHandedWeapon, "atgeir_attack", "Atgeirs")]
    [InlineData(Skills.SkillType.Bows, ItemType.Bow, "bow_fire", "None")]
    [InlineData(Skills.SkillType.Clubs, ItemType.Torch, "swing_longsword", "None")]
    [InlineData(Skills.SkillType.Axes, ItemType.Tool, "swing_axe", "None")]
    public void AWeaponsClassComesFromItsSkillHandsAndAttack(Skills.SkillType skill, ItemType type, string attack, string expected)
    {
        Assert.Equal(expected, WeaponClasses.Of(Weapon(skill, type, attack)).Name);
    }

    [Fact]
    public void AClassGivenToAPrefabWinsOverItsSkill()
    {
        ItemDrop.ItemData weapon = Weapon(Skills.SkillType.Swords, ItemType.OneHandedWeapon, "swing_longsword");
        WeaponClass added = WeaponClass.Add("TestWarpikes", -0.1f, WeaponClass.Spears);

        WeaponClasses.Set("TestWarpike", "testwarpikes");

        Assert.Same(added, WeaponClasses.Of(weapon, "TestWarpike"));
        Assert.Same(WeaponClass.Swords, WeaponClasses.Of(weapon, "SwordIron"));
        Assert.Same(WeaponClass.Spears, added.DualWieldAs);
    }

    [Fact]
    public void ClassNamesIgnoreCaseAndCannotBeTakenTwice()
    {
        Assert.Same(WeaponClass.Greatswords, WeaponClass.Named("greatSWORDS"));
        Assert.Null(WeaponClass.Named("Spoons"));
        Assert.Null(WeaponClass.Named(null));
        _ = Assert.Throws<ArgumentException>(() => WeaponClass.Add("swords", null, null));
    }

    [Fact]
    public void OnlyOneHandedClassesCanBeDualWielded()
    {
        Assert.Same(WeaponClass.Axes, WeaponClass.Axes.DualWieldAs);
        Assert.Null(WeaponClass.Greatswords.DualWieldAs);
        Assert.Null(WeaponClass.DualKnives.DualWieldAs);
        Assert.Same(WeaponClass.None, WeaponClasses.Of(null));
    }

    private static ItemDrop.ItemData Weapon(Skills.SkillType skill, ItemType type, string attack)
    {
        return new ItemDrop.ItemData
        {
            m_shared = new ItemDrop.ItemData.SharedData
            {
                m_skillType = skill,
                m_itemType = type,
                m_attack = TestAttack.New(attack),
            },
        };
    }
}
