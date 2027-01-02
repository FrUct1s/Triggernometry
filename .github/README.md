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

My version of **[MnFeN's Triggernometry](https://github.com/MnFeN/Triggernometry)**, with **regular expressions** in substitutions, a **better substitution list** and a **language setting that stays**.

Triggernometry reacts to the combat log of Final Fantasy XIV. It can **speak**, **play sounds**, **show pictures and text** and a lot more. It was made by Paissa Heavy Industries and MnFeN has continued it since 2024. Nearly everything in here is their work.

> [!IMPORTANT]
> **This is a plugin for [ACT](https://advancedcombattracker.com/), not for Dalamud.** You can't install it with XIVLauncher's plugin installer.

## Install

1. Download `Triggernometry.dll` and `zh-CN.triglations.xml` from the **[latest release](https://github.com/FrUct1s/Triggernometry/releases/latest)**.
2. Close ACT. If you already have Triggernometry, make a copy of your `Triggernometry.dll` and of `%APPDATA%\Advanced Combat Tracker\Config\Triggernometry.config.xml`.
3. Put both files where your `Triggernometry.dll` is and start ACT.

**Don't have Triggernometry yet?** Put both files in any folder, start ACT and add the DLL under **Plugins**, **Plugin Listing**, **Browse...**, **Add/Enable Plugin**.

> [!TIP]
> **If Windows blocks the file,** right-click it, choose **Properties** and tick **Unblock**.

<details markdown="1">
<summary><picture><img src="https://raw.githubusercontent.com/FrUct1s/Triggernometry/main/Fork/images/click-to-open.svg" height="24" align="absmiddle" alt="Click to open"></picture> <b>Go back to MnFeN's version</b></summary>

Close ACT and put your old `Triggernometry.dll` back. It doesn't know the new options, so substitutions you turned off are used again and regular expressions count as normal text.

</details>

> [!NOTE]
> **AI ([Copilot](https://ai-declaration.md/)):** Claude writes most of the code, and **[FrUct1s](https://github.com/FrUct1s)** plans, reviews and tests. Images/Icons are generated. This is only about the changes in this fork, not the original Triggernometry.

## What is different from MnFeN's version

| | MnFeN's version | My version |
|---|---|---|
| Substitutions search for | fixed text | fixed text or a **regular expression**, with `$1`, `$2` in the replacement |
| Turn a substitution off | only by removing it, or all its scopes | **one click** in the list, or the space bar for several |
| Substitution list | three columns, fixed order | also shows on/off and regex, and you can **sort and filter** it |
| Save substitutions | OK closes the settings | also a **Save button** that leaves them open |
| Language after a restart | always Chinese | **the one you chose** (Chinese until you choose one) |
| Updates | installs MnFeN's updates by itself | **asks first**, and gets the updates from here |

Everything else works the same, and **you keep your triggers and settings**.

<details markdown="1">
<summary><picture><img src="https://raw.githubusercontent.com/FrUct1s/Triggernometry/main/Fork/images/click-to-open.svg" height="24" align="absmiddle" alt="Click to open"></picture> <b>PostNamazu and pull requests</b></summary>

The `ExecuteCommand` callbacks for PostNamazu work too. Their source code isn't public, so they are copied unchanged from MnFeN's official DLL.

I also offered the first five changes in the table to MnFeN, in pull requests **[3](https://github.com/MnFeN/Triggernometry/pull/3)** and **[4](https://github.com/MnFeN/Triggernometry/pull/4)**.

</details>

### Regular expressions in substitutions

Substitutions replace text before it is spoken or used in a trigger, for example names or abbreviations. With a regular expression you only need **one entry instead of many**: `\bP(\d+)\b` with `phase $1` turns "P1", "P2" and "P3" into "phase 1", "phase 2" and "phase 3".

<p align="center">
  <img src="https://raw.githubusercontent.com/FrUct1s/Triggernometry/main/Fork/images/list.png" width="620" alt="The substitution list with columns for on/off and regex, filtered to regex entries and sorted">
</p>
<p align="center">
  <img src="https://raw.githubusercontent.com/FrUct1s/Triggernometry/main/Fork/images/edit.png" width="480" alt="Editing a substitution, with a check box for regular expressions">
</p>

<details markdown="1">
<summary><picture><img src="https://raw.githubusercontent.com/FrUct1s/Triggernometry/main/Fork/images/click-to-open.svg" height="24" align="absmiddle" alt="Click to open"></picture> <b>How to use the list</b></summary>

- **On** and **Regex:** click a check box to change it. Click the column title to only show ticked entries, then only unticked ones, then all.
- **Search for** and **Replace with:** click the column title to sort. This only changes what you see, not the order they are used in.
- **Scope:** click the column title to choose which scopes you see.
- If a filter or sorting is on, there is a small button in the column title. Click it to turn it off.
- You can't save a regular expression with a mistake in it. If one takes too long, it is stopped and the text stays as it was.

</details>

## More about Triggernometry

- **[MnFeN's description](https://github.com/FrUct1s/Triggernometry/blob/main/readme.md)** and **[wiki](https://github.com/MnFeN/Triggernometry/wiki)**, both in Chinese
- **[The original by Paissa Heavy Industries](https://github.com/paissaheavyindustries/Triggernometry)**
- **[For developers: how the changes are kept apart from the official code](https://github.com/FrUct1s/Triggernometry/blob/main/Fork/README.md)**

## License

**[MIT](https://github.com/FrUct1s/Triggernometry/blob/main/LICENSE)**, Copyright (c) 2019 Paissa Heavy Industries. Final Fantasy XIV is a trademark of Square Enix. This project is not affiliated with Square Enix.

---

Source on GitHub: **[FrUct1s/Triggernometry](https://github.com/FrUct1s/Triggernometry)** · All plugins: **[FrUct1s/Plugins](https://github.com/FrUct1s/Plugins)**
