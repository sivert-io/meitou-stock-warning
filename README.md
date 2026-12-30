![Meitou Stock Warning](images/banner.jpg)

# Meitou Stock Warning

Tells you before the food runs out.

> **Early Alpha.** It's been tested in the game, but nobody has played with it for long yet. If something is off, or you want it to work differently, [open an issue](https://github.com/sivert-io/meitou-stock-warning/issues).

| | |
|---|---|
| **Website** | [mods.sivert.io/stock-warning](https://mods.sivert.io/stock-warning) |
| **Needs** | Meitou 0.51.0 or newer |
| **Tested on** | Meitou 0.59.2 |
| **License** | [PolyForm Noncommercial 1.0.0](LICENSE.md) |

An unofficial community mod for [Meitou](https://github.com/VlcekM/MeitouClient), the open-source Kenshi client. The Meitou team didn't make it and doesn't endorse it.

![The list in the corner of the screen](images/sw_1_list.jpg)

## Install

1. [Subscribe on the Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3866558722).
2. Enable **StockWarning** in the Meitou launcher's mod list.
3. Click **Main menu** in the launcher and load your save from there. Don't use **Continue** the first time. It loads the mods your save was made with, so this one won't be on.

![Main menu in the Meitou launcher, next to Continue](images/launcher.jpg)

Steam keeps it up to date.

<details>
<summary><b>Install without Steam</b></summary>

1. Download **StockWarning.zip** from the [latest release](https://github.com/sivert-io/meitou-stock-warning/releases/latest).
2. Unzip it into Kenshi's `mods` folder, so you get `Kenshi\mods\StockWarning\StockWarning.dll`. With Steam that's usually `C:\Program Files (x86)\Steam\steamapps\common\Kenshi\mods`.
3. Enable it and start with **Main menu**, as above.

To update, close the game and unzip the new release over the old folder. The game locks the mod while it runs.

</details>

<details>
<summary><b>Build from source</b></summary>

Needs the .NET 11 SDK. Run `.\build.ps1`. It builds the mod and copies it to Kenshi's `mods\StockWarning`. Set `KENSHI_PATH` or pass `-KenshiPath` if Kenshi isn't in Steam's default folder.

</details>

## How to use it

**1. Read the list.** It's in the top right. It tells you how many days your food will last, and which machines have a problem. It shows six lines at most, so it won't cover the screen.

**2. Click a line to go there.** The camera moves to the machine. If more than one has the same problem, click again to see the next one.

![Somebody working in a cotton field](images/sw_2_farm.jpg)

**3. Hide what you don't care about.** Click **Hide**, and the line stays away until you've fixed the problem and it happens again.

## Good to know

- Warns you early. You hear about food when there's three days left. For materials it's 12 hours. You can change both.
- Tells you what stopped. It lists machines that are out of something, full or without power.
- Skips what you don't use. A machine nobody has touched in the last day isn't on the list.
- Only looks. It never moves items or gives anyone orders.
- It needs the Meitou interface, not the classic one.
- You can move the list with the game's own **Edit HUD layout**.
- It has no window and no key. The settings are with the game's other mod settings.
- Food that still has to be cooked, like raw meat and grain, doesn't count as food.
- Works with the Fiefdom mod. Townspeople only share the food in your town stock, so they don't count against your own food.

## Something not working?

- Check that the mod is on in the launcher, and that you started with **Main menu**, not **Continue**.
- Don't see a list? Then nothing is wrong right now, or you've hidden the line.
- Does it warn you too early? Set the warnings lower in the settings.
- Still stuck? [Open an issue](https://github.com/sivert-io/meitou-stock-warning/issues) with your Meitou version and what you see. A screenshot helps a lot.

<details>
<summary><b>Releasing (for maintainers)</b></summary>

- **GitHub:** push a tag like `v0.2.0`. GitHub Actions builds the mod and attaches the zip to a release.
- **Steam Workshop:** run `.\publish.ps1 -Note "What changed"` on Windows. It uploads through the Steam that's running, so there's nothing to sign in to. You need Kenshi installed. The first run creates a private item and saves its id in `workshop/id.txt` (commit it). Add `-Public` to make it public. An optional `workshop/preview.png` (under 1 MB) becomes the Workshop picture.

</details>

## License

[PolyForm Noncommercial 1.0.0](LICENSE.md). Free to use, share and change for anything noncommercial. Commercial use isn't allowed.

## My other mods

Each mod works on its own. [Get them all in one collection.](https://steamcommunity.com/sharedfiles/filedetails/?id=3861093187) Or see them all at [mods.sivert.io](https://mods.sivert.io).

[![Meitou Work Manager](https://raw.githubusercontent.com/sivert-io/meitou-work-manager/main/images/banner.jpg)](https://github.com/sivert-io/meitou-work-manager)

**[Meitou Work Manager](https://github.com/sivert-io/meitou-work-manager)**: Puts everyone in your base on the job they're best at.

[![Meitou Alt Overview](https://raw.githubusercontent.com/sivert-io/meitou-alt-overview/main/images/banner.jpg)](https://github.com/sivert-io/meitou-alt-overview)

**[Meitou Alt Overview](https://github.com/sivert-io/meitou-alt-overview)**: Hold Alt to see what every farm and machine is doing.

[![Meitou Recruit](https://raw.githubusercontent.com/sivert-io/meitou-recruit/main/images/banner.jpg)](https://github.com/sivert-io/meitou-recruit)

**[Meitou Recruit](https://github.com/sivert-io/meitou-recruit)**: Pay people to join, or turn your prisoners into recruits.

[![Meitou Item Finder](https://raw.githubusercontent.com/sivert-io/meitou-item-finder/main/images/banner.jpg)](https://github.com/sivert-io/meitou-item-finder)

**[Meitou Item Finder](https://github.com/sivert-io/meitou-item-finder)**: Type a name, and every chest, machine and person that has it lights up.

[![Meitou Alarm Bell](https://raw.githubusercontent.com/sivert-io/meitou-alarm-bell/main/images/banner.jpg)](https://github.com/sivert-io/meitou-alarm-bell)

**[Meitou Alarm Bell](https://github.com/sivert-io/meitou-alarm-bell)**: Ring a bell when raiders come. Fighters take their posts, everyone else hides.

[![Meitou Raid Warning](https://raw.githubusercontent.com/sivert-io/meitou-raid-warning/main/images/banner.jpg)](https://github.com/sivert-io/meitou-raid-warning)

**[Meitou Raid Warning](https://github.com/sivert-io/meitou-raid-warning)**: See who's coming to your base, how many they are and when they get there.

[![Meitou Auto Equip](https://raw.githubusercontent.com/sivert-io/meitou-auto-equip/main/images/banner.jpg)](https://github.com/sivert-io/meitou-auto-equip)

**[Meitou Auto Equip](https://github.com/sivert-io/meitou-auto-equip)**: One click, and everyone puts on the best gear you own.

[![Meitou Shop](https://raw.githubusercontent.com/sivert-io/meitou-shop/main/images/banner.jpg)](https://github.com/sivert-io/meitou-shop)

**[Meitou Shop](https://github.com/sivert-io/meitou-shop)**: People from the towns near you come to your base and buy your stuff.

[![Meitou Rescuer](https://raw.githubusercontent.com/sivert-io/meitou-rescuer/main/images/banner.jpg)](https://github.com/sivert-io/meitou-rescuer)

**[Meitou Rescuer](https://github.com/sivert-io/meitou-rescuer)**: Your wounded get carried to a bed.

[![Meitou Unload](https://raw.githubusercontent.com/sivert-io/meitou-unload/main/images/banner.jpg)](https://github.com/sivert-io/meitou-unload)

**[Meitou Unload](https://github.com/sivert-io/meitou-unload)**: Everyone empties their bags into the right chests.

[![Meitou Sell Junk](https://raw.githubusercontent.com/sivert-io/meitou-sell-junk/main/images/banner.jpg)](https://github.com/sivert-io/meitou-sell-junk)

**[Meitou Sell Junk](https://github.com/sivert-io/meitou-sell-junk)**: Sell all your rusted swords with one click.
