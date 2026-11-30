using ActiveCombat.DualWield;

using BepInEx.Configuration;

namespace ActiveCombat.Movesets;

/// <summary>
/// The config fields for one moveset attack, in their own section such as <c>[Moveset.Swords.Sprint]</c>. An
/// Animation of <see cref="MovesetAnimations.Weapon"/> keeps the weapon's own attack; an animation that isn't in the
/// list (typed into the file) falls back to it too.
/// </summary>
internal sealed class MovesetSettings
{
    private readonly ConfigEntry<string> _animation;
    private readonly ConfigEntry<float> _damage;
    private readonly ConfigEntry<float> _stamina;
    private readonly ConfigEntry<float> _stagger;
    private readonly ConfigEntry<float> _force;
    private readonly ConfigEntry<float> _range;
    private readonly ConfigEntry<float> _angle;
    private readonly ConfigEntry<MovesetAttackType> _type;
    private readonly ConfigEntry<float> _windup;
    private readonly ConfigEntry<float> _speed;
    private readonly ConfigEntry<bool> _hold;
    private readonly ConfigEntry<StanceHands> _hands;

    /// <summary>
    /// Binds the attack's fields. With <paramref name="hands"/>, for a dual-wield stance, it also has a Hands field
    /// saying which weapon each hit uses.
    /// </summary>
    public MovesetSettings(ConfigFile config, string section, string attack, MovesetEntry defaults, StanceHands? hands = null)
    {
        int order = 100;
        ConfigDescription Describe(string text, AcceptableValueBase range = null)
        {
            return new ConfigDescription(text + " (Synced with server)", range,
                new ConfigurationManagerAttributes { IsAdminOnly = true, Order = order-- });
        }

        string[] animations = [MovesetAnimations.Weapon, .. MovesetAnimations.All];
        _animation = config.Bind(section, "Animation", defaults?.Animation ?? MovesetAnimations.Weapon,
            Describe($"The animation of the {attack}. Weapon plays the weapon's own attack instead, and the rest of this "
                + "section is ignored. Try them in game with activecombat_anim.", new AcceptableValueList<string>(animations)));
        if (hands.HasValue)
        {
            _hands = config.Bind(section, "Hands", hands.Value,
                Describe("Which weapon each hit uses: Right (main hand), Left (off-hand), Both (each weapon deals half the "
                    + "damage), or RightThenLeft and LeftThenRight for animations that hit twice."));
        }

        _damage = config.Bind(section, "Damage", defaults?.Damage ?? 1f,
            Describe("Damage, times the weapon's own primary attack.", new AcceptableValueRange<float>(0f, 5f)));
        _stamina = config.Bind(section, "Stamina", defaults?.Stamina ?? 1f,
            Describe("Stamina cost, times the weapon's own primary attack.", new AcceptableValueRange<float>(0f, 5f)));
        _stagger = config.Bind(section, "Stagger", defaults?.Stagger ?? 1f,
            Describe("Stagger, times the weapon's own primary attack.", new AcceptableValueRange<float>(0f, 5f)));
        _force = config.Bind(section, "Knockback", defaults?.Force ?? 1f,
            Describe("Knockback, times the weapon's own primary attack.", new AcceptableValueRange<float>(0f, 5f)));
        _range = config.Bind(section, "Reach", defaults?.Range ?? 1f,
            Describe("Reach, times the weapon's own primary attack.", new AcceptableValueRange<float>(0.5f, 3f)));
        _angle = config.Bind(section, "Arc", defaults?.Angle ?? 0f,
            Describe("The swing's arc in degrees; 360 hits all around. 0 keeps the weapon's own.", new AcceptableValueRange<float>(0f, 360f)));
        _type = config.Bind(section, "HitType", defaults?.Type ?? MovesetAttackType.Weapon,
            Describe("How it hits: Horizontal or Vertical swing, or Area (everything around the impact, like a sledge). "
                + "Weapon keeps the weapon's own."));
        _windup = config.Bind(section, "WindupSpeed", defaults?.Windup ?? 1f,
            Describe("How fast the wind-up plays, until the swing starts. Higher gets into the attack sooner.",
                new AcceptableValueRange<float>(0.25f, 4f)));
        _speed = config.Bind(section, "SwingSpeed", defaults?.Speed ?? 1f,
            Describe("How fast the swing and recovery play.", new AcceptableValueRange<float>(0.25f, 4f)));
        _hold = config.Bind(section, "HoldUntilLanding", defaults?.Hold ?? false,
            Describe("In the air, the attack holds the top of its wind-up as you fall and swings when you land."));
    }

    /// <summary>The attack as set now, or null for the weapon's own.</summary>
    /// <summary>Which weapon each hit uses, for a stance attack.</summary>
    public StanceHands Hands => _hands?.Value ?? StanceHands.Right;

    public MovesetEntry Entry()
    {
        string animation = _animation.Value?.Trim();
        return string.IsNullOrEmpty(animation) || animation == MovesetAnimations.Weapon
            ? null
            : new MovesetEntry(animation)
            {
                Damage = _damage.Value,
                Stamina = _stamina.Value,
                Stagger = _stagger.Value,
                Force = _force.Value,
                Range = _range.Value,
                Angle = _angle.Value,
                Type = _type.Value,
                Windup = _windup.Value,
                Speed = _speed.Value,
                Hold = _hold.Value,
            };
    }
}
