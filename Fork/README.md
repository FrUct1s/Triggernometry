# How this fork is kept apart from the official code

AI (Copilot): Claude writes most of the code, and FrUct1s plans, reviews and tests. Images/Icons are generated.

Everything of this fork is in files that the official version doesn't have:

| | |
|---|---|
| `Fork/Code` | the code, as additions to the official classes |
| `Fork/Translations` | Chinese texts, added to the official file when building |
| `Fork/ExecuteCommand` | adds MnFeN's `ExecuteCommand` callbacks when building, see below |
| `Fork/version.txt`, `Fork/changelog.md` | the fork's own number and the text of the next release |
| `Fork/build.py`, `Fork/test` | builds the plugin, and tries out all changes without ACT |
| `Source/Directory.Build.targets` | makes the official project include `Fork/Code` |
| `.github` | page, website and automatic builds |

The official files only have these lines, each marked with `// Fork`:

| File in `Source/Triggernometry` | Line | For |
|---|---|---|
| `Core/Configuration.cs` | `partial class Substitution` | on/off and regex per substitution |
| `Core/Configuration.cs` | `ReplaceExtended` | uses them |
| `UI/Forms/SubstitutionForm.cs` | `AddRegexOption` | check box in the edit window |
| `UI/Forms/ConfigurationForm2.cs` | `ExtendSubstitutionList` | columns, buttons, sorting, filtering |
| `UI/Forms/ConfigurationForm2.cs` | `LoadExtendedSubstitutions` | fills the list |
| `Core/RealPlugin/RealPlugin.cs` | `RestoreLanguage` | instead of always Chinese |
| `Core/RealPlugin/RealPlugin.I18n.cs` | `RememberLanguage` | also remembers English |
| `Core/RealPlugin/RealPlugin.CN.cs` | `UseForkUpdates` | update address of this fork |
| `Core/RealPlugin/RealPlugin.Update.cs` | `AskBeforeUpdate` | asks instead of installing |

`git grep "// Fork" Source` lists them.

## ExecuteCommand

MnFeN's callbacks around `ExecuteCommand` for PostNamazu are in the official DLL, but not in the public source code. `Fork/ExecuteCommand` holds that official DLL (`official.dll`) and a small tool that copies the three types unchanged into our build. It stops if they no longer fit our code.

`update.yml` also fetches the newest official DLL. It can appear later than the source code: 2.4.3.0 was still the newest DLL when the source code was at 2.4.3.1.

## Branches

- `new`: an exact copy of the official code, nothing else.
- `testing`: official code plus this fork. Gets new versions first, published as pre-releases.
- `main`: what everyone gets.

## A new official version

`.github/workflows/update.yml` looks for one every day. It merges it into `testing`, builds and tests it, and publishes a testing version. Merging `testing` into `main` turns exactly that build into the release.

If MnFeN changed a line right next to one of ours, the merge stops with an error that names the file. Then by hand:

```
git switch testing
git pull https://github.com/MnFeN/Triggernometry new
```

Keep the official change, put our line from the table back in, commit and push. If MnFeN takes over one of our changes, remove its file in `Fork/Code` and its lines instead.

## A change of our own

Change `Fork/Code`, raise `Fork/version.txt`, write `Fork/changelog.md` and push to `testing`.

The version is the official one with the last number times 100 plus `version.txt`: official 2.4.3.1 and 1 give 2.4.3.101.

## Build it yourself

Windows with Python, .NET 9 or newer and Visual Studio or its Build Tools, in a developer prompt:

```
python Fork/build.py
powershell -STA -ExecutionPolicy Bypass -File Fork/test/run.ps1
```

The result is in `Fork/out`.
