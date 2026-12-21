# Klarion

> [!NOTE]
> **Using macOS or Linux?** [Download Klarion 2.0 Beta 1](https://github.com/chudasmat/klarion/releases/tag/v2.0.0-beta.1) for Apple Silicon or Intel Macs, or choose the AppImage or Debian package for Linux x64. The [stable release](https://github.com/chudasmat/klarion/releases/latest) is for Windows.

Klarion is a Windows sticky notes app built with C# and WPF. Open several notes on your desktop, pin them above other windows and organise them with tags. Notes and preferences stay on your PC. The app works offline without an account.

[Download the Windows installer](https://github.com/chudasmat/klarion/releases/latest/download/Klarion-Setup.exe) · [Download the portable app](https://github.com/chudasmat/klarion/releases/latest/download/Klarion-Portable.exe)

## Build from source

Use PowerShell on 64-bit Windows with .NET Framework 4.8. From the repository root, run the following commands to build and open the app.

```powershell
.\build.ps1
.\dist\Klarion.exe
```

The build uses the .NET Framework C# compiler included with Windows. The executable embeds the icon, theme, fonts and font licences. Quit the app with **Ctrl+Q** before replacing a running build.

| Command | Result |
| --- | --- |
| `.\build.ps1` | Builds `dist\Klarion.exe` |
| `.\build.ps1 -TestOnly` | Runs tests without replacing the executable |
| `.\build.ps1 -Test -Package -Installer` | Builds and tests the app, portable ZIP and Windows installer |

The first installer build downloads [NSIS](https://nsis.sourceforge.io/Download) 3.13 and verifies the archive's SHA-256 checksum. Tests use disposable libraries and isolated installer paths. The capture test needs an unlocked interactive desktop. It briefly shows two overlapping colour swatches and samples the centre pixel without saving a screenshot.

## Repository layout

| Path | Contents |
| --- | --- |
| `src/` | Windows UI, notes, tags, local storage and capture controls |
| `fonts/` | Bundled typefaces and their licences |
| `installer/` | NSIS installer, uninstaller and packaging tests |
| `tests/` | Storage, editor, window, typography and screen capture tests |
| `tools/` | Vector mark and icon generator |

Git ignores `build/` for temporary files and `dist/` for release files. Attach `dist\Klarion-Setup.exe` to a GitHub release and publish a copy of `dist\Klarion.exe` as `Klarion-Portable.exe`. The optional `dist\Klarion-Windows.zip` contains the same executable.

## Installation and removal

Run **Klarion-Setup.exe** for a Start menu entry and an optional desktop shortcut. For portable use, download and run **Klarion-Portable.exe**.

Setup installs to `%LOCALAPPDATA%\Programs\Klarion`. To update, quit Klarion with **Ctrl+Q** and run the newer installer. The installed and portable versions share the same library for each Windows account.

To remove the app, quit Klarion, then open **Windows Settings → Apps → Installed apps → Klarion → Uninstall**. By default the library stays on your computer. Checking **Delete my notes, tags, settings and local backups** and confirming permanently deletes that account's Klarion library, including its backup, temporary and recovery files. This also removes those notes from the portable version. Silent uninstalls keep the library.

## Working with notes

- Select **New note** or click any saved note to open it on the desktop. Several notes can be open at once. Titles are optional.
- Drag the top bar to move a note. Drag an edge or the bottom-right corner to resize it.
- Select the **pin** to keep a note above ordinary windows. Use the striped circle beside it to set opacity from 20% to 100%. The colour dots change the paper.
- Click **×** on a note to put it away. The note stays in **My notes**. Use the bin to delete it.
- Closing the library leaves desktop notes open. Reopen it with the small grid on a note or by launching Klarion again. Closing the last sticky while the library is hidden brings the library back.
- **Quit Klarion** in Settings or **Ctrl+Q** closes the app. Your open stickies return the next time you launch it.

## Formatting text

Select text in a sticky's body and click **•••** beside the colour palette. The formatting bar stays open so you can combine styles. Click the same style again to turn it off. Press **Esc** to dismiss the bar.

| Control | Shortcut | Effect |
| --- | --- | --- |
| **B** | Ctrl+B | Bold |
| *I* | Ctrl+I | Italic |
| U | Ctrl+U | Underline |
| H₂ | Ctrl+Shift+H | Make a selection or the current paragraph a subheading |
| `</>` | Ctrl+Shift+C | Use a shaded monospace font for inline or multiline code |
| Bullet points | Ctrl+Shift+8 | Start a bulleted list |
| Numbered list | Ctrl+Shift+7 | Number items automatically |
| Checklist | Ctrl+Shift+9 | Add interactive checkboxes |
| Tₓ | Ctrl+Space | Clear formatting from a selection or the current paragraph |

Use a list button on the current paragraph or select several paragraphs to convert them together. Press **Enter** to continue the list or press **Enter** on an empty item to finish. Select the same list button again to remove the markers.

Click a checkbox in a sticky or press **Ctrl+Enter** on its line to mark a task done or reopen it. Checked tasks stay checked when you close the note or restart Klarion.

Formatting appears directly in the note. Paste imports plain text. Search works across formatting changes, and duplicating a note copies its styles.

## Organising notes

- Select **+** beside **All notes**, enter a tag name and check any existing notes that belong in the group. Choose **Create tag**.
- Select a tag tab to filter the library. **New note** on that tab automatically applies its tag. Search matches tag names, note titles and body text.
- Use the tag icon on a card or desktop note to assign more tags. A note can appear in several tabs. Edits appear everywhere.
- Select the pencil on the active tab to rename the tag, change its members or remove the tag. Removing a tag keeps all its notes.

## Appearance

Open the gear in the library and switch on **Dark mode** for My notes and Settings. Klarion remembers the choice. Paper colours stay independent of this setting.

Select **Charcoal**, the last of the eight colour dots, for a dark grey sticky with light text. Set **New note colour** in Settings to use it by default.

[Vollkorn](https://fonts.google.com/specimen/Vollkorn) appears in the app name and page headings. Note cards and pop-outs use [Oswald](https://fonts.google.com/specimen/Oswald) for titles and [Instrument Sans](https://fonts.google.com/specimen/Instrument+Sans) for body text. The three fonts ship under the SIL Open Font License. See the licences for [Vollkorn](fonts/Vollkorn-OFL.txt), [Oswald](fonts/Oswald-OFL.txt) and [Instrument Sans](fonts/InstrumentSans-OFL.txt).

## Invisibility

Choose the gear in the library and enable **Invisibility**. This applies to the library and all existing and future sticky windows. The crossed-out eye indicates that Invisibility is on. You can also choose the default colour, opacity and pin setting for new notes here.

Klarion uses [Windows capture exclusion](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-setwindowdisplayaffinity) on Windows 10 version 2004 or later with desktop composition enabled. Windows can omit protected windows from supported screenshots, recordings and screen shares. Some capture methods can still show notes. **Test your recorder with a harmless note before sharing sensitive information.**

## Keyboard shortcuts

| Keys | Action |
| --- | --- |
| Ctrl+N | Create a note |
| Ctrl+L | Show the library from a sticky |
| Ctrl+P | Pin or unpin the current sticky |
| Ctrl+W | Put the current sticky away |
| Ctrl+S | Save pending edits immediately from a sticky |
| Ctrl+F | Find a note in the library |
| Ctrl+, | Open or close Settings from the library |
| Esc | Leave Settings, clear search or dismiss the current note controls |
| Ctrl+Q | Quit and remember open windows |

## Local storage

Klarion automatically writes notes, formatting ranges, tags and preferences in plain text to `%LOCALAPPDATA%\Klarion Notes\library.json`. Each save replaces the file atomically and retains the previous version in `library.json.bak`. Close Klarion before restoring a manual backup. Invisibility only affects screen capture.

A fresh Windows profile starts with three built-in examples. Anyone using the same Windows account on the same PC shares that account's notes. Keep your data folder and backups private.
