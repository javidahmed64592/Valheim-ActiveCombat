# Active Combat: Design

What the mod is meant to be, how its parts fit together, and what was decided on the way. How each part works in detail is in the comments of its class.

## Aim

Combat that is active and fun, and as dangerous as before. Vanilla often means waiting: for stamina, for an animation, for a weapon to come out. The mod cuts the waiting, and gives every weapon something to do on the move.

It shouldn't make the game easier. When a change speeds something up, something else pays for it.

## How It Works

The mod is many small parts, each in its own folder, and nearly every one can be tuned or turned off.

1. **Flow** (`Actions/`, `Regen/`, `Food/`, `Movement/`): less waiting for stamina, gear and animations.
2. **Movesets** (`Movesets/`): what you were doing when you attacked picks the attack. Each is the weapon's own attack with another of the game's animations and its own numbers. The order is counter, plunge, jump, roll, sprint.
3. **Dual wielding** (`DualWield/`): a second one-handed weapon goes in the left hand, marked on the item. The pair of weapons picks a stance, with its own combo, heavy attack and movesets. For each hit, the weapon that strikes is put in place of the main one, so its damage, effects, skill and durability count.
4. **Hits** (`Hits/`): a swing lands when the blade touches something, and hits everything it passes through. The game checks one cone at one fixed moment.
5. **Progression** (`Progression/`), **adrenaline**, **magic** and **falling** change numbers only.

### Why Attacks Are Mirrored

The game has almost no left-handed attacks: even its dual-weapon animations move both arms. `StanceMirror` plays a right-handed animation mirrored instead. What that took:

- The mirror works on the pose after the game's animator, so it's attached when the player appears and never removed. Adding or removing it in the middle of a fight shows the default pose for a frame.
- **Never bind or rebind the player's animator.** Worn items have skeletons of their own, and the animations break.
- Others have to see it too, so the attacker sends the RPC `ActiveCombat_StanceAttack`.

## Saved Data

| Where | What |
|---|---|
| An item, `activecombat_offhand` | It belongs in the off-hand. It does nothing without the mod. |

Skill levels are the game's own. Everyone needs the mod (`EveryoneMustHaveMod`), and nearly all its settings come from the server.

## Decisions

### Balance

- **Moving trades power for speed.** Sprint and jump attacks hit like a plain swing, roll attacks 0.9 times as hard, plunges 1.3 times and more from higher up, counters 1.75 times. Animations that hit twice do half each time.
- **Standing your ground still hits hardest**, with combo finishers and secondary attacks.
- **Heavy armour makes sprint and roll attacks cost more stamina.** It never takes an attack away.
- **Weight classes:** knives and fists 0%, bucklers 2%, one-handed weapons 5%, greatswords 10%, battleaxes and sledges 15%. A second weapon adds its own.
- **Stamina during attacks and dodges grows with skill.** Early on, every swing should still be felt.
- **Skill bonuses to regen hardly add to Rested.** Together at full strength they were too fast.
- **Mages needed defence, not damage:** blood magic costs half as much health, and a quarter of the damage comes out of eitr.

### Skills

- **Stay close to vanilla.** A first, flatter curve levelled too fast and was made milder.
- **Experience follows the damage really done**, with more for stars, bosses and several enemies.
- **Dying never costs a whole level**, only progress towards the next. The world's death penalty setting still counts.
- **Only combat skills change**: weapons, blocking, magic and movement. Gathering and crafting stay vanilla.

### Dual Wielding

- **`Ctrl` puts a weapon in the off-hand.** `Alt` is taken by BetterChests.
- **A weapon stays in the hand you gave it**, also after sheathing or logging out.
- **An off-hand weapon alone has its own stance:** its own combo from the left hand and a kick. Fists and weapon mixed was tried and dropped.
- **A pair of spears throws the main one** as its heavy attack.
- **No shield means no shield:** the off-hand weapon blocks, with its own weaker block.
- **A left-handed mode was dropped.** Shields and bows never sat right in the mirrored hand.

### Movesets

- **No sprint attack repeats the weapon's own secondary.**
- **Plunges hold until you land, plain jump attacks don't.** A plunge starts 3.5 m above the ground.
- **Config per attack is only animation, damage and stamina**, plus the hands for stances. More made the file unreadable.

## Other Mods

- **`Api/ActiveCombatApi.cs`** lets other mods add weapon classes, animations and skills. Active Combat Compat uses it for Warfare, against a copy of this mod's DLL.
- **SkillTracker** started in this mod and became its own.

## Good to Know

- An attack animation plays with any weapon, as long as its trigger exists in the player's animator. Reach, damage and angle come from the weapon's attack data.
- The game calls `StartAttack` every frame while an attack is waiting. Only a call that returns true has started one.
- For the game, an "Area" attack's size is its ray width, which is tiny for anything but sledges. `MovesetEntry.MakeArea` widens it.
- A setting's old default stays in players' files. `ConfigMigration` moves it to the new one, unless the player changed it.

## Ideas, Not Planned

- New animations of our own, which need a Unity project
- Mounted attacks with the rider's own weapon, together with Bonded Companion
