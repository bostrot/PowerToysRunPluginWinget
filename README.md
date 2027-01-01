# Winget Plugin for PowerToys Run

Search, install, upgrade and uninstall [winget](https://github.com/microsoft/winget-cli) packages from [PowerToys Run](https://learn.microsoft.com/windows/powertoys/run).

## Requirements

| | |
| --- | --- |
| PowerToys | 0.100 or newer |
| Windows | 10 (2004) or 11, x64 or ARM64 |
| winget | Needed to install packages, not to search. Comes with Windows as *App Installer* |

For an older PowerToys use version 1.3.0 of the plugin.

## Installation

**With the script.** Run this in PowerShell. It downloads the newest release, checks its checksum, installs or updates the plugin and restarts PowerToys Run:

```powershell
irm https://raw.githubusercontent.com/bostrot/PowerToysRunPluginWinget/main/installer.ps1 | iex
```

**With the setup.** Download `winget-powertoys-...-setup.exe` from the [releases page](https://github.com/bostrot/PowerToysRunPluginWinget/releases) and run it. It needs no administrator rights. The file is not signed, so Windows may show a warning.

**By hand:**

1. Download the zip for your processor (`x64` or `arm64`) from the [releases page](https://github.com/bostrot/PowerToysRunPluginWinget/releases).
2. Close PowerToys (right-click its icon in the taskbar, then *Exit*).
3. Delete the folder `Winget` in `%LOCALAPPDATA%\Microsoft\PowerToys\PowerToys Run\Plugins` if there is one.
4. Extract the zip into `%LOCALAPPDATA%\Microsoft\PowerToys\PowerToys Run\Plugins`. This file must exist afterwards: `...\Plugins\Winget\plugin.json`.
5. Start PowerToys.

`checksums.txt` in each release has the SHA256 of every file. Compare it with `Get-FileHash <file>`.

## Usage

1. Open PowerToys Run (`Alt+Space`).
2. Type `winget` and what you are looking for: a name, a package ID or a tag.
3. Press `Enter` to install the selected package. Nothing is installed before that.

| Key | Action |
| --- | --- |
| `Enter` | Install |
| `Ctrl+I` | Install again, with the installer window |
| `Ctrl+U` | Upgrade, if there is a newer version |
| `Ctrl+D` | Uninstall, if the package is installed |

`winget` without a search text also offers to upgrade all packages.

**Silent mode** is off by default. Turn it on in *PowerToys Settings > PowerToys Run > Plugins > Winget*. Winget then runs in the background with `--silent` and accepts package and source agreements for you. You get a notification when it is done.

## If it does not work

- *Winget is not answering*: check your network connection. The list of packages comes from the winget server.
- *A package does not install*: run `winget search firefox` in a terminal. Winget asks or tells you what is missing.
- *The plugin is not in the PowerToys settings*: check the folder from step 4 above.
- Anything else: open an [issue](https://github.com/bostrot/PowerToysRunPluginWinget/issues) with your PowerToys version and the newest file from `%LOCALAPPDATA%\Microsoft\PowerToys\PowerToys Run\Logs`.

## Build

You need the [.NET 11 SDK](https://dotnet.microsoft.com/download). A copy of the PowerToys source code is not needed.

```powershell
dotnet build Winget.slnx
dotnet test --project tests/UnitTests   # needs the .NET 10 or 11 runtime, also runs on macOS and Linux
./scripts/pack.ps1                      # PowerShell 7, writes the release files to dist
```

`tests/LoadCheck` loads the packed plugin with the DLLs of an installed PowerToys. CI does this with the newest and the oldest supported release.

To release, set the same version in `Directory.Build.props` and `plugin.json` and push a tag such as `v1.4.0`. This creates a draft release with all files.

## Chat
Questions or ideas? Join the Matrix room for all bostrot projects: [#bostrot:matrix.aachen.dev](https://matrix.to/#/#bostrot:matrix.aachen.dev). Please report bugs as issues.

## License

This project is licensed under the [MIT License](LICENSE).

## Create your own PowerToys Run Plugin

I wrote an article about that in my blog which might help you to get started: [How to create a PowerToys Run plugin](https://senpai.club/how-to-create-a-powertoys-run-plugin/index.html)
