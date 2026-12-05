using ActiveCombat.Movesets;

using BepInEx.Configuration;

namespace ActiveCombat.DualWield;

/// <summary>One step of a stance's combo, or its heavy attack, as set in the config.</summary>
internal sealed class StanceStep(MovesetEntry entry, StanceHands hands)
{
    public readonly MovesetEntry Entry = entry;
    public readonly StanceHands Hands = hands;
}

/// <summary>
/// The config fields for one stance attack, in their own section such as <c>[Stance.TwinBlades.Step1]</c>. A combo
/// ends at the first step whose Animation is None. WeaponStep1 to WeaponStep3 play the main-hand weapon's own combo
/// steps (the off-hand weapon's in an off-hand stance), so one stance works for whichever weapon leads it, and
/// OffHandStep1 to OffHandStep3 the off-hand weapon's.
/// </summary>
internal sealed class StanceStepSettings
{
    public const string None = "None";
    private const string WeaponStep = "WeaponStep";
    private const string OffHandStep = "OffHandStep";

    private readonly ConfigEntry<string> _animation;
    private readonly ConfigEntry<StanceHands> _hands;
    private readonly ConfigEntry<float> _damage;
    private readonly ConfigEntry<float> _stamina;
    private readonly ConfigEntry<bool> _mirror;

    public StanceStepSettings(ConfigFile config, string section, string attack, string animation, StanceHands hands,
        float damage, float stamina, bool mirror)
    {
        int order = 100;
        ConfigDescription Describe(string text, AcceptableValueBase range = null)
        {
            return new ConfigDescription(text + " (Synced with server)", range,
                new ConfigurationManagerAttributes { IsAdminOnly = true, Order = order-- });
        }

        _animation = config.Bind(section, "Animation", animation,
            Describe($"The animation of the {attack}; activecombat_anim lists them. None ends the combo here (for a heavy, "
                + "the weapon's own secondary attack plays). WeaponStep1 to 3 play the main-hand weapon's own combo steps (the off-hand weapon's in an off-hand stance), "
                + "OffHandStep1 to 3 the off-hand weapon's."));
        _hands = config.Bind(section, "Hands", hands,
            Describe("Which weapon each hit uses: Right (main hand), Left (off-hand), Both (each weapon deals half the "
                + "damage), or RightThenLeft and LeftThenRight for animations that hit twice."));
        _damage = config.Bind(section, "Damage", damage,
            Describe("Damage, times the hitting weapon's own primary attack.", new AcceptableValueRange<float>(0f, 5f)));
        _stamina = config.Bind(section, "Stamina", stamina,
            Describe("Stamina cost, times the primary attack of the weapon that swings (the off-hand weapon's when Hands is Left or in an off-hand stance, else the main-hand weapon's).", new AcceptableValueRange<float>(0f, 5f)));
        _mirror = config.Bind(section, "Mirror", mirror,
            Describe("Plays the animation mirrored, left to right, so a right-hand swing comes from the left hand."));
    }

    /// <summary>
    /// The step as set now, with WeaponStep resolved for the weapon leading the combo and OffHandStep for the off-hand
    /// weapon; null for None.
    /// </summary>
    public StanceStep Step(ItemDrop.ItemData lead, ItemDrop.ItemData offHand)
    {
        string animation = Resolve(_animation.Value?.Trim(), lead, offHand);
        return string.IsNullOrEmpty(animation)
            ? null
            : new StanceStep(new MovesetEntry(animation)
            {
                Damage = _damage.Value,
                Stamina = _stamina.Value,
                Mirror = _mirror.Value,
            }, _hands.Value);
    }

    /// <summary>
    /// An animation with WeaponStep resolved for the weapon leading the attack and OffHandStep for the off-hand weapon:
    /// that step of the weapon's own combo, its last step for a later one, or its only attack for a weapon without a
    /// combo (a spear's poke). Null for None.
    /// </summary>
    internal static string Resolve(string animation, ItemDrop.ItemData lead, ItemDrop.ItemData offHand)
    {
        if (string.IsNullOrEmpty(animation) || animation == None)
        {
            return null;
        }

        string token = null;
        if (animation.StartsWith(WeaponStep, System.StringComparison.Ordinal))
        {
            token = WeaponStep;
        }
        else if (animation.StartsWith(OffHandStep, System.StringComparison.Ordinal))
        {
            token = OffHandStep;
        }

        ItemDrop.ItemData weapon = token == WeaponStep ? lead : offHand;
        if (token == null || weapon == null
            || !int.TryParse(animation.Substring(token.Length), System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out int number))
        {
            return animation;
        }

        Attack own = weapon.m_shared.m_attack;
        int step = System.Math.Max(0, number - 1);
        return own.m_attackChainLevels > 1
            ? own.m_attackAnimation + System.Math.Min(step, own.m_attackChainLevels - 1)
            : own.m_attackAnimation;
    }
}
