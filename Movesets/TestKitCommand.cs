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

    /// <summary>A second sword, axe, mace, knife and spear, for dual wielding every pair.</summary>
    private static readonly string[] OffHands = ["SwordBronze", "AxeBronze", "MaceBronze", "KnifeCopper", "SpearFlint"];

    public override string Name => "activecombat_testkit";

    public override string Help => "[quality 1-4] Gives one weapon of every ActiveCombat moveset class (including those other mods add), a buckler, a round shield, and a second sword, axe, mace, knife and spear for dual wielding (and a second of each added class that can be dual wielded).";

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

        foreach (string offHand in OffHands)
        {
            yield return offHand;
        }

        foreach (string prefab in Movesets.AddedTestKit())
        {
            yield return prefab;
        }
    }
}

/// <summary>Reloads ActiveCombat's config file, so moveset changes made in it apply without restarting.</summary>
internal sealed class ReloadConfigCommand(BepInEx.Configuration.ConfigFile config) : ConsoleCommand
{
    public override string Name => "activecombat_reload";

    public override string Help => "Reloads ActiveCombat's config file, and those of mods that add weapon classes to it. On a server, synced settings still use the server's values.";

    public override void Run(string[] args)
    {
        config.Reload();
        foreach (BepInEx.Configuration.ConfigFile added in Movesets.AddedConfigs)
        {
            if (added != config)
            {
                added.Reload();
            }
        }

        Console.instance.Print("ActiveCombat config reloaded.");
    }
}

/// <summary>
/// Testing aid: plays any player attack animation with whatever you're holding, without attacking, so animations can
/// be browsed for a moveset before writing its entry. Needs devcommands.
/// </summary>
internal sealed class PlayAnimationCommand : ConsoleCommand
{

    public override string Name => "activecombat_anim";

    public override string Help => "<animation> Plays a player attack animation, for picking moveset entries. Without one, lists them.";

    public override bool IsCheat => true;

    public override List<string> CommandOptionList()
    {
        return [.. MovesetAnimations.All];
    }

    public override void Run(string[] args)
    {
        Player player = Player.m_localPlayer;
        if (args.Length == 0 || player == null)
        {
            Console.instance.Print("Animations: " + string.Join(", ", MovesetAnimations.All));
            return;
        }

        player.m_zanim.SetTrigger(args[0]);
        Console.instance.Print($"Playing {args[0]}.");
    }
}
