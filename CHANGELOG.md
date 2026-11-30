# Changelog

## Unreleased

- **Dual wielding:** hold Ctrl while equipping a one-handed sword, axe, mace or knife to put it in your left hand next to another. It blocks and parries in place of a shield, you stand and move in a dual-weapon pose, and when sheathed it crosses your main weapon on your back (knives hang on your hip). Changing your main weapon keeps it, and it stays in your left hand after loading. Spears stay main-hand only. Settings: `[Dual Wield] Enabled` and `OffHandKey`.
- **Power stances:** with a weapon in each hand, left click is the pair's own combo and middle click a heavy with both weapons: Twin blades (a knife in the main hand), Twin chops (axes and maces), Sword pair (a sword with a sword, axe or mace) and Main-gauche (an off-hand knife). Each hit uses the weapon in the hand that strikes; both-hand hits strike with each weapon at half damage, and the heavy at full. Each stance also has its own sprint, roll, jump and counter attacks, with the movesets' damage and plunges. Each step and attack has its own config section, such as `[Stance.TwinBlades.Step1]` or `[Stance.MainGauche.Counter]`. `activecombat_testkit` now also gives a second sword, axe, mace and knife.
- **Sheathed weapons saved:** weapons that are sheathed when you log out stay equipped and come back in your hands. Vanilla unequips them, including when it sheathes them for you at a crafting station.
- **Jump and plunge attacks are one attack:** each weapon class and stance has a single Jump attack, which holds the top of its swing until you land. From 2.5 metres or more it's a plunge: 1.3 times the damage (`PlungeDamage`), rising with the height as before, and hitting everything around where you land (`PlungeHitsArea`). The `Plunge` config sections are removed.
- **Fixed** area attacks being tiny for weapons other than sledges: the game sizes them by the weapon's swing width (0.2 to 0.5 metres), so a sword's area plunge hit less than its normal swing. They now reach `AreaRadius` (2.5 metres) around the impact.

## 0.4.0

- **Movesets:** sprinting, rolling, jumping, plunging from a height, or attacking just after a perfect block gives each weapon class its own attack, made from the game's attack animations. Plunging attacks hold their swing as you fall and strike as you land. These attacks trade power for speed: they're quick but no stronger than a plain swing, so standing your ground and countering still hit hardest. Sprint and roll attacks cost more stamina in heavy armour and less in light. Every attack has its own config section, such as `[Moveset.Swords.Sprint]`, to change its animation, damage, stamina, reach, speed and more.
- **Weight classes:** greatswords now slow you by 10% (5% in vanilla, though they weigh as much as sledges), every battleaxe and sledge by 15% (Deep North ones were 20%), and bucklers by 2% (5%, the same as round shields). Armour is unchanged. Setting: `Movement.WeightClasses`.
- **Console:** `activecombat_anim` plays any attack animation with what you're holding, `activecombat_testkit` (devcommands) gives one weapon of each class, and `activecombat_reload` reloads the config without restarting.

## 0.3.0

- **Attack out of a roll:** you no longer wait for the whole roll (about 0.9 seconds) to attack. Once the tumble ends, about 0.5 seconds in, you can attack after a wait that shrinks with Dodge skill: 0.2 seconds at skill 0, none at 100. The roll's invulnerability is unchanged. Settings: `Dodge.AttackOutOfRoll` and `Dodge.AttackDelay`.
- **Fixed** a vanilla bug where pressing roll just after attacking let the attack cut the roll short and lose its invulnerability, most easily with fast weapons like swords and spears. The roll now waits for the attack and comes straight after it.
- **Safer after game updates:** if an update breaks one of the changes listed in the README (such as instant gear changes, food regen or the level curve), only that change turns off and goes back to vanilla, and the log says which, in one line.
- **Debug setting:** the new `DisabledFeatures` setting under `[Debug]` turns parts of the mod off by name, for testing.
- Updated Jotunn to 2.30.3.

## 0.2.1

- **Actions:** sheathing or drawing your weapons no longer keeps you walking and unable to attack for about a second: you can run and attack straight away while the animation plays. `SheatheTimeMultiplier` sets how much of the vanilla wait is kept (0 by default, 1 is vanilla).

## 0.2.0

- **Movement:** you slide along creatures and other players you run into instead of sticking to them. Vanilla's friction between characters could hold you in place against an enemy slightly in your way, especially on slopes.
- **Skills:** the combat skills (weapons, Blocking, magic, Run, Jump, Swim, Sneak and Dodge) need less experience for later levels: level 50 takes 78% of vanilla's total and level 100 72%, while early levels stay close to vanilla. Other skills are unchanged.
- **Skills:** weapon, magic and blood magic summon hits earn experience by the damage they really do (after resistances, capped at the target's remaining health), from about 0.7 times vanilla with early weapons to over twice late game. Blocks earn by the damage blocked. Starred creatures give 50% more per star, bosses double, and each extra creature hit by the same swing adds half its own experience.
- **Skills:** a dodge with an enemy that has spotted you within 15 metres gives 20 times vanilla's Dodge experience, and a perfect dodge 4 times. Experience now comes when the dodge starts, so pressing dodge with no stamina gives nothing.
- **Skills:** dying no longer costs combat skill levels. Instead you lose part of your progress towards the next level, never going below the start of your current level: 80% of a level on the Hard death penalty setting, 53% on Normal, 27% on Easy and 8% on Very Easy or Casual. Hardcore still resets every skill.

## 0.1.2

- Stamina regen during attacks and dodges is now earned with skill: it grows with your skill in the weapon in hand (Unarmed when punching) or Dodge, from none at skill 0 to half speed at skill 100. Early swings and punches no longer refund most of their own cost.

## 0.1.1

- The mod now shows as "Active Combat" in the BepInEx log and mod managers (it still said "Combat Flow" after the rename).

## 0.1.0

First release.

- **Actions and weapons:** movement no longer cancels equipping or reloading, gear swaps are instant, and crossbows, the grappling hook and Dundr load in half the time without using stamina.
- **Stamina and eitr:** stamina regenerates after half the vanilla delay and keeps coming back at half speed during attacks and dodges. Stamina and eitr regen grow with your skills, with diminishing returns alongside Rested.
- **Food:** eating fills your bars straight away, food restores stamina and eitr as well as health, and regen flows in smoothly instead of every 10 seconds.
- **Adrenaline:** bigger gains from hits, combos and hard hits, slower draining that improves with your weapon skill, and a reset to 30% instead of empty when a trinket fires.
- **Magic:** blood magic costs half as much health, and a mana shield pays a quarter of the damage you take from eitr, with effects when it takes a hit and when it breaks.
- **Falling:** a jump's height no longer adds to fall damage, feather fall only counts the fall after it ends, and short falls hurt less.
