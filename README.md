# Klarion 2.0

Klarion is a desktop sticky notes app for Windows, macOS and Linux. Pin notes beside your work, turn a selection into a checklist, or organise a collection with tags. Notes are stored on your computer. No account or network connection is needed to use the app.

![Klarion’s library with three starter notes](docs/library.png)

## Platform capabilities

**Yes** means the feature is implemented. **Varies** means support depends on the window manager or compositor. **Untested** means the shared code is included in the Mac build, but it still needs verification on a Mac.

| Capability | Windows x64 | macOS Apple Silicon and Intel | Linux x64 |
| --- | --- | --- | --- |
| Multiple desktop notes | Yes | Untested | Yes |
| Pin above other windows | Yes | Untested | Varies |
| Adjustable opacity | Yes | Untested | Varies |
| Eight paper colours, including charcoal | Yes | Untested | Yes |
| Dark mode for the library and settings | Yes | Untested | Yes |
| Tags, search, sorting and grid or list view | Yes | Untested | Yes |
| Local notes, backups and restored windows | Yes | Untested | Yes |
| Bold, italic, underline, subheadings and code | Yes | Untested | Yes |
| Bullets, numbering and clickable checkboxes | Yes | Untested | Yes |
| Invisibility during supported screen capture | Windows 10 version 2004 or later | Unavailable | Unavailable |
| Quick hide | Yes | Untested | Yes |

The 2.0 migration was exercised on Windows and Ubuntu under WSLg. Linux uses Avalonia’s [X11 backend and XWayland](https://docs.avaloniaui.net/docs/platform-specific-guides/linux) by default. Check pinning, placement and transparency on your desktop. The Mac ZIPs were checked for the requested CPU architecture, bundle metadata and executable permissions.

## Installation

Choose the download for your operating system. Each package includes its own .NET runtime.

| System | File | Installation |
| --- | --- | --- |
| Windows | `Klarion-Setup.exe` | Run setup for a Start menu entry and an optional desktop shortcut. |
| Windows portable | `Klarion.exe` | Run directly. It shares the Windows 2.0 library with the installer. |
| Mac with Apple Silicon | `Klarion-osx-arm64.zip` | Extract and move Klarion.app to Applications. |
| Mac with Intel | `Klarion-osx-x64.zip` | Extract and move Klarion.app to Applications. |
| Debian or Ubuntu | `Klarion-linux-amd64.deb` | Run `sudo apt install ./Klarion-linux-amd64.deb` to install desktop dependencies. |
| Other Linux desktops | `Klarion-linux-x86_64.AppImage` | Run `chmod +x Klarion-linux-x86_64.AppImage` and then `./Klarion-linux-x86_64.AppImage`. |

The Windows downloads are unsigned. Mac builds target macOS 14 or later. They have no Apple Developer ID signature or notarisation, so Gatekeeper may block them. Mac-native packaging also produces a DMG. Linux needs a graphical desktop, ICU, Fontconfig, X11, ICE and SM libraries. If FUSE is unavailable, the AppImage runtime also supports `--appimage-extract` followed by `./squashfs-root/AppRun`.

### Upgrading from Klarion 1.x on Windows

Quit Klarion 1.x first so its last edits are saved. Version 2 installs separately under `%LOCALAPPDATA%\Programs\Klarion 2`. When there is no 2.0 library or backup, the app copies a readable 1.x library from `%LOCALAPPDATA%\Klarion Notes\library.json`. Version 1.x keeps its own files, shortcuts and settings. Later edits in each version stay separate.

Uninstalling 2.0 keeps its library by default. Selecting the deletion option and confirming removes the 2.0 notes, preferences and backups for that Windows account. If 1.x data remains, starting 2.0 again can copy it again.

## Using Klarion

- Select **New note** or open an existing card. Drag the top bar to move a sticky and the corner grip to resize it. Click **×** to put it away without deleting it.
- The pin keeps a note above ordinary windows. The striped circle adjusts opacity from 20% to 100%. Pick a paper colour along the bottom. In Settings, choose defaults for new notes.
- Use **+** beside **All notes** to create a tag and choose its members. Select the pencil to rename a tag or remove it without deleting notes. A note can have more than one tag.
- Open **•••** on a sticky to format the body. Select existing text or start typing with a style active. Select multiple lines to turn them into a list. Press Enter to continue or press Enter on an empty item to finish.
- Click a checkbox to complete or reopen a task. Click the same list button again to remove the markers. Code uses a fixed-width font and shaded background.

![A charcoal sticky with the formatting toolbar open](docs/sticky.png)

### Keyboard shortcuts

Use Command in place of Ctrl on macOS. Shortcuts apply while a Klarion window has focus.

| Shortcut | Action |
| --- | --- |
| Ctrl+N / Ctrl+L | New note / show library |
| Ctrl+P / Ctrl+W | Pin or unpin / close sticky |
| Ctrl+F / Ctrl+, | Search / Settings in the library |
| Ctrl+B / Ctrl+I / Ctrl+U | Bold / italic / underline |
| Ctrl+Shift+H / Ctrl+Shift+C | Subheading / code |
| Ctrl+Space | Clear inline formatting |
| Ctrl+Shift+7 / 8 / 9 | Numbered list / bullets / checklist |
| Ctrl+Enter | Toggle the current task |
| Ctrl+Shift+M | Quick hide |
| Ctrl+S / Ctrl+Q | Save / quit |

### Privacy and storage

**Invisibility** calls [Windows capture exclusion](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-setwindowdisplayaffinity). The app verifies the window flag. Some recording and sharing tools can still capture protected windows. Test your recorder with a harmless note before sharing sensitive information.

**Quick hide** hides the stickies and minimises the library on demand. When you return to the library, choose **Show notes** or use the shortcut again to restore them. It does not detect recording or let you keep reading notes privately during a screen share.

Klarion saves unencrypted JSON locally and keeps the previous save as `library.json.bak`. Close the app before copying or restoring data. Back up both files privately.

| System | Library |
| --- | --- |
| Windows | `%LOCALAPPDATA%\Klarion 2\library.json` |
| macOS | `~/Library/Application Support/Klarion 2/library.json` |
| Linux | `$XDG_DATA_HOME/Klarion 2/library.json` or `~/.local/share/Klarion 2/library.json` |

## Building from source

Install the .NET 10 SDK. From the repository root, run

```sh
dotnet restore Klarion.csproj
dotnet run --project Klarion.csproj
dotnet run --project tests/Klarion.Tests.csproj
```

The tests open temporary windows on an interactive desktop and use a disposable library. Add `-- --render` to the test command to save UI previews under `build/`.

| Target | Command | Tools |
| --- | --- | --- |
| Windows | `./build.ps1 -Test -Installer` | PowerShell on Windows. The script verifies and extracts NSIS 3.13. |
| Linux | `bash packaging/linux.sh` | Bash, curl, dpkg-deb, squashfs-tools and a verified AppImage runtime |
| macOS | `python3 packaging/macos.py osx-arm64` or `python3 packaging/macos.py osx-x64` | Python 3. On a Mac, codesign and hdiutil also create an ad-hoc signed app and DMG. |

Build output stays under `build/`, `bin/`, `obj/` and `dist/`. The [desktop workflow](.github/workflows/desktop.yml) runs tests and uploads build artifacts for manual runs, matching pull requests and v2 tags. Publishing a GitHub Release is a separate step. The Linux script stops if the upstream runtime checksum changes, so verify any replacement before updating the pinned digest.

## Components and licences

The UI uses [Avalonia](https://github.com/AvaloniaUI/Avalonia) and [AvaloniaEdit](https://github.com/AvaloniaUI/AvaloniaEdit), both MIT licensed. The sticky editor applies Klarion’s formatting ranges with a custom line transformer. No commercial Avalonia editor or subscription is required.

Vollkorn, Instrument Sans and Oswald are bundled under the SIL Open Font License. See [font licences](fonts/) and [third-party notices](notices/).
