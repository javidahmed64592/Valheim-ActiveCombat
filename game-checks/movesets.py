"""Dual wielding, and the attacks that change with how the character moves.

    devharness --profile Dev check game-checks/movesets.py --use bin/Release/ActiveCombat.dll

The mod's ShowMessages setting names each special attack on the screen, which is how these checks know it.
"""

import math
import time

MODS = ["ActiveCombat"]
SETTINGS = {"javidahmed64592.activecombat": {"Movesets": {"ShowMessages": True}}}

# Flat, open ground in the test world.
SITE = (-283, 283)
LEFTOVERS = ("Greyling",)


def before_each(game):
    """Start at noon on open ground, unnoticed, with a sword in the main hand and nothing in the other."""
    game.console("tod 0.5")
    game.console("env Clear")
    game.cheat("god", True)
    game.cheat("ghost", True)
    if not game.state()["takesInput"]:
        game.press("Escape")
    game.wait_until(lambda: game.state()["takesInput"], "the windows to close")
    if math.dist(game.state()["position"][::2], SITE) > 50:
        game.console(f"goto {SITE[0]} {SITE[1]}")
        game.wait_until(lambda: arrived(game), "the character to arrive", timeout=60)
        # The ground takes a moment to load around it.
        time.sleep(5)
    for prefab in LEFTOVERS:
        for left in game.find(prefab, radius=60):
            game.remove(left)
    game.move([SITE[0], 600, SITE[1]])
    if not held(game, "SwordIron"):
        game.give("SwordIron")
        game.give("SwordBronze")
        equip(game, "SwordIron")
    if held(game, "SwordBronze")["equipped"]:
        game.press(key_of(game, "SwordBronze"))
    game.wait_until(lambda: not held(game, "SwordBronze")["equipped"], "the off hand to be empty")
    game.expect(held(game, "SwordIron")["equipped"], "the iron sword to be in hand")
    time.sleep(1)


def arrived(game):
    """Whether the character is standing still at the site, after the teleport."""
    before = game.state()["position"]
    time.sleep(0.5)
    after = game.state()["position"]
    return math.dist(after[::2], SITE) < 5 and math.dist(before, after) < 0.01 and after[1] > 31


def held(game, prefab):
    """The item in the inventory, or None."""
    return next((item for item in game.state()["inventory"] if item["prefab"] == prefab), None)


def key_of(game, prefab):
    """The hotbar key of an item."""
    return str(held(game, prefab)["slot"][0] + 1)


def equip(game, prefab, keys=""):
    """Take an item in hand with its hotbar key, with other keys held along with it."""
    game.press(keys + key_of(game, prefab))
    game.wait_until(lambda: held(game, prefab)["equipped"], f"{prefab} to be in hand")


def attack(game, expected, since):
    """Swing, and wait for the message that names the attack."""
    game.controls.click("left")
    game.wait_for_message(expected, since)
    game.wait_until(lambda: not game.state()["swinging"], "the swing to end")


def check_ctrl_puts_a_second_weapon_in_the_off_hand(game):
    """Ctrl and a hotbar key puts a sword in the left hand, and both swords strike in the sword pair's stance."""
    equip(game, "SwordBronze", "Ctrl+")
    game.expect(held(game, "SwordIron")["equipped"], "the main weapon to stay in hand")
    attack(game, "SwordPair", game.now())


def check_sprint_attack(game):
    """Attacking out of a sprint gives the sword's sprint attack."""
    since = game.now()
    with game.controls.held("Shift+W"):
        time.sleep(1.5)
        attack(game, "Swords Sprint", since)


def check_jump_attack(game):
    """Attacking in the air gives the sword's jump attack."""
    since = game.now()
    game.press("Space")
    time.sleep(0.15)
    attack(game, "Swords Jump", since)


def check_a_swing_hits(game):
    """A swing at a greyling in reach damages it."""
    greyling = game.spawn("Greyling", level=3)
    game.stand_by(greyling)
    since = game.now()
    game.controls.click("left")

    def struck():
        return [hit for hit in game.events(since, "hit") if hit["id"] == greyling["id"] and hit["damage"] > 0]

    hit = game.wait_until(struck, "the sword to hit the greyling")[0]
    game.expect(hit["attacker"] == game.state()["id"], "the hit to come from the character")
