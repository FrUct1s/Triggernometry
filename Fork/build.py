#!/usr/bin/env python3
"""AI declaration: Copilot. Claude (Anthropic) writes, FrUct1s plans, reviews and tests. See Fork/README.md.

Builds this fork into Fork/out: Triggernometry.dll, zh-CN.triglations.xml and UpdateManifest.xml.

  python Fork/build.py            Windows, with .NET 9 or newer and MSBuild from Visual Studio (or its Build Tools) in PATH
  python Fork/build.py --version  only prints the version

Version: the official one with the last number times 100 plus Fork/version.txt.
Official 2.4.3.1 and 1 in version.txt give 2.4.3.101. That is newer than the official
2.4.3.1 and older than the official 2.4.4.0 with this fork's changes (2.4.4.1).
"""
import argparse
import re
import shutil
import subprocess
from pathlib import Path
from xml.sax.saxutils import quoteattr

FORK = Path(__file__).resolve().parent
ROOT = FORK.parent
OUT = FORK / "out"
PROJECT = ROOT / "Source" / "TriggernometryProxy" / "TriggernometryProxy.csproj"
DOWNLOADS = "https://github.com/FrUct1s/Triggernometry/releases/download"


def fork_version():
    source = (ROOT / "Source" / "BuildVersion.cs").read_text(encoding="utf-8-sig")
    a, b, c, d = map(int, re.search(r'Value = "(\d+)\.(\d+)\.(\d+)\.(\d+)"', source).groups())
    revision = int((FORK / "version.txt").read_text())
    if not 1 <= revision <= 99:
        raise SystemExit("Fork/version.txt must be 1 to 99")
    return source, f"{a}.{b}.{c}.{d}", f"{a}.{b}.{c}.{d * 100 + revision}"


def merge_translation(target):
    """The official Chinese file plus the texts of this fork."""
    text = (ROOT / "Translations" / target.name).read_text(encoding="utf-8-sig")
    own = (FORK / "Translations" / "zh-CN.xml").read_text(encoding="utf-8")
    entries = re.findall(r"<TranslationEntry .*?/>", own)
    keys = [re.search(r'Key="(.*?)"', e).group(1) for e in entries]
    known = [k for k in keys if f'Key="{k}"' in text]
    if known:
        raise SystemExit(f"The official translation now has these too, remove them from Fork/Translations/zh-CN.xml: {known}")
    end = text.rindex("</Translations>")
    start = text.rindex("\n", 0, end) + 1
    target.write_text(text[:start] + "".join(f"    {e}\n" for e in entries) + text[start:], encoding="utf-8-sig")


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--version", action="store_true")
    args = parser.parse_args()
    source, official, version = fork_version()
    if args.version:
        print(version)
        return

    (FORK / "obj").mkdir(exist_ok=True)
    (FORK / "obj" / "BuildVersion.cs").write_text(source.replace(f'"{official}"', f'"{version}"'), encoding="utf-8")
    # Not "dotnet build": it can't read the type library of Windows Media Player, which the official code uses.
    subprocess.run(["msbuild", "-restore", str(PROJECT), "-p:Configuration=Release", "-v:minimal"], check=True)

    shutil.rmtree(OUT, ignore_errors=True)
    OUT.mkdir()
    # MnFeN's ExecuteCommand callbacks are only in the official DLL, not in the public source code.
    subprocess.run(["dotnet", "run", "--project", str(FORK / "ExecuteCommand"), "--", str(FORK / "ExecuteCommand" / "official.dll"),
                    str(PROJECT.parent / "bin" / "Release" / "Triggernometry.dll"), str(OUT / "Triggernometry.dll")], check=True)
    merge_translation(OUT / "zh-CN.triglations.xml")
    url = f"{DOWNLOADS}/v{version}"
    # The plugin reads this from the latest release to see whether there is a new version.
    (OUT / "UpdateManifest.xml").write_text(
        f"<UpdateManifest Version={quoteattr(version)}"
        f" Url={quoteattr(url + '/Triggernometry.dll')}"
        f" TranslationUrl={quoteattr(url + '/zh-CN.triglations.xml')} />\n", encoding="utf-8")
    print(f"Built {version} from the official {official} in {OUT}")


if __name__ == "__main__":
    main()
