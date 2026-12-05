using ActiveCombat.DualWield;

using BepInEx.Configuration;

namespace ActiveCombat.Movesets;

/// <summary>
/// <para>
/// The config fields for one moveset attack, in their own section such as <c>[Moveset.Swords.Sprint]</c>: its
/// animation, damage and stamina, and for a stance which hand each hit uses. An Animation of
/// <see cref="MovesetAnimations.Weapon"/> keeps the weapon's own attack; one the game doesn't have falls back to it
/// too, with a warning in the log.
/// </para>
/// <para>
/// The rest of the attack (stagger, knockback, reach, arc, hit type and speeds) keeps the values it was made with,
/// tuned in game, so the file stays short. The [Movesets] switches turn each part on or off.
/// </para>
/// </summary>
internal sealed class MovesetSettings
{
    private readonly MovesetEntry _defaults;
    private readonly ConfigEntry<string> _animation;
    private readonly ConfigEntry<float> _damage;
    private readonly ConfigEntry<float> _stamina;
    private readonly ConfigEntry<StanceHands> _hands;
    private readonly ConfigEntry<bool> _mirror;

    /// <summary>
    /// Binds the attack's fields. With <paramref name="hands"/>, for a dual-wield stance, it also has a Hands field
    /// saying which weapon each hit uses, and a Mirror field.
    /// </summary>
    public MovesetSettings(ConfigFile config, string section, string attack, MovesetEntry defaults, StanceHands? hands = null)
    {
        _defaults = defaults;
        int order = 100;
        ConfigDescription Describe(string text, AcceptableValueBase range = null)
        {
            return new ConfigDescription(text + " (Synced with server)", range,
                new ConfigurationManagerAttributes { IsAdminOnly = true, Order = order-- });
        }

        _animation = config.Bind(section, "Animation", defaults?.Animation ?? MovesetAnimations.Weapon,
            Describe($"The animation of the {attack}; activecombat_anim lists them. Weapon plays the weapon's own attack "
                + "instead, and the rest of this section is ignored."
                + (hands.HasValue
                    ? " WeaponStep1 to 3 play the main-hand weapon's own combo steps (the off-hand weapon's in an off-hand "
                        + "stance), OffHandStep1 to 3 the off-hand weapon's."
                    : "")));
        if (hands.HasValue)
        {
            _hands = config.Bind(section, "Hands", hands.Value,
                Describe("Which weapon each hit uses: Right (main hand), Left (off-hand), Both (each weapon deals half the "
                    + "damage), or RightThenLeft and LeftThenRight for animations that hit twice."));
            _mirror = config.Bind(section, "Mirror", defaults?.Mirror ?? false,
                Describe("Plays the animation mirrored, left to right, so a right-hand swing comes from the left hand."));
        }

        _damage = config.Bind(section, "Damage", defaults?.Damage ?? 1f,
            Describe("Damage, times the weapon's own primary attack.", new AcceptableValueRange<float>(0f, 5f)));
        _stamina = config.Bind(section, "Stamina", defaults?.Stamina ?? 1f,
            Describe("Stamina cost, times the weapon's own primary attack.", new AcceptableValueRange<float>(0f, 5f)));
    }

    /// <summary>Which weapon each hit uses, for a stance attack.</summary>
    public StanceHands Hands => _hands?.Value ?? StanceHands.Right;

    /// <summary>The attack as set now, or null for the weapon's own.</summary>
    public MovesetEntry Entry()
    {
        string animation = _animation.Value?.Trim();
        return string.IsNullOrEmpty(animation) || animation == MovesetAnimations.Weapon
            ? null
            : new MovesetEntry(animation)
            {
                Damage = _damage.Value,
                Stamina = _stamina.Value,
                Stagger = _defaults?.Stagger ?? 1f,
                Force = _defaults?.Force ?? 1f,
                Range = _defaults?.Range ?? 1f,
                Angle = _defaults?.Angle ?? 0f,
                Type = _defaults?.Type ?? MovesetAttackType.Weapon,
                Windup = _defaults?.Windup ?? 1f,
                Speed = _defaults?.Speed ?? 1f,
                Mirror = _mirror?.Value ?? false,
            };
    }
}
