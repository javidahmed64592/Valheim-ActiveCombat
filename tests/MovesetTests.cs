using System.Collections.Generic;
using System.Linq;

using ActiveCombat.Core;
using ActiveCombat.Movesets;

using BepInEx.Configuration;

using Xunit;

namespace ActiveCombat.Tests;

public class MovesetTests
{
    private readonly ConfigFile _config = TestEnvironment.NewConfig();

    public MovesetTests()
    {
        CombatConfig.Bind(_config);
    }

    private static MovesetEntry Lunge => new("knife_stab2")
    {
        Damage = 1.5f,
        Stamina = 0.8f,
        Stagger = 2f,
        Force = 3f,
        Range = 1.2f,
        Angle = 30f,
        Type = MovesetAttackType.Vertical,
        Windup = 1.1f,
        Speed = 1.3f,
    };

    [Fact]
    public void EveryPartOnKeepsTheWholeAttack()
    {
        Assert.Equivalent(Lunge, MovesetParts.Apply(Lunge), strict: true);
    }

    [Fact]
    public void APartSwitchedOffGoesBackToTheWeaponsOwn()
    {
        _config["Movesets", "Animations"].BoxedValue = false;
        _config["Movesets", "WeaponModifiers"].BoxedValue = false;

        MovesetEntry applied = MovesetParts.Apply(Lunge);

        Assert.Null(applied.Animation);
        Assert.Equal((1f, 1f, 1f, 0f), (applied.Stagger, applied.Force, applied.Range, applied.Angle));
        Assert.Equal(MovesetAttackType.Weapon, applied.Type);
        Assert.Equal((1.5f, 0.8f, 1.1f, 1.3f), (applied.Damage, applied.Stamina, applied.Windup, applied.Speed));
    }

    [Fact]
    public void WithEveryPartOffThereIsNoMovesetAttack()
    {
        foreach (string part in new[] { "Animations", "DamageAndStamina", "WeaponModifiers", "AnimationModifiers" })
        {
            _config["Movesets", part].BoxedValue = false;
        }

        Assert.Null(MovesetParts.Apply(Lunge));
        Assert.Null(MovesetParts.Apply(null));
    }

    [Fact]
    public void AnAreaAttackReachesFurtherThanTheSwingButStaysClose()
    {
        Attack swing = TestAttack.New(type: Attack.AttackType.Horizontal, rayWidth: 0.3f, range: 2.5f);
        Attack sledge = TestAttack.New(type: Attack.AttackType.Area, rayWidth: 4f, range: 2.5f);

        MovesetEntry.MakeArea(swing);
        MovesetEntry.MakeArea(sledge);

        Assert.Equal((Attack.AttackType.Area, 2.5f, 1.5f), (swing.m_attackType, swing.m_attackRayWidth, swing.m_attackRange));
        Assert.Equal((Attack.AttackType.Area, 4f, 2.5f), (sledge.m_attackType, sledge.m_attackRayWidth, sledge.m_attackRange));
    }

    [Fact]
    public void TheWeaponSettingMeansTheWeaponsOwnAttack()
    {
        ConfigFile config = TestEnvironment.NewConfig();
        MovesetSettings settings = new(config, "Moveset.Knives.Sprint", "Knives attack", Lunge);
        config["Moveset.Knives.Sprint", "Damage"].BoxedValue = 2f;

        // The settings change what they name; the rest keeps the values the attack was made with.
        Assert.Equal((2f, 0.8f, 2f), (settings.Entry().Damage, settings.Entry().Stamina, settings.Entry().Stagger));

        config["Moveset.Knives.Sprint", "Animation"].BoxedValue = " Weapon ";
        Assert.Null(settings.Entry());

        config["Moveset.Knives.Sprint", "Animation"].BoxedValue = "";
        Assert.Null(settings.Entry());
    }

    [Fact]
    public void EveryStartingMovesetUsesAnAnimationTheGameHas()
    {
        ConfigFile config = TestEnvironment.NewConfig();
        Movesets.Movesets.BindConfig(config);

        List<string> animations = [.. config.Where(entry => entry.Key.Key == "Animation").Select(entry => (string)entry.Value.BoxedValue)];

        Assert.Equal(48, animations.Count);
        Assert.Empty(animations.Except(MovesetAnimations.All));
    }
}
