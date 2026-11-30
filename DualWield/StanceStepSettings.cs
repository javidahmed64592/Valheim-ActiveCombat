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
/// steps, so one stance works for whichever weapon leads it.
/// </summary>
internal sealed class StanceStepSettings
{
    public const string None = "None";
    private const string WeaponStep = "WeaponStep";

    private readonly ConfigEntry<string> _animation;
    private readonly ConfigEntry<StanceHands> _hands;
    private readonly ConfigEntry<float> _damage;
    private readonly ConfigEntry<float> _stamina;
    private readonly ConfigEntry<float> _stagger;
    private readonly ConfigEntry<float> _windup;
    private readonly ConfigEntry<float> _speed;

    public StanceStepSettings(ConfigFile config, string section, string attack, string animation, StanceHands hands,
        float damage, float stamina)
    {
        int order = 100;
        ConfigDescription Describe(string text, AcceptableValueBase range = null)
        {
            return new ConfigDescription(text + " (Synced with server)", range,
                new ConfigurationManagerAttributes { IsAdminOnly = true, Order = order-- });
        }

        string[] animations = [None, WeaponStep + "1", WeaponStep + "2", WeaponStep + "3", .. MovesetAnimations.All];
        _animation = config.Bind(section, "Animation", animation,
            Describe($"The animation of the {attack}. None ends the combo here (for a heavy, the weapon's own secondary "
                + "attack plays). WeaponStep1 to 3 play the main-hand weapon's own combo steps.",
                new AcceptableValueList<string>(animations)));
        _hands = config.Bind(section, "Hands", hands,
            Describe("Which weapon each hit uses: Right (main hand), Left (off-hand), Both (each weapon deals half the "
                + "damage), or RightThenLeft and LeftThenRight for animations that hit twice."));
        _damage = config.Bind(section, "Damage", damage,
            Describe("Damage, times the hitting weapon's own primary attack.", new AcceptableValueRange<float>(0f, 5f)));
        _stamina = config.Bind(section, "Stamina", stamina,
            Describe("Stamina cost, times the main-hand weapon's own primary attack.", new AcceptableValueRange<float>(0f, 5f)));
        _stagger = config.Bind(section, "Stagger", 1f,
            Describe("Stagger, times the weapon's own primary attack.", new AcceptableValueRange<float>(0f, 5f)));
        _windup = config.Bind(section, "WindupSpeed", 1f,
            Describe("How fast the wind-up plays, until the swing starts.", new AcceptableValueRange<float>(0.25f, 4f)));
        _speed = config.Bind(section, "SwingSpeed", 1f,
            Describe("How fast the swing and recovery play.", new AcceptableValueRange<float>(0.25f, 4f)));
    }

    /// <summary>The step as set now, with WeaponStep resolved for the main-hand weapon; null for None.</summary>
    public StanceStep Step(ItemDrop.ItemData mainHand)
    {
        string animation = Resolve(_animation.Value?.Trim(), mainHand);
        return string.IsNullOrEmpty(animation)
            ? null
            : new StanceStep(new MovesetEntry(animation)
            {
                Damage = _damage.Value,
                Stamina = _stamina.Value,
                Stagger = _stagger.Value,
                Windup = _windup.Value,
                Speed = _speed.Value,
            }, _hands.Value);
    }

    private static string Resolve(string animation, ItemDrop.ItemData mainHand)
    {
        if (string.IsNullOrEmpty(animation) || animation == None)
        {
            return null;
        }

        if (!animation.StartsWith(WeaponStep, System.StringComparison.Ordinal) || mainHand == null)
        {
            return animation;
        }

        Attack own = mainHand.m_shared.m_attack;
        int step = int.Parse(animation.Substring(WeaponStep.Length), System.Globalization.CultureInfo.InvariantCulture) - 1;
        return own.m_attackChainLevels > 1
            ? own.m_attackAnimation + System.Math.Min(step, own.m_attackChainLevels - 1)
            : own.m_attackAnimation;
    }
}
