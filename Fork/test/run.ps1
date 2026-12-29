# AI declaration: Copilot. Claude (Anthropic) writes, FrUct1s plans, reviews and tests. See Fork/README.md.
# After Fork/build.py: powershell -STA -ExecutionPolicy Bypass -File Fork/test/run.ps1
$root = Resolve-Path "$PSScriptRoot\..\.."
[Environment]::CurrentDirectory = $root
Add-Type -TypeDefinition ([IO.File]::ReadAllText("$PSScriptRoot\ForkTest.cs")) -ReferencedAssemblies System.Windows.Forms, System.Drawing, System.Core, System.Xml
[Environment]::Exit([ForkTest]::Run())
