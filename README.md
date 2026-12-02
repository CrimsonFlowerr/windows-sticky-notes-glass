# Pastel Notes

Pastel Notes is a native Windows desktop widget with softly translucent notes in 19 reference-inspired pastel colors plus the original Sky option.

## Features

- **Always-on-top notes.** Drag widgets by their banner to place them anywhere on the desktop. Minimize or close a widget and reopen it from the dock.
- **Five shapes and 20 colors.** Choose Rounded, Heart, Cloud, Flower, or Pebble. The palette includes 19 reference-inspired shades plus Sky, all with a translucent glass finish. The picker previews the shapes and colors before you apply them.
- **Three templates for every shape.** Write a plain note, make a checklist, or use Daily plan to separate **Today** from **Later**. Change the shape, color, or template anytime. Switching templates preserves what you entered in each one.
- **Interactive checklists.** Add tasks with **Enter** or **+**, check them off with a glass checkbox, and remove them with **×**. The task field and controls are inset to fit each shape.
- **Central notes dock.** Startup opens the dock with all saved notes, their shapes and templates, and their open, minimized, or closed status. Untitled notes display their template and a note number.
- **Bulk actions and a recycle bin.** Select individual notes or all notes to move them to the bin. Restore recently recycled notes, permanently delete selected notes, or empty the bin. The bin retains the 20 most recently recycled notes.
- **Windows notification area.** The custom tray icon opens the dock and provides shortcuts for creating a note and quitting the app.
- **Local autosave.** Note content, checklist progress, appearance, widget positions, and recycle-bin contents save on the device.
- **High-DPI support.** Pixel-aligned text and centered vector icons keep controls readable at Windows display scaling settings.

## Run the Windows app

Download `PastelNotes.exe` from the repository’s Releases page and double-click it. The app requires 64-bit Windows with .NET Framework 4.8 or later. The EXE contains the app and its icon. There is no setup wizard to run.

## Development guide

See the [Pastel Notes development guide](DEVELOPMENT.md) for the app's design history, source map, feature walkthroughs, and verification process.

## Build from source

Run this from the project directory in PowerShell on 64-bit Windows with .NET Framework 4.8 or later.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
```

Open `build\PastelNotes.exe`, or pass `-Run` to the build script. Quit any running copy from its tray menu before launching an updated build. Use `-OutputDirectory build\release` to build alongside an existing copy.

To prepare the EXE for sharing:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1 -OutputDirectory build\release
New-Item -ItemType Directory -Force dist | Out-Null
Copy-Item .\build\release\PastelNotes.exe .\dist\PastelNotes.exe
```

Attach only `dist\PastelNotes.exe` to the release. The build folders stay out of Git.

## Use the widgets

- At startup, the **Pastel Notes** dock lists your saved notes. Select one to open it. Untitled notes use their template and note number as a name.
- Choose **New note** from the dock or **+** from a note to pick a shape, template, and color. Rounded, Heart, Cloud, Flower, and Pebble shapes each work with Note, Checklist, and Daily plan templates.
- Drag a note by its banner. Notes stay above other windows. Use the sliders icon to change the shape, template, or color. Each template keeps its contents when you switch away and back.
- Use **−** to minimize a note or **×** to close its window. Both keep the note in the dock. Use the checkboxes in the dock or **Select all**, then choose **Move selected to bin**. You can also move one note from its right-click menu. The bin keeps the last 20 recycled notes and asks for confirmation if a bulk move would exceed that limit. In the bin, use **Restore** to return a note to the list, or choose **Delete selected** or **Delete all** and confirm inside the dock.
- In a checklist, type a task and press **Enter** or select **+**. Click its glass checkbox to complete it or **×** to remove it.
- The Pastel Notes icon lives in the Windows notification area, typically under the **^** overflow arrow. Click it to reopen the dock, or right-click it to create a note or quit.

Notes, checklist progress, colors, and widget positions save automatically to `%LOCALAPPDATA%\PastelNotes\notes.xml`.
