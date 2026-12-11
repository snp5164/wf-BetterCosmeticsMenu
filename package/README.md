# Instant Cosmetics

A [GDWeave](https://thunderstore.io/c/webfishing/p/NotNet/GDWeave/) mod for WEBFISHING that makes the cosmetics section in the backpack load items faster and (practically) prevent them from duplicating.

## Okay But Why Though

I play Webfishing with a lot of mods. Like, *a lot* a lot. My current modpack has 160 active mods at the time of writing this, and most of it is cosmetic mods, which I find to be indispensable, especially now, nearly 2 years after the game's development hiatus. I have ~3000 cosmetics available to me between modded and vanilla, and that's where the problem arises.

To explain, here's how the vanilla game handles loading cosmetics:

A `_refresh()` function in `cosmetic_menu.gd` gets called on `_ready()` when the world loads and on `_open_menu()` when the backpack is opened. The job of this function is to get all 15 grids used for item categories, delete every button in them, then make them from scratch by checking `PlayerData.cosmetics_unlocked` in the order of first to last unlocked. It does this in a comically inefficient manner by using `Globals._cosmetic_exists(id)`, which:

1. creates a list of every cosmetic ID in the game
2. checks that list until it finds the right ID, then repeats step 1
3. pauses for a frame after making 9 buttons, then resumes

While step 3 is a legitimate way to prevent the game from outright freezing when opening the backpack (which would be an objectively worse experience), step 1 and 2 are a straight up fucking stupid coding decision because checking the cosmetic list directly would lead to the same result without having to repeat a useless operation that only wastes computing power.

This works completely fine for the vanilla game, but for modded players this only increases the time taken to load everything *quadratically*. Basically, for twice as many cosmetics, it's gonna take *four* times longer to load everything.

## How fix ??

There are three things this mod changes to fix this mess:

### 1. Only rebuild when the number of cosmetics changes
Two lines are added to change the menu's refresh logic.
If the list of cosmetics unlocked is the same as last time, the menu only refreshes which items are equipped and stops there, so the buttons that are already there don't get deleted for nothing. This makes reopening the menu instant.

#### Duplicate items are still a problem!!! While it will be a very rare occurrence, you can still reopen the backpack while a refresh is running and start a new one, and they won't go away unless you trigger another refresh by unlocking a cosmetic or rejoining a lobby. This will eventually be fixed in an update!

### 2. Build 64 buttons per frame instead of 9
When the menu DOES need to rebuild (on level load or after you unlock something), it builds buttons ~7x faster.

### 3. Instantly look up cosmetics
As stated further up, `Globals._cosmetic_exists()` used to build a new list of every cosmetic ID and search it after every button it built. It now asks the dictionary directly, which takes the same tiny amount of time no matter how many cosmetics exist.

Consequently, this also speeds up the game's checks for other players' outfits. Hooray! We love coincidental fixes!

## Building from source

Requires the .NET 8 SDK or above (latest will work fine)

```
dotnet build -c Release -p:GDWeavePath="<path to GDWeave/core>"
```

`GDWeave/core` is the folder that contains `GDWeave.dll` and `Serilog.dll`. If you use mods through r2modman, you can find it your profile folder (Settings -> "Browse profile folder").

## License

This mod is released under the [MIT License](LICENSE), because [Fuck GPL :)](https://fuckgpl.com)

## Made with 💙 by your favorite Glaceon :3
### Credit to Bug Messiah for the icon!