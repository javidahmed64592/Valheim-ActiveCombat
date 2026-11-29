using System.Collections.Generic;

using ActiveCombat.Core;

using BepInEx.Configuration;

using UnityEngine;

namespace ActiveCombat.Movesets;

/// <summary>
/// <para>
/// Context attacks: what you were doing when you attacked picks a different attack from your weapon class's moveset.
/// Sprinting, rolling, jumping, plunging from a height and countering a perfect block each have their own. Each one is
/// the weapon's primary attack with another of the game's attack animations and its own damage, stamina and reach,
/// set per weapon class and context in the config (see <see cref="MovesetEntry"/>), so combinations can be tried in
/// game and reloaded without a rebuild.
/// </para>
/// <para>
/// Only the local player's primary attack changes; the secondary attack stays the weapon's own. Sprint and roll
/// attacks cost more stamina in heavy armour and less in light: see <see cref="CombatConfig.ArmourStaminaScale"/>.
/// </para>
/// </summary>
internal static class Movesets
{
    /// <summary>Without it, every attack is the weapon's own, as in vanilla.</summary>
    public const string Feature = "Movesets";

    private static readonly AttackContext[] Contexts =
        [AttackContext.Sprint, AttackContext.Roll, AttackContext.Jump, AttackContext.Plunge, AttackContext.Counter];

    /// <summary>
    /// The starting movesets, picked from how each animation plays in game: combo steps where they fit the motion
    /// (a stab for a running lunge, an overhead swing after a roll), and plunges that hold their pose until landing.
    /// Stamina is relative to the weapon's own primary attack.
    /// </summary>
    private static readonly Dictionary<WeaponClass, string[]> Defaults = new()
    {
        // Sprint, Roll, Jump, Plunge, Counter
        [WeaponClass.Fists] =
        [
            "anim=dual_knives_secondary; damage=1.5; stamina=1; stagger=2; force=2",
            "anim=unarmed_attack1; damage=1.3; stamina=0.8",
            "anim=unarmed_kick; damage=1.2; stamina=1; stagger=2",
            "anim=unarmed_kick; damage=2; stamina=1; stagger=3; force=3; hold",
            "anim=unarmed_attack1; damage=2; stamina=0.8; stagger=2",
        ],
        [WeaponClass.Knives] =
        [
            "anim=knife_stab2; damage=2; stamina=1; range=1.2",
            "anim=knife_stab2; damage=1.5; stamina=0.8",
            "anim=knife_secondary; damage=1.5; stamina=1",
            "anim=knife_secondary; damage=3; stamina=1.2; hold",
            "anim=knife_stab2; damage=3; stamina=1",
        ],
        [WeaponClass.DualKnives] =
        [
            "anim=dual_knives2; damage=1.5; stamina=1; range=1.2",
            "anim=dual_knives2; damage=1.5; stamina=0.8",
            "anim=dual_knives_secondary; damage=1.3; stamina=1.2",
            "anim=dual_knives_secondary; damage=2.5; stamina=1.4; hold",
            "anim=dual_knives2; damage=2.5; stamina=1",
        ],
        [WeaponClass.Swords] =
        [
            "anim=knife_stab2; damage=1.5; stamina=1.1; range=1.2",
            "anim=swing_longsword2; damage=1.5; stamina=1",
            "anim=swing_longsword2; damage=1.3; stamina=1.2; type=Vertical",
            "anim=swing_longsword2; damage=2; stamina=1.4; stagger=2; type=Area; hold",
            "anim=swing_longsword1; damage=2.5; stamina=1",
        ],
        [WeaponClass.Greatswords] =
        [
            "anim=greatsword1; damage=1.4; stamina=1.2; range=1.1",
            "anim=greatsword2; damage=1.3; stamina=1.2",
            "anim=greatsword2; damage=1.3; stamina=1.3; hold",
            "anim=greatsword2; damage=2; stamina=1.5; stagger=2; type=Area; hold",
            "anim=greatsword2; damage=2; stamina=1",
        ],
        [WeaponClass.Axes] =
        [
            "anim=swing_axe1; damage=1.4; stamina=1.1; range=1.1",
            "anim=swing_axe2; damage=1.4; stamina=1",
            "anim=axe_secondary; damage=1.3; stamina=1.2; type=Vertical",
            "anim=axe_secondary; damage=2; stamina=1.5; stagger=1.5; type=Vertical; hold",
            "anim=swing_axe2; damage=2; stamina=1",
        ],
        [WeaponClass.DualAxes] =
        [
            "anim=dualaxes_secondary; damage=1.3; stamina=1.2",
            "anim=dualaxes2; damage=1.4; stamina=1",
            "anim=swing_axe2; damage=1.3; stamina=1.2; type=Vertical",
            "anim=swing_axe2; damage=2; stamina=1.5; stagger=1.5; type=Area; hold",
            "anim=dualaxes3; damage=2; stamina=1",
        ],
        [WeaponClass.Battleaxes] =
        [
            "anim=battleaxe_secondary; damage=0.6; stamina=1.3; stagger=3; force=2; angle=30",
            "anim=battleaxe_attack2; damage=1.4; stamina=1.1",
            "anim=battleaxe_attack2; damage=1.2; stamina=1.3; hold",
            "anim=swing_sledge; damage=2; stamina=1.5; stagger=2; type=Area; hold",
            "anim=battleaxe_attack1; damage=1.8; stamina=1",
        ],
        [WeaponClass.Maces] =
        [
            "anim=swing_longsword2; damage=1.3; stamina=1.1",
            "anim=swing_longsword2; damage=1.3; stamina=1",
            "anim=swing_longsword2; damage=1.3; stamina=1.2; type=Vertical; hold",
            "anim=swing_sledge; damage=1.8; stamina=1.5; stagger=2; type=Area; hold",
            "anim=swing_longsword1; damage=2; stamina=1; stagger=2",
        ],
        [WeaponClass.Sledges] =
        [
            "anim=battleaxe_secondary; damage=0.5; stamina=1.3; stagger=3; force=2; angle=30",
            "anim=battleaxe_secondary; damage=0.6; stamina=1.2; stagger=3; force=2; angle=30",
            "anim=swing_sledge; damage=1.2; stamina=1.2; type=Area; hold",
            "anim=swing_sledge; damage=2.5; stamina=1.4; stagger=2; type=Area; hold",
            "anim=swing_sledge; damage=1.5; stamina=1; type=Area",
        ],
        [WeaponClass.Spears] =
        [
            "anim=spear_poke; damage=2; stamina=1.2; range=1.3",
            "anim=spear_poke; damage=1.4; stamina=0.9",
            "anim=spear_poke; damage=1.3; stamina=1",
            "anim=spear_poke; damage=2.5; stamina=1.3; hold",
            "anim=spear_poke; damage=2.5; stamina=1",
        ],
        [WeaponClass.Atgeirs] =
        [
            "anim=atgeir_attack1; damage=1.4; stamina=1.1; range=1.1",
            "anim=atgeir_attack1; damage=1.4; stamina=1",
            "anim=atgeir_attack2; damage=1.3; stamina=1.2",
            "anim=atgeir_attack2; damage=2; stamina=1.5; hold",
            "anim=atgeir_attack2; damage=2; stamina=1",
        ],
    };

    private static readonly Dictionary<(WeaponClass, AttackContext), ConfigEntry<string>> Entries = [];

    /// <summary>The attack the next <c>Attack.Clone()</c> in StartAttack should become, set by its prefix.</summary>
    private static MovesetEntry _pending;
    private static float _pendingDamage = 1f;
    private static float _pendingStamina = 1f;

    public static void BindConfig(ConfigFile config)
    {
        foreach (KeyValuePair<WeaponClass, string[]> moveset in Defaults)
        {
            for (int i = 0; i < Contexts.Length; i++)
            {
                AttackContext context = Contexts[i];
                Entries[(moveset.Key, context)] = config.Bind("Moveset." + moveset.Key, context.ToString(), moveset.Value[i],
                    new ConfigDescription($"The {moveset.Key} attack when {Describe(context)}: anim=<animation>; then optional "
                        + "damage, stamina, stagger, force and range multipliers, angle (degrees), type (Horizontal, Vertical "
                        + "or Area), speed (animation speed) and hold (in the air, holds the pose and hits on landing). "
                        + "'none' keeps the weapon's own attack. (Synced with server)",
                        null, new ConfigurationManagerAttributes { IsAdminOnly = true }));
            }
        }
    }

    private static string Describe(AttackContext context)
    {
        return context switch
        {
            AttackContext.Sprint => "sprinting",
            AttackContext.Roll => "rolling or just after a roll",
            AttackContext.Jump => "in the air",
            AttackContext.Plunge => "falling from a height (see Movesets.PlungeMinHeight)",
            _ => "just after a perfect block",
        };
    }

    /// <summary>
    /// Before <c>Humanoid.StartAttack</c>: for the local player's primary attack, works out the context and picks the
    /// moveset's attack, which the clone made in StartAttack becomes.
    /// </summary>
    public static void BeforeStartAttack(Humanoid humanoid, bool secondaryAttack)
    {
        _pending = null;
        if (secondaryAttack || humanoid is not Player player || player != Player.m_localPlayer || !CombatConfig.MovesetsEnabled.Value)
        {
            return;
        }

        WeaponClass weapon = WeaponClasses.Of(player.GetCurrentWeapon());
        AttackContext context = AttackContexts.Detect(player, out float fallen);
        if (weapon == WeaponClass.None || context == AttackContext.None
            || !Entries.TryGetValue((weapon, context), out ConfigEntry<string> setting))
        {
            return;
        }

        MovesetEntry entry = MovesetEntry.Parse(setting.Value, out string error);
        if (error != null)
        {
            ActiveCombatPlugin.Log.LogWarning($"Moveset.{weapon} {context}: {error} in \"{setting.Value}\"");
        }

        if (entry == null)
        {
            return;
        }

        _pending = entry;
        _pendingDamage = context == AttackContext.Plunge ? PlungeBonus(fallen) : 1f;
        _pendingStamina = context is AttackContext.Sprint or AttackContext.Roll ? ArmourStamina(player) : 1f;
        if (CombatConfig.ShowMovesetMessages.Value)
        {
            player.Message(MessageHud.MessageType.TopLeft, $"{weapon} {context}: {entry.Animation}");
        }
    }

    /// <summary>In place of <c>Attack.Clone()</c> in StartAttack: the clone, turned into the pending moveset attack.</summary>
    public static Attack Clone(Attack attack)
    {
        Attack clone = attack.Clone();
        if (_pending != null)
        {
            _pending.ApplyTo(clone, _pendingDamage, _pendingStamina);
            MovesetMotion.Started(clone, _pending);
        }

        return clone;
    }

    /// <summary>After StartAttack, so nothing else picks up the pending attack.</summary>
    public static void AfterStartAttack()
    {
        _pending = null;
    }

    /// <summary>
    /// Extra plunge damage for the height fallen: none at the minimum height, the full bonus 10 metres above it.
    /// </summary>
    private static float PlungeBonus(float fallen)
    {
        float extra = Mathf.Clamp01((fallen - CombatConfig.PlungeMinHeight.Value) / 10f);
        return 1f + (CombatConfig.PlungeHeightBonus.Value * extra);
    }

    /// <summary>
    /// The stamina factor for sprint and roll attacks from the armour worn (not the weapons in hand): heavy armour's
    /// movement penalty makes them cost more, and light armour's bonus less.
    /// </summary>
    private static float ArmourStamina(Player player)
    {
        float modifier = 0f;
        foreach (ItemDrop.ItemData item in new[] { player.m_chestItem, player.m_legItem, player.m_helmetItem, player.m_shoulderItem, player.m_utilityItem })
        {
            modifier += item?.m_shared.m_movementModifier ?? 0f;
        }

        return Mathf.Clamp(1f - (CombatConfig.ArmourStaminaScale.Value * modifier), 0.5f, 2f);
    }

    /// <summary>Every weapon class with a moveset, for the test kit.</summary>
    public static IEnumerable<WeaponClass> Classes => Defaults.Keys;
}
