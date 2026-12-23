# Better Cosmetics Menu

A [GDWeave](https://thunderstore.io/c/webfishing/p/NotNet/GDWeave/) mod for WEBFISHING that makes several changes to the game's Customize tab to improve its experience

## Why Does This Exist

I play Webfishing with a lot of mods. Like, *a lot* a lot. My current modpack has 160 active mods at the time of writing this, and most of it is cosmetic mods, which I find to be indispensable, especially now, nearly 2 years after the game's development hiatus. I have ~3000 cosmetics available to me between modded and vanilla, and there are a few annoyances that come with this.

First and foremost, the game *really* struggles to load so many cosmetics, and everytime you want to change one you have to wait for the whole list to load every time you open it. This fucking BLOWS especially if you're looking for a cosmetic at the bottom of a section.

Second, with so many cosmetics, it can be very difficult to find the exact mods that add them, which is a problem when you want to let someone know exactly which mod to get to fix anything that's missing from their view.

This mod was made to provide fixes to these issues and make the customization process easier and faster.

<details>
<summary>Expand this section for an explanation on why vanilla backpack loading is so slow</summary>

A `_refresh()` function in `cosmetic_menu.gd` gets called on `_ready()` when the world loads and on `_open_menu()` when the backpack is opened. The job of this function is to get all 15 grids used for item categories, delete every button in them, then make them from scratch by checking `PlayerData.cosmetics_unlocked` in the order of first to last unlocked. It does this in a comically inefficient manner by using `Globals._cosmetic_exists(id)`, which:

1. creates a list of every cosmetic ID in the game
2. checks that list until it finds the right ID, then repeats step 1
3. pauses for a frame after making 9 buttons, then resumes

While step 3 is a legitimate way to prevent the game from outright freezing when opening the backpack (which would be an objectively worse experience), step 1 and 2 are a straight up fucking stupid coding decision because checking the cosmetic list directly would lead to the same result without having to repeat a useless operation that only wastes computing power.

This works completely fine for the vanilla game, but for modded players this only increases the time taken to load everything *quadratically*. Basically, for twice as many cosmetics, it's gonna take *four* times longer to load everything.
</details>

## What it do ??

### 1. Only rebuild when the number of cosmetics changes
Two lines are added to change the menu's refresh logic.
If the list of cosmetics unlocked is the same as last time, the menu only refreshes which items are equipped and stops there, so the buttons that are already there don't get deleted for nothing. This makes reopening the menu instant.

### 2. Build 64 buttons per frame instead of 9
When the menu DOES need to rebuild (on level load or after you unlock something), it builds buttons ~7x faster.

### 3. Instantly look up cosmetics
As stated further up, `Globals._cosmetic_exists()` used to build a new list of every cosmetic ID and search it after every button it built. It now asks the dictionary directly, which takes the same tiny amount of time no matter how many cosmetics exist.

Consequently, this also speeds up the game's checks for other players' outfits. Hooray! We love coincidental fixes!

### 4. Prevent buttons from duplicating
This is a very niche fix but I thought I'd make it anyway to let this mod be foolproof.

There can still be the rare case of re-opening the backpack while a rebuild is happening to trigger another, causing duplicates to appear. We fix this by assigning a number to each refresh, such that if there are multiple running at once, the refresh with a later number waits for any earlier ones to have finished before starting.

### 5. Add origin mod labels
Each modded cosmetic now has an additional line of text in its description that tells you which mod it comes from. Vanilla cosmetics have no added text so now it's also easier to make vanilla compatible outfits without having to remember which ones are and aren't amongst your huge list.

For some reason this patch made description tooltips too big, so a separate patch had to be made to make their height match the lines of text. Thank you lamedev 🙂 Your code is Very Functional 🙂🙂🙂

#### [COMING SOON] 6. Search function
I plan to add a search bar to let you look for cosmetics by name or mod (maybe a filter list could be added?), this is still conceptual though as I haven't figured out a way to do this that actually works. If by any chance you've found a way to do this please make a pull request!!!!!!!

## Building from source

Requires the .NET 8 SDK or above

```
dotnet build -c Release -p:GDWeavePath="<path to GDWeave/core>"
```

`GDWeave/core` is the folder that contains `GDWeave.dll` and `Serilog.dll`. If you use mods through r2modman, you can find it your profile folder (Settings -> "Browse profile folder").

## License

This mod is released under the [MIT License](LICENSE), because [Fuck GPL](https://fuckgpl.com).

## Made with 💙 by your favorite Glaceon :3
