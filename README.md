<p align="center"><img src="docs/banner.svg" alt="Solar Launcher. All your Minecraft games, mods and worlds in one beautiful place." width="100%"></p>

<p align="center">
<a href="https://github.com/meruin/Solar/releases/latest"><img src="https://img.shields.io/github/v/release/meruin/Solar?style=for-the-badge&label=Download&labelColor=5a2408&color=ff9a3c" alt="Download"></a>
<img src="https://img.shields.io/badge/Windows-10%20%2F%2011-ff9a3c?style=for-the-badge&labelColor=5a2408" alt="Windows 10 and 11">
<a href="LICENSE"><img src="https://img.shields.io/badge/Licence-GPL--3.0-e8467c?style=for-the-badge&labelColor=5a1c56" alt="Licence: GPL-3.0"></a>
</p>

Solar is a new home for Minecraft: Java Edition on Windows. Every game you make becomes its own little planet, modpacks are one click away, and there are no tables or toolbars. Signing in, Java and starting the game are done by the original, unchanged [Prism Launcher](https://prismlauncher.org) 12, which is built in. You don't need to install Prism.

**[Download for Windows](https://github.com/meruin/Solar/releases/latest)** · [Watch the 70 second tour](docs/solar-tour.mp4)

[![Tour video](docs/tour-poster.png)](docs/solar-tour.mp4)

## 🪐 Every game is a planet

Pick a name, a Minecraft version and a mod loader. The planet is made from the name, so the same name always gives the same planet. You can also use your own picture.

![Making a new game](docs/new.gif)

## 🔭 Discover

Search the mods, modpacks, resource packs and shaders on [Modrinth](https://modrinth.com). Every page has the same tidy layout: videos and pictures in one row, then the text, then the links. Click a picture to see it big and go through the rest.

![Finding a modpack](docs/discover.gif)

## 🧩 Everything about a game in one place

Turn mods on and off, check them for updates, open a world directly and look through your screenshots. When you add a mod, Solar also adds the other mods it needs.

![Mods, shaders, worlds and screenshots](docs/mods.gif)

## 🎨 Your colours

Dark, light or the same as Windows, in six colours.

![Changing the look](docs/look.gif)

## Compared with Prism Launcher

The same seven games in both. Prism's window starts smaller and is enlarged here.

![Prism Launcher and Solar side by side](docs/compare.png)

|                                                | Prism Launcher 12 | Solar |
|------------------------------------------------|:---:|:---:|
| What signs in and starts the game              | Prism | the same |
| Mods and modpacks from Modrinth                | ✅ | ✅ |
| Fabric, NeoForge, Forge and Quilt              | ✅ | ✅ |
| Checks mods for updates                        | ✅ | ✅ |
| A planet for every game                        | – | ✅ |
| "Continue playing" for your last game          | – | ✅ |
| Full-size picture viewer on mod pages          | – | ✅ |
| CurseForge and other sources                   | ✅ | in Prism's window |
| Every advanced setting                         | ✅ | the common ones, the rest in Prism's window |
| Works on macOS and Linux                       | ✅ | – |

Prism's own window is always there: **Settings → Advanced → Open**.

## Install

<img src="docs/setup.png" alt="The Solar installer" width="560">

1. Download `Solar.Setup.exe` from the [latest release](https://github.com/meruin/Solar/releases/latest) and run it. It needs 64-bit Windows 10 or 11 and no administrator rights.
2. Windows may show "Windows protected your PC", because the installer isn't signed. Choose **More info**, then **Run anyway**.
3. Sign in with the Microsoft account that owns Minecraft: Java Edition. This happens in a window of Prism, and Solar never sees your password.

Solar keeps its own games and settings. A Prism Launcher you already have is not changed, and its games are not copied over. Solar doesn't update itself, so check the releases page now and then.

This is an early version. If something doesn't work, please [open an issue](https://github.com/meruin/Solar/issues).

## What goes online

Solar has no ads and no tracking. It talks to Modrinth for mods and to Prism's list of Minecraft versions. Pictures in descriptions come from wherever their author put them, and less common sites are loaded through the picture service [wsrv.nl](https://wsrv.nl). Prism connects to Microsoft and Mojang to sign in and to get the game.

## How it works

- `ui` is the interface: plain HTML, CSS and JavaScript without a build step.
- `app` is the Windows window, the installer and the uninstaller, written in C#. It keeps the games in Prism's own format and runs Prism hidden in the background.
- `dev` has a pretend launcher for working on the interface: `node dev/serve.mjs`, then open `http://127.0.0.1:8300`.

## Build it yourself

You need Windows and two things:

1. A folder with [Prism Launcher 12.0.0](https://github.com/PrismLauncher/PrismLauncher/releases/tag/12.0.0) for Windows.
2. The unpacked [Microsoft.Web.WebView2](https://www.nuget.org/packages/Microsoft.Web.WebView2) package (it is a zip file).

```powershell
.\build.ps1 -Engine <folder with prismlauncher.exe> -WebView <folder of the WebView2 package>
```

The installer ends up in `build`.

## Credits and licence

The hard part is the work of the [Prism Launcher contributors](https://github.com/PrismLauncher/PrismLauncher) and of the MultiMC and PolyMC projects before it. Please report problems with Solar [here](https://github.com/meruin/Solar/issues) and not to them.

Solar is licensed under the [GNU GPL v3](LICENSE). The installer contains the official Prism Launcher 12.0.0 program without its updater and uninstaller (GNU GPL v3, [source code](https://github.com/PrismLauncher/PrismLauncher/tree/12.0.0)) and Microsoft's WebView2 files. Their licences are in [licenses](licenses).

Solar is not made, supported or endorsed by Prism Launcher, Modrinth, Mojang or Microsoft. Minecraft is a trademark of Microsoft Corporation, and you need your own copy of the game.

The pictures show made-up games. The mods and modpacks in them, with their icons and pictures, belong to their authors on Modrinth.
