[![CI](https://img.shields.io/github/actions/workflow/status/javidahmed64592/valheim-activecombat/ci.yml?branch=main&style=flat-square&label=CI&logo=github)](https://github.com/javidahmed64592/valheim-activecombat/actions/workflows/ci.yml)
[![Package](https://img.shields.io/github/actions/workflow/status/javidahmed64592/valheim-activecombat/package.yml?branch=main&style=flat-square&label=Package&logo=github)](https://github.com/javidahmed64592/valheim-activecombat/actions/workflows/package.yml)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](https://opensource.org/licenses/MIT)

# ActiveCombat

More active combat that stays just as dangerous: attacks that change with how you move, dual wielding with power stances, stamina that keeps flowing, and skills that grow the harder you fight.

Vanilla combat often means waiting: for stamina, for an animation to end, for a weapon to come out. ActiveCombat cuts the waiting so you can keep moving and keep fighting, without making the game easier. Enemies hit just as hard, attacks on the move trade power for speed, and heavy gear costs you stamina.

## Dual Wielding

![Dual wielding](https://github.com/javidahmed64592/Valheim-ActiveCombat/raw/main/images/dual_wield.png)

Hold **Ctrl** while equipping a one-handed sword, axe, mace, knife or spear to put it in your left hand. You fight in a power stance picked from what's in your hands:

| Stance | Weapons | Left click | Middle click |
| ------ | ------- | ---------- | ------------ |
| Twin blades | A knife in your main hand | Quick stabs with each blade | Leap with both blades |
| Twin chops | Axes and maces | Alternating chops ending in double hits | Cleave with both |
| Sword pair | A sword with a sword, axe or mace | Sword swings woven with off-hand cuts | Cleave with both |
| Main-gauche | A sword, axe or mace with an off-hand knife | Your main weapon's combo with an off-hand slice | Leap with both blades |
| Spear pair | Two spears | Alternating pokes from each hand | Throw your main spear |
| Spear and blade | A spear with an off-hand sword, axe, mace or knife | Pokes woven with the off-hand weapon's own strike | Throw your spear |
| Blade and spear | A sword, axe, mace or knife with an off-hand spear | Your main weapon's combo with an off-hand poke | Your main weapon's own |
| Off-hand knife, sword, axe, mace or spear | An empty main hand and an off-hand weapon | The weapon's own combo, swung from the left hand | Kick |

| Twin blades | Twin chops | Sword pair | Main-gauche |
| :---: | :---: | :---: | :---: |
| ![Twin blades](https://github.com/javidahmed64592/Valheim-ActiveCombat/raw/main/images/stance_twin_blades.png) | ![Twin chops](https://github.com/javidahmed64592/Valheim-ActiveCombat/raw/main/images/stance_twin_chops.png) | ![Sword pair](https://github.com/javidahmed64592/Valheim-ActiveCombat/raw/main/images/stance_sword_pair.png) | ![Main-gauche](https://github.com/javidahmed64592/Valheim-ActiveCombat/raw/main/images/stance_main_gauche.png) |

- Each hit uses the weapon that strikes it, for its damage, effects, skill experience and durability.
- The game has no left-handed swings or pokes, so off-hand strikes that need one play the right-hand animation mirrored (each stance attack's `Mirror` setting). Other players see it too.
- No shield means no shield: your off-hand weapon blocks and parries, with its own weaker block.
- Each stance has its own sprint, roll, jump and counter attacks (see Movesets).
- Your off-hand weapon stays put when you change your main weapon, sheathe or log out. Sheathed, the pair crosses on your back.
- Unequip your main weapon to fight with your off-hand weapon alone, or Ctrl-equip a weapon with your hands empty or holding something it can't pair with (that comes off, as it does for a shield).

## Movesets

What you're doing when you attack changes the attack. Every weapon class, from fists to atgeirs, has its own:

| When you attack | You get |
| --------------- | ------- |
| Sprinting | A lunge to close the gap. |
| Out of a roll | A quick strike that carries the roll's momentum. |
| In the air | A jumping swing that reaches its peak quickly, however slow the animation. From 3.5 metres or more above the ground it's a plunge: the swing holds at its peak as you fall and lands with you, harder the higher you start, hitting everything where you land. |
| Just after a perfect block | A counter at 1.75 times the damage. |

Attacks on the move are quick but no stronger than a plain swing, so standing your ground still hits hardest: combo finishers do double damage and counters reward a good block. Sprint and roll attacks cost more stamina in heavy armour and less in light.

Your swings hit when your weapon reaches the target. The game hits at a fixed moment of each animation, often before the blade gets there; ActiveCombat waits for the blade to touch a creature or surface, and a swing that touches nothing still hits as it ends, with the game's reach. Every creature the blade passes through during the swing is hit once, so a wide sweep catches enemies at both ends of its arc. `[Hits] WeaponContact` turns it off.

`[Movesets] Enabled` turns movesets off. Four switches next to it choose which parts apply, so you can keep one and leave the rest as the weapon's own: `Animations`, `DamageAndStamina`, `WeaponModifiers` (stagger, knockback, reach, arc and hit type) and `AnimationModifiers` (wind-up and swing speed, a plunge holding until landing).

## Weight Classes

Weapons and shields slow you by their weight: knives none, one-handed weapons 5%, greatswords 10%, battleaxes and sledges 15%, bucklers 2%. A second weapon in your off-hand adds its own. Two-handed weapons from other mods keep their own penalty unless they're one of these classes.

## Flow

- Running, jumping and rolling don't cancel equipping or reloading, and gear goes on and comes off instantly.
- You can attack out of a roll's recovery, sooner the better your Dodge skill.
- A roll pressed right after an attack waits for it instead of being cut short and losing its invulnerability.
- Sheathing and drawing don't slow you to a walk.
- Stamina comes back sooner, keeps regenerating during attacks and dodges as your skill grows, and regenerates faster with your movement skills.
- Eating fills your bars straight away, and food restores stamina and eitr as well as health.
- Adrenaline builds three times as fast and drains slower.
- Crossbows load in half the time without using stamina.
- You slide past creatures in your way instead of sticking to them.

## Magic

- Blood magic costs half as much health.
- **Mana shield:** while you have eitr, a quarter of the damage you take is paid from eitr instead of health.

## Skills

The combat skills level faster the harder you fight, while staying close to vanilla early on.

- Experience follows the damage you really do, with bonuses for stars, bosses and hitting several enemies at once.
- Dodging in a fight teaches far more than vanilla's tiny amount.
- Dying costs part of your progress towards the next level, never a whole level.

## Falling

Short falls hurt less, and jumping off a ledge no longer counts your jump's height. Falls of 20 metres or more still do full damage.

## Configuration

Settings are in `BepInEx/config/javidahmed64592.activecombat.cfg`, and every change above can be tuned or turned off.
Settings marked "(Synced with server)" use the server's values when the server has the mod installed.
Changes saved to the file apply straight away, in game or on a server; a server sends its synced settings to every player.
Each moveset and stance attack has its own section, such as `[Moveset.Swords.Sprint]` or `[Stance.TwinBlades.Step1]`, with its animation, damage and stamina.

Console commands for trying them out (devcommands): `activecombat_testkit` gives a weapon of each class plus a second set for dual wielding and `activecombat_anim <animation>` plays any attack animation.

## Compatibility

- Other mods that change the left hand, equip or reload times, food, stamina, eitr, adrenaline, magic costs, fall damage, damage taken or skill experience may conflict with this mod.
- [SkillTracker](https://thunderstore.io/c/valheim/p/Aestelwen/SkillTracker/) shows the experience each hit, block and dodge gives.
- Weapons from other mods get a moveset when they're like a game weapon (the same skill and attack), and otherwise attack as their mod made them. Mods can add their own weapon classes, animations and skills through `ActiveCombatApi`; its comments say how.
- Ctrl is also crouch, so swapping weapons on the hotbar while crouching puts one-handed weapons in your off-hand. The key can be changed with `OffHandKey`.
- If a game update breaks part of the mod, that part turns off on its own and the log says which; the rest keeps working.
- This mod has not been tested with a gamepad, only with keyboard and mouse.

## Uninstalling

Nothing is saved to your world or character, so the mod can be removed at any time. Off-hand weapons become ordinary one-handed weapons again, and your skill levels stay.

## License

This project is licensed under the MIT License - see the [LICENSE](https://github.com/javidahmed64592/Valheim-ActiveCombat/blob/main/LICENSE) file for details.
