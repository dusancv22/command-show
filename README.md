# Command Show

A Rhino 8 plugin for Windows that shows the commands you run as a clean overlay in the viewport, so viewers of your tutorials and live classes can follow along.

<!-- TODO screenshot: docs/images/hero.gif
A 10 to 15 second recording, 800 to 1000 px wide, 10 to 15 fps, under 8 MB.
Run Box, then FilletEdge, then Move. Show each command name, typed values and at least one held key.
When the file is in place, replace this whole comment with:
<img src="docs/images/hero.gif" alt="Rhino viewport with the Command Show overlay naming each command as a box is drawn, filleted and moved" width="100%">
-->

## What it does

When you teach Rhino on video or on a shared screen, viewers often can't tell which command you just ran or which key you're holding. Command Show puts that information in the viewport, where they are already looking.

It's made for Rhino teachers, YouTube creators and anyone who records Rhino workflows. It came out of real teaching needs at How to Rhino, a Rhino training company.

**[Download from GitHub Releases](https://github.com/dusancv22/command-show/releases)**

## Features

- **Viewers see each command as you run it.** Its name appears in the active viewport and stays after the command ends for as long as you choose, from 0 to 30 seconds (3 by default).
- **Viewers see what you type.** Values and options typed during a command appear in a separate row under its name. You can turn this off.
- **Viewers see which keys you hold.** Ctrl, Alt, Shift and Tab appear next to the command name while you hold them during a command. You can turn this off too.
- **You can match the look of your videos.** Change the font, typeface, size, text colour, background colour and opacity, padding, corner radius, border and minimum size.
- **You can keep the overlay off your model.** Choose one of six positions along the top or bottom of the viewport, and set the margin.
- **You can check the look before you record.** The panel has a live preview, and **Show test overlay** displays a sample in the viewport.
- **You only set it up once.** Changes are saved automatically, and **Reset to defaults** restores the original settings.

## Screenshots

<!-- TODO screenshot: docs/images/settings-panel.png
The Command Show panel docked next to the viewport, about 1600 px wide, under 500 KB.
When the file is in place, replace this whole comment with:
<img src="docs/images/settings-panel.png" alt="Command Show settings panel docked next to a Rhino viewport, with the live preview at the top" width="100%">

The settings panel, docked next to the viewport.
-->

<!-- TODO screenshot: docs/images/styles.png
Three overlay styles side by side (dark pill, light, bordered), about 1600 px wide, under 500 KB.
When the file is in place, replace this whole comment with:
<img src="docs/images/styles.png" alt="Three Command Show overlay styles side by side: a dark pill, a light box and a bordered box" width="100%">

Three styles made with the settings in the panel.
-->

Screenshots will be added here.

## How it works

The plugin loads when Rhino starts and listens for commands starting and ending. While a command runs, it also tracks typed input and held keys. A controller keeps track of what to show and when to hide it. A Rhino display conduit, which is Rhino's way of drawing on top of a viewport, then draws the overlay in the active viewport.

The settings panel updates the same settings the overlay reads, so changes show up straight away. Rhino stores them with the plugin's settings.

```mermaid
flowchart LR
    commands["Rhino commands<br/>start and end"] --> controller["Overlay controller"]
    input["Typed input, held keys<br/>and mouse clicks"] --> controller
    panel["Settings panel"] --> settings["Saved settings"]
    settings --> controller
    controller --> conduit["Display conduit"]
    conduit --> viewport["Active viewport"]
```

Typed input is cleared when you press Enter, Space or Esc, when you click in a viewport, and when the command ends. Ctrl and Alt shortcuts, such as Ctrl+C, are not added to it. The plugin holds typed input in memory only to display it. It does not save it to disk or send it anywhere.

Text you type while a command is running can appear on screen. Turn off **Show typed command input** before typing anything private.

## Tech stack

| Part | Technology |
|---|---|
| Language | C# |
| Rhino API | RhinoCommon 8.0 |
| Settings panel | Eto.Forms |
| Build targets | `net7.0` and `net48` |
| Typed input and held keys | Windows `user32.dll` |

Built with AI-assisted development (Claude). Architecture, review and testing by Dusan.

## Getting started

### Install

You need Rhino 8 for Windows.

1. Download `Command_Show.rhp` from [GitHub Releases](https://github.com/dusancv22/command-show/releases).
2. Save it in a folder where it can stay. Rhino loads the plugin from that location.
3. Drag the file into an open Rhino window.
4. Run the `CommandShow` command to open the settings panel. The overlay is on by default.
5. Click **Show test overlay**, or run any other command, such as `Box`.

If Rhino can't load the file, Windows may have blocked the download. Right-click the file in File Explorer, choose **Properties**, tick **Unblock** if it appears, click **OK**, and try again.

To turn the overlay off, untick **Enable command overlay** in the panel.

### Build from source

You need Git and the .NET SDK. The build was tested on Windows with .NET SDK 9.0.101. Rhino is not needed to compile the plugin, only to run it.

```powershell
git clone https://github.com/dusancv22/command-show.git
cd command-show
dotnet build
```

The build creates two versions of the plugin:

| File | For |
|---|---|
| `bin/Debug/net7.0/Command_Show.rhp` | Rhino 8 running on .NET (the default) |
| `bin/Debug/net48/Command_Show.rhp` | Rhino 8 running on .NET Framework |

For a release build, run the command below. The files go to the same folders under `bin/Release/`.

```powershell
dotnet build -c Release
```

Two `CA1416` warnings are expected, because the panel icon uses a Windows-only API. If Rhino 8 is installed in `C:\Program Files\Rhino 8`, the build also creates a `.yak` package. If it isn't, you'll see a "Could not find Yak executable" warning, but both `.rhp` files are still built.

## Tests

There are no automated tests yet. To check a build by hand:

1. Load the `.rhp` file in Rhino, run `CommandShow`, and click **Show test overlay**. A sample command should appear in the active viewport.
2. Run `Box`, type a value and hold Shift. The command name, the typed value and the held key should all appear.
3. Change a few settings, then restart Rhino. Your settings should still be there.
4. Click **Reset to defaults**. The original settings should come back.

## Project structure

```text
Command_ShowPlugin.cs         Loads the plugin and registers the panel
Command_ShowCommand.cs        The CommandShow command, which opens the panel
CommandOverlayController.cs   Decides what the overlay shows and when it hides
CommandOverlayConduit.cs      Draws the overlay in the viewport
CommandInputCapture.cs        Reads typed input, held keys and mouse clicks
CommandOverlaySettings.cs     Default settings, limits, saving and loading
CommandShowPanel.cs           The settings panel and live preview
EmbeddedResources/            Panel icon
Properties/                   Plugin details and Visual Studio launch settings
```

## Status

The current version in the project file is 2.9.2. Everything under [Features](#features) is in the code today.

Known limits:

- **Windows only.** Typed input, held keys and the panel icon use Windows-only APIs. The plugin has not been tested on a Mac.
- **Rhino 8 only.** The plugin is built against RhinoCommon 8.0. Rhino 7 is not supported, even though there is a `net48` build.
- **One viewport at a time.** The overlay appears only in the active viewport.
- **Manual install.** The plugin is not on the Rhino Package Manager.

## License

MIT. See [LICENSE](LICENSE).

---

Built by Dusan Cvetković. I build websites and small apps for businesses. [See my Upwork profile](https://www.upwork.com/freelancers/~0179899f9004c4dd00).
