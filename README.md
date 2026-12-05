# DuskdreamGUI for Genie (no Lich)

A Wrayth-style DragonRealms interface for [Genie 4](https://github.com/GenieClient/Genie4). **No Lich needed**: everything comes from the game through Genie.

**Download:** grab **`DuskdreamGUI-Genie.zip`** from the [latest release](../../releases/latest).

Inside Genie, `/dd help` opens the help window.

![DuskdreamGUI in Genie](docs/screenshot.png)

<sub>Another theme (Blood & Ash):</sub>

![The Blood & Ash theme](docs/theme-bloodash.png)

*Also available: [DuskdreamGUI for Mudlet](https://github.com/FahreinDR/DuskdreamGUI-Mudlet) (played through Lich).*

---

## What you get

- **Sidebar docked on the left:** portrait with name, race, guild and circle; a lag dot with the reply time in milliseconds; vitals; hands and prepared spell with round time and cast time bars; a clickable compass and a stance figure; status icons; an injury doll (wounds and scars); the current room with players in their guild colors and creatures; active spells with time left.
- **Takes over the layout:** the game window in the middle, Thoughts, Talk, Whispers, Arrivals, Deaths, Experience, Log and Atmospherics down the right. Genie's health bars and hands strip are hidden, and the menu bar moves to the top of the sidebar.
- **Themes:** ten themes. The sidebar, Genie's windows, title bars, menus and highlight colors all follow the one you pick.
- **Highlights:** players colored by guild (from Elanthipedia, and from LOOK), your Spouse / Enemy / Friend / Acquaintance lists, and every metal, wood, fabric, leather, bone, gem and stone colored by type.

## Installing

1. Close Genie.
2. Unzip `DuskdreamGUI-Genie.zip` and copy **`DuskdreamGUI.dll`** into Genie's **Plugins** folder:

   ```
   %APPDATA%\Genie Client 4\Plugins
   ```

   (Paste that into the File Explorer address bar.)
3. Start Genie and log in. The sidebar opens on the left and arranges the windows.
4. Type `INFO` once so it learns your race, guild and circle.
5. Type `/dd install` to add the highlights and let themes recolor Genie.
   Your own highlights are kept; a copy of `highlights.cfg` and `presets.cfg` is saved as `.dd-backup` first.

To remove it: `/dd uninstall` (takes the highlights out and restores your old Genie colors), close Genie, and delete `DuskdreamGUI.dll` from Plugins.

## Commands

| Command | |
|---|---|
| `/dd` | show the sidebar |
| `/dd help [section]` | the help window |
| `/dd install` / `/dd uninstall` | add or remove the highlights and Genie colors |
| `/dd theme [name]` | list the themes, or pick one |
| `/dd layout` / `/dd layout off` | arrange the windows again / give Genie its bars back |
| `/dd width <pixels>` | sidebar width |
| `/dd menu top\|sidebar` | where Genie's menu bar goes |
| `/dd float` / `/dd dock` | sidebar as a separate window / back on the left |
| `/dd hide` | close the sidebar |
| `/dd add <name> <category>` | Me, Spouse, Enemy, Friend or Acquaintance, e.g. `/dd add PLAYERNAME friend` |
| `/dd remove <name>` | take a player out of your lists |
| `/dd guild <name> <guild>` | set a player's guild by hand |
| `/dd color <what> <#hex>` | recolor a guild, category or material, e.g. `/dd color paladin #9FB4E6` |
| `/dd list` | your players |
| `/dd refresh` | read player guilds from Elanthipedia again |
| `/dd lag` | the last ten reply times |
| `/dd materials\|genie\|autoshow on\|off` | switches |

Highlights live in Genie's highlights under the class `duskdream`: `#class duskdream off` turns them all off for a while.

## Your portrait

Click the empty portrait box to open the portraits folder (`Genie Client 4\Plugins\DuskdreamGUI\portraits`), and put a picture there named after the character: `YOURCHARNAME.png` (or `.jpg`). Portrait shape, about **112 x 140** pixels (4:5).

## Fixing problems

| Problem | Try |
|---|---|
| Race, guild or circle unknown | type `INFO` |
| No player colors | `/dd install`, then `/dd refresh`; anyone not on Elanthipedia gets a color after you LOOK at them |
| Windows in odd places | `/dd layout` |
| Want Genie's own look back | `/dd layout off`, `/dd genie off`, `/dd menu top` |
| Want everything back the way it was | `/dd uninstall`, then remove the DLL from Plugins |

Settings live in `Genie Client 4\Plugins\DuskdreamGUI\`.

## Building from source

No extra tools needed: double-click **`build.bat`** with this folder inside `Genie Client 4` (next to `Plugins`). It compiles `src\*.cs` with the C# compiler that ships with Windows (.NET Framework 4) against Genie's `Plugins\Interfaces.dll`, and copies `DuskdreamGUI.dll` into Plugins.

`src/Data.cs` (themes, guild colors, material word lists) is generated: `python build/gendata.py`.

## Credits

If you need help, contact Fahrein.

DuskdreamGUI builds on the work of others:

- **[Genie 4](https://github.com/GenieClient/Genie4)**: the client and its plugin interface.
- **[Elanthipedia](https://elanthipedia.play.net)**: player guilds and material lists, read through its public API.
- **Wrayth**: the layout it's modeled on; the starting highlight colors are adapted from Wrayth settings.

DragonRealms, Wrayth and Elanthipedia belong to Simutronics. DuskdreamGUI is a fan-made project, not affiliated with or endorsed by Simutronics.

## License

MIT — see [LICENSE](LICENSE).
