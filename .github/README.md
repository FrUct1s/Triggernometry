<p align="center">
  <img src="https://raw.githubusercontent.com/FrUct1s/Triggernometry/main/Fork/images/icon.png" width="128" alt="A right triangle and the characters .* on a blue square">
</p>

<h1 align="center">Triggernometry, FrUct1s' fork</h1>

<p align="center">
  <img src="https://img.shields.io/badge/game-Final_Fantasy_XIV-1f6feb" alt="game: Final Fantasy XIV">
  <img src="https://img.shields.io/badge/plugin_for-ACT-e36209" alt="plugin for: ACT">
  <a href="https://github.com/FrUct1s/Triggernometry/releases"><img src="https://img.shields.io/github/downloads/FrUct1s/Triggernometry/Triggernometry.dll?label=downloads&color=2ea44f&displayAssetName=false" alt="Number of downloads"></a>
  <a href="https://discord.com/users/73709835916414976"><img src="https://img.shields.io/badge/Discord-fruct1s-5865F2?logo=discord&logoColor=white" alt="Discord: fruct1s"></a>
</p>

<p align="center"><img src="https://raw.githubusercontent.com/FrUct1s/Triggernometry/main/Fork/images/rainbow-line.svg" width="100%" height="4" alt=""></p>

A version of **[MnFeN's Triggernometry](https://github.com/MnFeN/Triggernometry)** with **regular expressions** in substitutions, a **better substitution list** and a **language setting that stays**.

> [!IMPORTANT]
> **This is an ACT plugin, not a Dalamud plugin.** It runs in **[Advanced Combat Tracker](https://advancedcombattracker.com/)**, next to the game. It can't be installed with XIVLauncher's plugin installer.

Triggernometry reacts to what happens in the combat log of Final Fantasy XIV: it can **speak**, **play sounds**, **show pictures and text**, count, calculate and much more. It was made by Paissa Heavy Industries. MnFeN has continued it since 2024, and nearly everything in here is their work.

> [!NOTE]
> **AI ([Copilot](https://ai-declaration.md/)):** Claude helps with the code + images and **[FrUct1s](https://github.com/FrUct1s)** plans, reviews and tests. This is only about the changes in this fork, not the original Triggernometry.

## What is different from MnFeN's version

| | MnFeN's version | This fork |
|---|---|---|
| Substitutions search for | fixed text | fixed text or a **regular expression**, with `$1`, `$2` in the replacement |
| Turn a substitution off | only by removing it, or all its scopes | **one click** in the list, or the space bar for several |
| Substitution list | three columns, fixed order | also shows on/off and regex, and can be **sorted and filtered** |
| Save substitutions | OK closes the settings | also a **Save button** that leaves them open |
| Language after a restart | always Chinese | **the one you chose** (Chinese until you choose one) |
| Updates | installs MnFeN's updates by itself | **asks first**, and gets the updates of this fork |

The rest works as in MnFeN's version, and **your triggers and settings are kept**.

The first five are also offered to MnFeN, as pull requests **[3](https://github.com/MnFeN/Triggernometry/pull/3)** and **[4](https://github.com/MnFeN/Triggernometry/pull/4)**.

The `ExecuteCommand` callbacks for PostNamazu work here too. Their source code isn't public, so they are copied unchanged from MnFeN's official DLL.

### Regular expressions in substitutions

Substitutions replace text before it is spoken or used in a trigger, for example names or abbreviations. With a regular expression, **one entry does the work of many**: `\bP(\d+)\b` with `phase $1` turns "P1", "P2" and "P3" into "phase 1", "phase 2" and "phase 3".

<p align="center">
  <img src="https://raw.githubusercontent.com/FrUct1s/Triggernometry/main/Fork/images/list.png" width="620" alt="The substitution list with columns for on/off and regex, filtered to regex entries and sorted">
</p>
<p align="center">
  <img src="https://raw.githubusercontent.com/FrUct1s/Triggernometry/main/Fork/images/edit.png" width="480" alt="Editing a substitution, with a check box for regular expressions">
</p>

- **On** and **Regex:** click a check box to change it. Click the column title to show only ticked entries, then only unticked ones, then all.
- **Search for** and **Replace with:** click the column title to sort. This only changes what you see, not the order in which entries are applied.
- **Scope:** click the column title to choose which scopes are shown.
- A small button in the column title shows that a filter or sorting is active. Click it to remove it.
- An invalid regular expression can't be saved. One that takes too long is stopped, and the text stays as it was.

## Install

1. Download `Triggernometry.dll` and `zh-CN.triglations.xml` from the **[latest release](https://github.com/FrUct1s/Triggernometry/releases/latest)**.
2. Close ACT. If you already have Triggernometry, make a copy of your `Triggernometry.dll` and of `%APPDATA%\Advanced Combat Tracker\Config\Triggernometry.config.xml`.
3. Put both files where your `Triggernometry.dll` is. If you don't have it yet, put them in a folder of your choice, start ACT and add the DLL under **Plugins**, **Plugin Listing**, **Browse...**, **Add/Enable Plugin**.
4. Start ACT.

> [!TIP]
> **If Windows blocks the file,** right-click it, choose **Properties** and tick **Unblock**.

> [!WARNING]
> **To go back to MnFeN's version,** close ACT and put your old `Triggernometry.dll` back. That version ignores the new options: it applies turned off substitutions again and treats regular expressions as fixed text.

## More about Triggernometry

- **[MnFeN's description](https://github.com/FrUct1s/Triggernometry/blob/main/readme.md)** and **[wiki](https://github.com/MnFeN/Triggernometry/wiki)**, both in Chinese
- **[The original by Paissa Heavy Industries](https://github.com/paissaheavyindustries/Triggernometry)**
- **[For developers: how the changes are kept apart from the official code](https://github.com/FrUct1s/Triggernometry/blob/main/Fork/README.md)**

## License

**[MIT](https://github.com/FrUct1s/Triggernometry/blob/main/LICENSE)**, Copyright (c) 2019 Paissa Heavy Industries. Final Fantasy XIV is a trademark of Square Enix. This project is not affiliated with Square Enix.

---

Source on GitHub: **[FrUct1s/Triggernometry](https://github.com/FrUct1s/Triggernometry)** · All plugins: **[FrUct1s/Plugins](https://github.com/FrUct1s/Plugins)**
