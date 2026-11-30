[![CI](https://img.shields.io/github/actions/workflow/status/javidahmed64592/valheim-activecombat/ci.yml?branch=main&style=flat-square&label=CI&logo=github)](https://github.com/javidahmed64592/valheim-activecombat/actions/workflows/ci.yml)
[![Package](https://img.shields.io/github/actions/workflow/status/javidahmed64592/valheim-activecombat/package.yml?branch=main&style=flat-square&label=Package&logo=github)](https://github.com/javidahmed64592/valheim-activecombat/actions/workflows/package.yml)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](https://opensource.org/licenses/MIT)

# ActiveCombat

Smoother, more active combat: attacks that change with how you move, dual wielding, stamina that keeps flowing, and skills that grow faster the harder you fight.

Combat stays just as dangerous, but you spend less time waiting on your stamina bar and more time fighting.

## Actions and Weapons

- Running, jumping and dodging no longer cancel equipping or reloading, so you can load a crossbow on the run.
- You can attack out of a roll without waiting for its recovery to finish. At Dodge skill 0 you can attack 0.2 seconds after the tumble ends; the wait shrinks with your skill, and at 100 you can attack as soon as you're back on your feet.
- A roll pressed just after an attack waits for that attack instead of being cut short by it, which vanilla allows with fast weapons.
- Armour and weapons go on and come off instantly.
- Sheathing or drawing your weapons no longer slows you to a walk: you can run and attack straight away.
- Sheathed weapons stay equipped when you log out, and come back in your hands. Vanilla unequips them, including when it sheathes them for you at a crafting station.
- Crossbows, the grappling hook and Dundr load in half the time, on top of the vanilla skill bonus.
- Loading a crossbow no longer uses stamina, so stamina keeps regenerating while you load.

## Movement

- You slide along creatures and other players you run into instead of sticking to them, so one slightly in your way can no longer hold you in place on a slope.
- **Weight classes:** weapons and shields slow you by their weight: knives and fists not at all, other one-handed weapons, bows, staffs, atgeirs and dual axes 5%, greatswords 10%, battleaxes and sledges 15% (Deep North ones included), bucklers 2%. Vanilla gives greatswords 5%, Deep North battleaxes and sledges 20%, and bucklers 5%.

## Movesets

What you're doing when you attack picks a different attack from your weapon's moveset:

| Context | When |
| ------- | ---- |
| Sprint  | Attacking while sprinting. |
| Roll    | Attacking out of a roll, or within 0.4 seconds of one. |
| Jump    | Attacking in the air. It holds the top of its swing until you land. From 2.5 metres or more it's a plunge: 1.3 times the damage, more the further you fall, hitting everything around where you land. |
| Counter | Attacking on the ground within a second of a perfect block. |

Each weapon class (fists, knives, dual knives, swords, greatswords, axes, dual axes, battleaxes, maces, sledges, spears and atgeirs) has its own attack for each context, made from the game's attack animations. A knife or sword lunges with a quick stab when you sprint, a battleaxe follows a roll with its overhead finisher, and an atgeir counters with its final thrust. Agile attacks are quick but no stronger than a plain swing, so standing your ground hits harder: a combo's finisher still does double, and a counter after a perfect block does 1.75 times. Sprint and roll attacks cost more stamina in heavy armour and less in light armour. Your secondary attack is always the weapon's own.

Every moveset attack has its own section in the config, such as `[Moveset.Swords.Sprint]`, with one setting for each part of it:

- `Animation` is any player attack animation, combo steps included (`swing_longsword2` is a sword combo's third swing). `Weapon` plays the weapon's own attack.
- `Damage`, `Stamina`, `Stagger`, `Knockback` and `Reach` multiply the weapon's own primary attack.
- `Arc` sets the swing's arc in degrees, and `HitType` is `Horizontal`, `Vertical` or `Area`.
- `WindupSpeed` and `SwingSpeed` play the wind-up and the swing faster or slower, so an attack can start quickly without a rushed swing.
- Plunges are set under `[Movesets]`: `PlungeDamage`, `PlungeHeightBonus`, `PlungeHitsArea` and `AreaRadius`, the radius of area attacks for weapons that aren't sledges.
- `HoldUntilLanding` makes an attack in the air hold the top of its wind-up until you land.

Console commands for trying them out: `activecombat_anim <animation>` plays any attack animation with what you're holding (with none, it lists them), `activecombat_testkit` (devcommands) gives one weapon of each class, and `activecombat_reload` loads config changes without restarting.

## Dual Wielding

Hold Ctrl while equipping a one-handed sword, axe, mace or knife to put it in your left hand, next to the one in your right. The off-hand weapon blocks and parries in place of a shield, and you stand and move in a dual-weapon pose. Changing your main weapon keeps it, and it stays in your left hand when you draw it again or load your character. Sheathed, it crosses the main weapon on your back, or hangs on your hip if it's a knife. Spears stay main-hand only. The key is `OffHandKey` under `[Dual Wield]`. Ctrl is also crouch, so switching weapons on the hotbar while crouching puts a one-handed weapon in your left hand; equip it again without crouching to move it back.

With a weapon in each hand you fight in a power stance, picked from the pair:

| Stance | Weapons | Combo (left click) | Heavy (middle click) |
| ------ | ------- | ------------------ | -------------------- |
| Twin blades | A knife in your main hand | Right stab, left stab, both-blade finisher | Leap with both blades |
| Twin chops | Axes and maces | Four alternating chops, the last two hitting twice | Cleave with both |
| Sword pair | A sword with a sword, axe or mace | Sword swings woven with off-hand cuts, ending in a double hit | Cleave with both |
| Main-gauche | A sword, axe or mace with an off-hand knife | Your main weapon's own combo with a quick off-hand stab | Leap with both blades |

Each hit uses the weapon in the hand that strikes, for its damage, skill experience and durability. A hit with both hands strikes once with each weapon at half damage, and the heavy strikes with both at full damage. The combo's last hit gets your main weapon's finisher bonus, as a normal combo does. Each stance also has its own sprint, roll, jump and counter attacks, like the weapon movesets: Twin blades lunges and leaps with both blades, Twin chops and Sword pair jump and plunge with a two-handed cleave, and Main-gauche counters a parry with a quick off-hand stab. Every step and attack is set in its own config section, such as `[Stance.TwinBlades.Step1]` or `[Stance.MainGauche.Counter]`, with its animation, which hands hit, damage, stamina and speed. Setting a stance attack's Animation to `Weapon` uses your main weapon's moveset instead.

## Stamina and Eitr

- Stamina starts regenerating after half the vanilla delay.
- Stamina keeps coming back during attacks and dodges, instead of waiting for the whole animation to end. How much depends on your skill with the weapon in hand (Unarmed when punching) or Dodge: almost none for a beginner, up to half speed at skill 100.
- Stamina regenerates faster as your Run, Jump, Swim, Sneak and Dodge skills grow, and eitr as your best magic skill grows, up to +50% at skill 100.
- These skill bonuses have diminishing returns alongside Rested, so the two don't simply add up.

## Food

- Eating heals you and fills your stamina and eitr straight away, by however much the food raised each bar.
- Food restores stamina and eitr over time as well as health, shown next to the health regen in its tooltip.
- Food regen flows in smoothly instead of arriving in one jump every 10 seconds.

## Adrenaline

- Hits give three times as much adrenaline.
- Quick combos build it faster, and harder hits such as backstabs, weak spots and heavy attacks give more.
- It waits twice as long before draining, and drains slower the better you are with the weapon in hand.
- When it triggers a trinket, it drops to 30% instead of empty.

## Magic

- Blood magic staffs cost half as much health to cast.
- **Mana shield:** while you have eitr, a quarter of the damage you take is paid from eitr instead of health, giving mages the defence their light armour lacks. A shimmer shows each hit it takes, and it shatters when a hit drains the last of your eitr.

## Skills

These changes apply to the combat skills (weapons, Blocking, magic, Run, Jump, Swim, Sneak and Dodge).

- Later levels need less experience: level 50 takes 78% of vanilla's total and level 100 72%, while the first levels feel much the same.
- Harder hits teach you more. Weapon, magic and blood magic summon hits earn experience by the damage they really do, after the target's resistances and only up to the health it had left: early weapons earn a little less than vanilla, late game weapons over twice as much. Blocking earns by the damage you block.
- Tougher foes teach you more: half as much again per star, and double against bosses.
- Hitting several creatures with one swing earns more, where vanilla counts the swing once.
- Dodging in a fight teaches you far more: a dodge with an enemy that has spotted you nearby gives 20 times vanilla's tiny amount, and a perfect dodge 4 times. A dodge you have no stamina for gives nothing.
- Dying never costs a combat skill level. Instead you lose part of your progress towards the next level, but never below the start of your current level: up to 80% of a level on the Hard death penalty setting, 53% on Normal, 27% on Easy and 8% on Very Easy or Casual. Hardcore still resets every skill.

## Falling

- Jumping off a ledge no longer adds your jump's height to the fall, and ending feather fall in mid-air only counts the fall after it ended.
- Short falls hurt less, while falls of 20 metres or more still do the full 100 damage.

## Configuration

Settings are in `BepInEx/config/javidahmed64592.activecombat.cfg`.
Settings marked "(Synced with server)" use the server's values when the server has the mod installed.
Every change above can be tuned or turned off.
`DisabledFeatures` under `[Debug]` is for testing: it turns parts of the mod off by name. Leave it empty to play normally.

## Compatibility

- Other mods that change what the left hand can hold, equip or sheathing times, reload times, food, stamina and eitr regeneration, adrenaline, magic costs, fall damage, damage taken, skill experience or the skill death penalty may conflict with this mod.
- [SkillTracker](https://thunderstore.io/c/valheim/p/Aestelwen/SkillTracker/) shows the experience each hit, block and dodge gives, which makes the skill changes easy to see.
- If a game update breaks part of the mod, that part turns off on its own and the log says which one; the rest keeps working.
- This mod has not been tested with a gamepad, only with keyboard and mouse.

## Uninstalling

Nothing is saved to your world or character, so the mod can be removed at any time. Off-hand weapons go back to being ordinary one-handed weapons. Skill levels you earned stay, and vanilla's level curve and death penalty apply again.

## License

This project is licensed under the MIT License - see the [LICENSE](https://github.com/javidahmed64592/Valheim-ActiveCombat/blob/main/LICENSE) file for details.
