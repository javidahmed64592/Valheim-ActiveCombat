using System.Collections.Generic;
using System.Globalization;

using Jotunn.Entities;

namespace ActiveCombat.Movesets;

/// <summary>
/// Testing aid: puts one weapon of every moveset class in your inventory, plus a buckler and a round shield for
/// counters, so every context attack can be tried. Needs devcommands.
/// </summary>
internal sealed class TestKitCommand : ConsoleCommand
{
    /// <summary>One weapon per class, at the Iron or Black Forest tier where there is one.</summary>
    private static readonly (WeaponClass Class, string Prefab)[] Kit =
    [
        (WeaponClass.Fists, "FistFenrirClaw"),
        (WeaponClass.Knives, "KnifeSilver"),
        (WeaponClass.DualKnives, "KnifeSkollAndHati"),
        (WeaponClass.Swords, "SwordIron"),
        (WeaponClass.Greatswords, "THSwordKrom"),
        (WeaponClass.Axes, "AxeIron"),
        (WeaponClass.DualAxes, "AxeBerzerkr"),
        (WeaponClass.Battleaxes, "Battleaxe"),
        (WeaponClass.Maces, "MaceIron"),
        (WeaponClass.Sledges, "SledgeIron"),
        (WeaponClass.Spears, "SpearBronze"),
        (WeaponClass.Atgeirs, "AtgeirIron"),
    ];

    private static readonly string[] Shields = ["ShieldBronzeBuckler", "ShieldBanded"];

    public override string Name => "activecombat_testkit";

    public override string Help => "[quality 1-4] Gives one weapon of every ActiveCombat moveset class, a buckler and a round shield.";

    public override bool IsCheat => true;

    public override void Run(string[] args)
    {
        Player player = Player.m_localPlayer;
        if (player == null)
        {
            return;
        }

        int quality = args.Length > 0 && int.TryParse(args[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out int q) ? q : 1;
        quality = UnityEngine.Mathf.Clamp(quality, 1, 4);
        Inventory inventory = player.GetInventory();
        List<string> missing = [];
        int added = 0;
        foreach (string prefab in Prefabs())
        {
            if (inventory.AddItem(prefab, 1, quality, 0, player.GetPlayerID(), player.GetPlayerName(), cheated: true) != null)
            {
                added++;
            }
            else
            {
                missing.Add(prefab);
            }
        }

        string text = $"ActiveCombat test kit: added {added} items at quality {quality}.";
        if (missing.Count > 0)
        {
            text += " Not added (inventory full or item missing): " + string.Join(", ", missing);
        }

        Console.instance.Print(text);
    }

    private static IEnumerable<string> Prefabs()
    {
        foreach ((WeaponClass _, string prefab) in Kit)
        {
            yield return prefab;
        }

        foreach (string shield in Shields)
        {
            yield return shield;
        }
    }
}

/// <summary>Reloads ActiveCombat's config file, so moveset changes made in it apply without restarting.</summary>
internal sealed class ReloadConfigCommand(BepInEx.Configuration.ConfigFile config) : ConsoleCommand
{
    public override string Name => "activecombat_reload";

    public override string Help => "Reloads ActiveCombat's config file. On a server, synced settings still use the server's values.";

    public override void Run(string[] args)
    {
        config.Reload();
        Console.instance.Print("ActiveCombat config reloaded.");
    }
}

/// <summary>
/// Testing aid: plays any player attack animation with whatever you're holding, without attacking, so animations can
/// be browsed for a moveset before writing its entry. Needs devcommands.
/// </summary>
internal sealed class PlayAnimationCommand : ConsoleCommand
{
    /// <summary>Every melee attack animation in the player's animator, combo steps included.</summary>
    private static readonly List<string> Animations =
    [
        "unarmed_attack0", "unarmed_attack1", "unarmed_kick",
        "knife_stab0", "knife_stab1", "knife_stab2", "knife_secondary",
        "dual_knives0", "dual_knives1", "dual_knives2", "dual_knives_secondary",
        "swing_longsword0", "swing_longsword1", "swing_longsword2", "sword_secondary",
        "greatsword0", "greatsword1", "greatsword2", "greatsword_secondary",
        "swing_axe0", "swing_axe1", "swing_axe2", "axe_secondary",
        "dualaxes0", "dualaxes1", "dualaxes2", "dualaxes3", "dualaxes_secondary",
        "battleaxe_attack0", "battleaxe_attack1", "battleaxe_attack2", "battleaxe_secondary",
        "mace_secondary", "swing_sledge",
        "spear_poke", "spear_throw",
        "atgeir_attack0", "atgeir_attack1", "atgeir_attack2", "atgeir_secondary",
        "swing_pickaxe", "scything", "shovel_secondary",
    ];

    public override string Name => "activecombat_anim";

    public override string Help => "<animation> Plays a player attack animation, for picking moveset entries. Without one, lists them.";

    public override bool IsCheat => true;

    public override List<string> CommandOptionList()
    {
        return Animations;
    }

    public override void Run(string[] args)
    {
        Player player = Player.m_localPlayer;
        if (args.Length == 0 || player == null)
        {
            Console.instance.Print("Animations: " + string.Join(", ", Animations));
            return;
        }

        player.m_zanim.SetTrigger(args[0]);
        Console.instance.Print($"Playing {args[0]}.");
    }
}
