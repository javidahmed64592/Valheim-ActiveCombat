# Changelog

## Unreleased

- The mod's safety net for game updates takes less time each frame. Nothing changes in play.

## 0.9.0

- **Settings apply live:** saving the config file applies the changes straight away, in game or on a server, without a restart or a command. On a server, synced settings reach every player. The log lists the settings that changed. This replaces `activecombat_reload`, which is gone.

## 0.8.0

- **Hits for the whole swing:** every creature your blade touches during a melee swing is hit, once per hit, until the weapon trail ends. Sweeps no longer miss enemies at the ends of their arc: creatures the blade passed before the hit moment are hit with it, and creatures it reaches afterwards are hit as it gets there. Those later hits use the same weapon, damage and effects, but don't repeat what a swing does once (its sound, durability, the hit pause), earn experience as extra targets, and count toward the game's split of a swing's damage between its targets (axes, maces, knives, spears and atgeirs split it; swords and two-handed weapons don't). Attacks that hit a single target and pickaxes get no later hits, and surfaces, trees and buildings are still hit only at the hit moment. Part of `[Hits] WeaponContact`.

## 0.7.0

- **Dual-wield spears:** a spear can go in either hand, paired with another spear or a sword, axe, mace or knife. Four new stances: **Spear pair** (alternating pokes from each hand; the heavy throws your main spear), **Spear and blade** (spear pokes woven with the off-hand weapon's own strike; the heavy throws the spear), **Blade and spear** (your main weapon's combo with an off-hand poke) and **Off-hand spear**.
- Spear stance attacks are steps of the striking weapon's own combo (`WeaponStep` and `OffHandStep`, now also in the stances' sprint, roll, jump and counter attacks), so spear-like weapons from other mods use their own (Warfare's warpikes through ActiveCombatCompat). With a spear in the off-hand, it makes the sprint, roll, jump and counter attacks, as it makes the combos' follow-ups.
- **Off-hand stances:** with an empty main hand, an off-hand knife, sword, axe, mace or spear fights on its own: the weapon's own combo swung from the left hand, and a kick as the heavy. Unequipping your main weapon now switches you into this stance instead of unequipping your off-hand weapon.
- **Mirrored stance attacks:** the game has no left-hand pokes or one-handed left swings, so stance attacks can play a right-hand animation mirrored (the `Mirror` setting on every stance attack). Other players see it too.
- **Hits on contact:** melee swings hit when your weapon reaches the target, not at the animation's fixed moment, which often came before the blade got there (Skoll and Hati hit a third of the way into each slash). A swing that touches nothing still hits as it ends, with the game's reach. `[Hits] WeaponContact` turns it off.
- Hold Ctrl to equip a weapon into your off-hand with your hands empty, or while holding a two-handed weapon, bow, tool, spear or torch (it's unequipped, as it is for a shield).
- `activecombat_testkit` gives a second spear for dual wielding, and a second weapon of each class other mods add that can be dual wielded.
- **Fixed** stance attacks where only the off-hand weapon strikes (such as Twin chops' first chops) showing the main-hand weapon's trail and playing its swing sound. The trail, sound and stamina now come from the weapon that swings.

## 0.6.2

- **Fixed** an off-hand weapon fighting on its own after you unequip your main weapon: your empty right hand attacked with the off-hand weapon's moves, damage and effects. Unequipping (or losing) your main weapon now unequips your off-hand weapon too, and an off-hand weapon only ever goes back to your left hand.
- **Fixed** dual-wield hits using the main-hand weapon's on-hit effects whichever hand struck: the Ashlands lightning weapons' chain lightning, the blood weapons' extra damage at low health, and health or eitr gained on hit now come from the weapon that lands the hit.

## 0.6.1

- **Roll attacks reach their peak in about 0.4 seconds**, like jump attacks: slow animations are sped up to get there, quick ones aren't. This replaces each roll attack's own wind-up speed.
- **Fixed** spin animations (such as the atgeir's spin) only hitting in front when a moveset attack uses them with another weapon. A spin now hits all around, as it does on the weapon it comes from.

## 0.6.0

- **Easier plunges:** an attack in the air is a plunge when you're at least 3.5 metres above the ground or water below you (`PlungeMinHeight`), so jumping off a roof and attacking straight away plunges. The height bonus goes by the height you attack from.
- **Jump attacks** swing straight away and reach the top of their swing in about 0.4 seconds, however slow the animation. Only plunges hold until you land; `HoldUntilLanding` is removed.
- **Moveset part switches:** `Animations`, `DamageAndStamina`, `WeaponModifiers` and `AnimationModifiers` under `[Movesets]` choose which parts of a moveset attack apply, so you can keep one and leave the rest as the weapon's own.
- **New defaults from playtesting:** quicker jump, sprint and counter attacks for many weapon classes, a four-hit Sword pair combo (right, left, then both), a left-hand knife slice in Main-gauche's combo, and stance attacks that hit with the hand that swings.
- **Existing configs update themselves:** a setting still at its old default moves to the new one when the game starts; one you changed stays as you set it.
- **Shorter config** (about 2,300 lines instead of 5,600): each moveset and stance attack keeps only its animation, damage and stamina (plus `Hands` for stances). Old entries are removed, and animation settings no longer list every animation; `activecombat_anim` does.
- **For other mods:** `ActiveCombat.Api.ActiveCombatApi` lets a mod add weapon classes with their own movesets that can be dual wielded, put items in a class, use its own attack animations in movesets, and give its skills ActiveCombat's progression. `activecombat_testkit` and `activecombat_reload` include the added classes.
- **Weight classes** go by weapon class instead of attack animation: vanilla weapons are unchanged, but other mods' two-handed weapons that borrow a battleaxe or greatsword animation no longer get those penalties.

## 0.5.0

- **Dual wielding:** hold Ctrl while equipping a one-handed sword, axe, mace or knife to put it in your left hand. It blocks and parries in place of a shield, stays in your left hand when you change your main weapon or log back in, and when sheathed crosses your main weapon on your back (knives go on your hip). Spears stay main-hand only. Settings: `[Dual Wield] Enabled` and `OffHandKey`.
- **Power stances:** with a weapon in each hand you fight in a stance picked from the pair: Twin blades, Twin chops, Sword pair or Main-gauche. Each has its own combo (left click), a heavy with both weapons (middle click), and sprint, roll, jump and counter attacks. Each hit uses the weapon in the hand that strikes, for its damage, skill experience and durability. Every attack has its own config section, such as `[Stance.TwinBlades.Step1]`.
- **Jump and plunge are one attack:** each weapon class has a single Jump attack that holds the top of its swing until you land. From 2.5 metres or more it's a plunge: 1.3 times the damage, more the further you fall, hitting everything around where you land. Settings: `PlungeDamage` and `PlungeHitsArea` under `[Movesets]`. The `Plunge` config sections are removed.
- **Sheathed weapons stay equipped** when you log out, including when the game sheathes them for you at a crafting station.
- **Fixed** area attacks being smaller than a normal swing for every weapon but sledges. They now reach 2.5 metres around the impact (`AreaRadius`).
- `activecombat_testkit` also gives a second sword, axe, mace and knife, for dual wielding.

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
