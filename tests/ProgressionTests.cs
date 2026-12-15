using ActiveCombat.Core;
using ActiveCombat.Food;
using ActiveCombat.Magic;
using ActiveCombat.Progression;
using ActiveCombat.Regen;

using BepInEx.Configuration;

using UnityEngine;

using Xunit;

namespace ActiveCombat.Tests;

public class ProgressionTests
{
    private readonly ConfigFile _config = TestEnvironment.NewConfig();

    public ProgressionTests()
    {
        CombatConfig.Bind(_config);
    }

    [Theory]
    [InlineData(0f, 1.05f)]
    [InlineData(0.9f, 1.05f)]
    [InlineData(50f, 135.69f)]
    public void ACombatSkillLevelCostsWhatTheCurveSays(float level, float expected)
    {
        Assert.True(LevelCurve.TryGetRequirement(Skill(Skills.SkillType.Swords, level), out float requirement));
        Assert.Equal(expected, requirement, 0.01f);
    }

    [Fact]
    public void AnExponentOfOneAndAHalfAndAScaleOfAHalfIsVanilla()
    {
        _config["Skills", "LevelCurveExponent"].BoxedValue = 1.5f;
        _config["Skills", "LevelCurveScale"].BoxedValue = 0.5f;

        foreach (float level in new[] { 0f, 1f, 12.5f, 50f, 99f })
        {
            // What the game's own Skills.Skill.GetNextLevelRequirement works out.
            float vanilla = (Mathf.Pow(Mathf.Floor(level + 1f), 1.5f) * 0.5f) + 0.5f;
            Assert.True(LevelCurve.TryGetRequirement(Skill(Skills.SkillType.Swords, level), out float requirement));
            Assert.Equal(vanilla, requirement, 0.01f);
        }
    }

    [Fact]
    public void OtherSkillsKeepVanillasCurve()
    {
        Assert.False(LevelCurve.TryGetRequirement(Skill(Skills.SkillType.WoodCutting, 10f), out _));
        Assert.False(LevelCurve.TryGetRequirement(null, out _));

        CombatSkills.Add((Skills.SkillType)987654);
        Assert.True(CombatSkills.Contains((Skills.SkillType)987654));
    }

    [Theory]
    [InlineData(1f, 0.5f, 1.5f)]
    [InlineData(2f, 0.5f, 2.125f)]
    [InlineData(1.2f, 0.5f, 1.55f)]
    [InlineData(0.5f, 0.5f, 0.75f)]
    [InlineData(1f, 0f, 1f)]
    public void TheBiggerRegenBonusCountsInFullAndTheSmallerInPart(float effects, float skill, float expected)
    {
        Assert.Equal(expected, SkillRegen.Combine(effects, skill), 0.0001f);
    }

    [Fact]
    public void FoodRestoresStaminaInProportionToItsHealthRegen()
    {
        ItemDrop.ItemData.SharedData bread = new() { m_food = 23f, m_foodStamina = 70f, m_foodRegen = 2f };

        Assert.Equal(6.09f, FoodRegen.Stamina(bread), 0.01f);
        Assert.Equal(0f, FoodRegen.Eitr(bread));

        _config["Food", "StaminaRegen"].BoxedValue = 0f;
        Assert.Equal(0f, FoodRegen.Stamina(bread));
        Assert.Equal(0f, FoodRegen.Stamina(new ItemDrop.ItemData.SharedData { m_foodStamina = 70f, m_foodRegen = 2f }));
    }

    [Fact]
    public void ABloodMagicTooltipShowsTheScaledCost()
    {
        const string tooltip = "Staff\n$item_healthuse: <color=orange>40.0%</color>\n$item_healthuse: <color=orange>25</color>\nEnd";

        Assert.Equal(
            "Staff\n$item_healthuse: <color=orange>20.0%</color>\n$item_healthuse: <color=orange>12.5</color>\nEnd",
            BloodMagicCost.AdjustTooltip(tooltip));

        _config["Magic", "BloodMagicHealthMultiplier"].BoxedValue = 0f;
        Assert.Equal("Staff\nEnd", BloodMagicCost.AdjustTooltip(tooltip));
        Assert.Equal(0f, BloodMagicCost.Scale(40f));

        _config["Magic", "BloodMagicHealthMultiplier"].BoxedValue = 1f;
        Assert.Equal(tooltip, BloodMagicCost.AdjustTooltip(tooltip));
        Assert.Null(BloodMagicCost.AdjustTooltip(null));
    }

    private static Skills.Skill Skill(Skills.SkillType type, float level)
    {
        return new Skills.Skill(new Skills.SkillDef { m_skill = type }) { m_level = level };
    }
}
