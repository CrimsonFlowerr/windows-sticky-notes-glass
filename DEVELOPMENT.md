# Pastel Notes development guide

Pastel Notes is a C# desktop application for Windows. It displays individual notes as small, always-on-top windows and uses a central dock to manage the collection. This guide covers how the app evolved, what each source file does, and how a click or keystroke makes its way from the screen to the saved notes file.

## Contents

1. [How the application evolved](#how-the-application-evolved)
2. [Architecture and source map](#architecture-and-source-map)
3. [Startup, the tray, and window behavior](#startup-the-tray-and-window-behavior)
4. [Notes, templates, and the picker](#notes-templates-and-the-picker)
5. [Shapes, colors, and rendering](#shapes-colors-and-rendering)
6. [Dock selection and the recycle bin](#dock-selection-and-the-recycle-bin)
7. [Local storage and compatibility](#local-storage-and-compatibility)
8. [Building, releasing, and verifying the app](#building-releasing-and-verifying-the-app)
9. [Where to make common changes](#where-to-make-common-changes)

## How the application evolved

| Stage | What changed and why |
| --- | --- |
| First desktop widget | The initial version proved the core idea with an always-on-top note, a compact banner, a translucent pastel surface, and a local save file. Rounded notes, hearts, and checklists were initially choices in one menu. Minimizing used the Windows taskbar, and startup reopened saved widgets. |
| Central dock and tray | Startup changed to open the dock by itself so a saved collection could be browsed without covering the desktop. The tray icon became the place to reopen the dock. Minimizing and closing a widget became distinct operations. Both kept the saved note available in the dock. |
| Independent shapes and templates | The original combined choice became separate shape, template, and color settings. Cloud, Flower, and Pebble joined Rounded and Heart. Daily plan joined the plain note and checklist. A visual picker replaced the shape menu, and the checklist gained a glass checkbox. |
| Reference palette and rendering | The palette took its cues from the 19 reference swatches and retained Sky. The first adaptation was deliberately subdued. Later feedback led to richer saturation while keeping the translucent surface. High-DPI support and more deliberate placement of the toolbar improved text and control alignment. |
| Recycle bin and batch actions | A separate delete dialog gave way to confirmation inside the dock. The bin added recovery for the 20 most recently recycled notes, then gained selection, batch moves, selected deletion, and empty-bin controls. |
| Layout and icon refinements | The heart grew to give the lower Daily plan field more writing space. All shapes were later enlarged by about 8%, and the checklist composer moved farther inside each outline. The final alignment pass centered vector icons, including the checklist’s remove symbol, and the small shape previews. |
| Distribution | The build produced a standalone Windows EXE with an embedded icon. Git tracks the source and documentation, while the compiled EXE can be shared as a release asset. |

The stages above describe the development iterations. The first Git commit already contained the completed application, so the earlier prototypes are part of the development history described here.

## Architecture and source map

WPF, or Windows Presentation Foundation, supplies the windows, controls, and vector drawing. The build uses the compiler shipped with .NET Framework 4.x because the development environment had that compiler and WPF assemblies available. The code creates WPF controls directly in C#. A control's appearance comes from shared helpers and control templates, which describe the visual pieces WPF draws for a button or checkbox.

The app follows a simple event-driven pattern. A click, text edit, or window move runs a handler. The handler updates a `Note` object, refreshes any relevant parts of the interface, and tells `Notebook` to schedule a save. Both the dock and an open widget work with the same in-memory note object.

```mermaid
flowchart LR
    Tray["Windows tray icon"] --> App["Notebook application"]
    App --> Dock["DockWindow"]
    App --> Widget["NoteWindow"]
    Dock --> Picker["NotePicker"]
    Widget --> Picker
    Dock --> App
    Widget --> Model["Note and CheckItem data"]
    App --> Model
    Model --> Save["notes.xml via Notebook.Save"]
    Glass["Glass and NoteShape"] --> Dock
    Glass --> Widget
    Glass --> Picker
```

| File | Responsibility | Start reading here |
| --- | --- | --- |
| [PastelNotes.cs](PastelNotes.cs) | Saved data classes, startup, tray, live window tracking, note actions, and persistence. | `Note`, `CheckItem`, and `Notebook.Main()` |
| [Windows.cs](Windows.cs) | The central dock and the individual note windows. Wires buttons and inputs to app actions. | `DockWindow.Refresh()` and `NoteWindow.Rebuild()` |
| [Glass.cs](Glass.cs) | Shape outlines, palette, text and control styling, vector icons, and the visual picker. | `NoteShape.All`, `Glass.Surface()`, and `NotePicker.Show()` |
| [build.ps1](build.ps1) | Compiles the three C# files into a Windows GUI executable and optionally launches it. | The compiler call and the `-Run` option |
| [make-icon.ps1](make-icon.ps1) | Draws the note-and-heart app icon in several sizes and packages them into an ICO file. | The drawing loop and the final icon writer |
| [app.manifest](app.manifest) | Declares Windows DPI awareness so the app can respond to display scaling. | The `dpiAwareness` setting |
| [.gitignore](.gitignore) and [README.md](README.md) | Keep generated files out of Git and explain how to run, build, and distribute the app. | The `build/` and `dist/` rules and the README build instructions |

## Startup, the tray, and window behavior

1. **Windows starts `Notebook.Main()`.** The entry point runs on a WPF-compatible UI thread marked with `STAThread`. A named mutex, a Windows synchronization object, identifies the first running copy. If another copy is launched, it signals a named event and exits. The original copy receives the signal and queues `ShowDock()` on its UI thread.
2. **`OnStartup()` loads the notes.** It reads the XML, fills in missing fields from earlier versions, extracts the icon embedded in the EXE, and creates the Windows Forms `NotifyIcon`. WPF handles the windows. Windows Forms supplies the notification-area icon and tray menu.
3. **`ShowDock()` displays the collection.** The dock is created as needed and refreshed from the loaded notes. Selecting a row calls `Notebook.Open(note)`. That method looks for an existing `NoteWindow` in the window dictionary, creates one if needed, then shows and activates it.
4. **Widget visibility changes independently of note data.** The widget's **−** button calls `Notebook.Minimize()`, which hides the window and keeps it in the dictionary. The **×** button closes the window, and its `Closed` handler removes the window from the dictionary. The note remains in memory and on disk in either case.

`Notebook.Status()` derives the dock label from the dictionary. A visible window is **Open**, a hidden window is **Minimized**, and an absent window is **Closed**. These are states of the running app. After restart, saved notes appear closed until opened.

`Glass.SetWindow()` makes the windows borderless and transparent and hides their taskbar buttons. The `NoteWindow` constructor sets `Topmost = true` so widgets remain above ordinary windows. `Glass.Drag()` calls WPF's `DragMove()` from the note surface or banner. When the location changes, the window copies its coordinates to the note and schedules a save. `Notebook.Create()` staggers new widgets near the edge of the work area when no position was supplied. `NoteWindow.Place()` checks saved coordinates against the virtual desktop before applying them.

Closing or hiding the dock leaves the app available from the tray. **Quit Pastel Notes** invokes WPF shutdown, which saves pending changes and disposes of the tray objects. Windows controls whether the icon appears directly beside the clock or in the hidden-icons overflow.

## Notes, templates, and the picker

### What a note stores

| Field on `Note` | Purpose |
| --- | --- |
| `Title` and `Number` | The user's title and the number used for untitled labels. `DisplayTitle` generates a label such as “Untitled checklist 3” when the title is blank. |
| `Shape`, `Mode`, and `Tone` | The outline, current template, and index into the color palette. Each can change independently. |
| `Text`, `Items`, `Today`, and `Later` | The content of all three templates. `Items` is a list of `CheckItem` objects. Each item stores its text and a `Done` flag. |
| `Left` and `Top` | The widget's saved position. Newly constructed note data starts with unset coordinates. |
| `DeletedAt` | A timestamp when the note is in the recycle bin. An empty value places it in the active collection. |
| `Kind` | The older combined type field retained for importing notes saved by the first version. |

### Creating and customizing a note

The dock's **New note** and the widget's **+** both open `NotePicker.Show()` with Rounded, Note, and Rose selected by default. The picker holds the draft shape, mode, and tone in local variables. Shape previews change as colors are selected. When **Create note** is clicked, the picker calls the action provided by the caller with the three selected values. `Notebook.Create()` stores the new note, opens its widget, and schedules a save.

The sliders button opens the same picker with the current note's settings. **Apply changes** updates `Shape`, `Mode`, and `Tone`. `NoteWindow.Rebuild()` then recreates the window contents using those settings. Because the note retains the underlying data for every template, switching from a checklist to Daily plan and back brings the same checklist back.

### Editing and saving content

`NoteWindow.Rebuild()` chooses the content view with a switch on `note.Mode`. Plain notes use a multiline editor bound through a `TextChanged` handler to `note.Text`. Daily plan builds two editors through `PlanField()`, each with a handler that updates its own property. The heart gives **Later** a larger share of the available height. `Editor()` creates the text control and `Field()` adds a placeholder that disappears as the user types. The title editor also refreshes the dock so the new title appears there.

A checklist task follows this path through the code.

1. `NoteWindow.Checklist()` makes the scrollable list and the bottom input area. Pressing **Enter** and clicking **+** call the same local submit action.
2. The action trims the text, skips blank submissions, adds a `CheckItem` to `note.Items`, and calls `AddRow()` to display it. It then clears and refocuses the input, scrolls to the new item, and calls `Notebook.Changed()`.
3. `AddRow()` connects the checkbox to `item.Done` and applies a strikethrough when checked. The remove button drops the item from both the data list and the visible rows. Both actions schedule a save.

## Shapes, colors, and rendering

**Outlines and safe areas.** `NoteShape.All` defines five shapes with a WPF geometry, a window size, and an inset for the content. Rounded uses a rounded rectangle. The other shapes use path geometry made from curves. The shared scale factor is `1.08`. Heart starts with larger base dimensions to leave room for writing. `NoteWindow.Rebuild()` layers a filled outline, a sheen drawn over the same outline, and the editor layout inside the inset. It centers the toolbar on Heart, Cloud, and Flower and aligns it to the right on Rounded and Pebble. The checklist input has a separate bottom inset, with more room on Pebble's sloping side.

**Glass and color.** `Glass.Palette` stores the named base colors. `Glass.Surface()` transforms the chosen hue into a three-stop diagonal gradient. `Pastel()` mixes the hue toward a warm neutral, and `VibrantChannel()` increases the difference between the color channels and their weighted lightness. That gives the surface richer color while lifting darker shades to keep dark text legible. The alpha values on the gradient stops provide slight transparency. The effect comes from these gradients, translucency, and the sheen overlay. The desktop shows through the translucent areas.

**Text and symbols.** `Glass.ConfigureText()` sets WPF's display-oriented text formatting, grayscale rendering, and layout rounding. The manifest requests per-monitor DPI awareness. `Glass.CenteredGeometry()` uses the outline's actual bounds to center each icon in its drawing area. `IconButton()` gives compact glyphs their own padding and rounding settings so text-oriented layout does not shift them. `CheckTemplate()` centers the vector tick inside its box, and `Preview()` scales and centers the same note geometry used for the full-size shape. Controls also have accessible names so the small symbols can be identified through Windows accessibility tools.

## Dock selection and the recycle bin

`DockWindow.Refresh()` builds the current list from either `Notebook.Notes` or `Notebook.Recycled`. The two views filter the same collection by `DeletedAt`. Checkbox selection is held in the dock's `HashSet<Note>`, which records each selected note once. Refresh intersects that set with the currently visible notes. Changing views clears the selection. `UpdateSelectionActions()` updates the action labels, count, and enabled states.

| User action | UI code | Effect on stored data |
| --- | --- | --- |
| Move one note to the bin | Active row's context menu in `DockWindow.Refresh()` | `Notebook.Recycle()` timestamps the note and closes its widget if present. |
| Move selected notes | `DockWindow.RecycleSelected()` | Passes the selected notes as one batch. If that move would exceed the bin limit, the dock asks for confirmation first. |
| Restore a note | **Restore** in `DockWindow.AddRecycledRow()` | `Notebook.Restore()` clears the timestamp and returns the note to the active list. |
| Permanently delete one, selected notes, or all | `DockWindow.ConfirmPermanentDeletion()` | After confirmation, `Notebook.DeletePermanently()` removes the specified notes that are still in the bin. |

`Notebook.Recycle()` enforces the 20-note limit after adding a batch. It orders recycled entries by deletion time, then by note number for timestamp ties, and drops the entries beyond the limit. The limit applies to single-note moves too. `DockWindow.ConfirmAction()` shows the prompt as an overlay in the existing window. It disables the underlying dock controls during the prompt and supports cancellation with **Escape**.

## Local storage and compatibility

The app stores the collection at `%LOCALAPPDATA%\PastelNotes\notes.xml`. `Notebook.ReadNotes()` uses `XmlSerializer` to turn the file into a `List<Note>`. A missing file or folder starts an empty collection. If the saved file cannot be read for another reason, startup shows the location and error and exits, leaving the saved file in place.

`Notebook.Changed()` restarts a 400 ms dispatcher timer. This groups quick edits into a single save after typing or dragging pauses. `Save()` writes the complete list, including recycled notes, to a temporary file and flushes it before replacing the previous file. On the first save it moves the temporary file into place. Normal application exit and Windows session-ending handling flush a pending save. The note list and its windows are managed on the UI thread.

The first version used `Kind` to describe a type such as Heart or Checklist. Current startup fills in missing values for `Shape` and `Mode` from that field and assigns numbers to older notes that lack them. `ShouldSerializeKind()` keeps the old field out of new saves, and `DisplayTitle` is computed from the saved title, mode, and number. Because a saved tone is a palette **index**, changing the order of existing entries can change the color of users' saved notes. Add new shades at the end unless the save format is also migrated.

## Building, releasing, and verifying the app

### Build and release

From the repository directory on 64-bit Windows with .NET Framework 4.8 or later, use PowerShell to build the EXE.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
```

`build.ps1` locates the .NET Framework C# compiler, runs `make-icon.ps1`, and passes the source files and framework references to the compiler. The `/target:winexe` option builds a Windows GUI program. The icon and DPI manifest are embedded in the EXE. The build script accepts `-Run` to launch the result and `-OutputDirectory` to put a new build alongside an existing one.

The [README](README.md#build-from-source) gives the commands to copy the distributable to `dist\PastelNotes.exe`. Attach that EXE to a GitHub release for a tag such as `v1.0.0`. The ICO is a build input, and the EXE carries its own icon. The generated `build/` and `dist/` directories are ignored by Git. Each user's notes stay in their own Windows profile when the EXE is copied or shared.

### How changes were checked

Development combined a clean compile, rendered screenshots, and PowerShell smoke checks. The smoke checks loaded the built application with temporary note data and exercised the WPF controls. The scripts and screenshots generated during development stayed in the ignored build folder.

| Area | Checks performed during development |
| --- | --- |
| Startup and saved data | Dock-only startup, loading earlier note formats, and persisted title, color, template, text, and checklist changes. |
| Widget and template behavior | Creating notes through the picker, minimizing, closing and reopening from the dock, adding and removing tasks on all five shapes, and keeping task data when switching templates. |
| Visual layout | All five checklist input areas checked against their outlines, symbol centering checked within control bounds, and representative renders reviewed at standard and higher scale. |
| Recycle bin | Restore, the 20-note retention limit, bulk moves, selected deletion, emptying the bin, and cancelling in-dock confirmation. |
| Distribution | The packaged EXE loaded and exercised in the smoke check with temporary notes. |

A useful manual walkthrough after a change is to create a heart checklist, add and complete a task, switch templates and back, then minimize and reopen the note. Move it to the bin and restore it. Finally, quit from the tray and reopen the app to verify that the dock restores the saved collection and the task keeps its checked state.

## Where to make common changes

| Change | Start here | Check afterward |
| --- | --- | --- |
| Add a pastel shade | `Glass.Palette` in [Glass.cs](Glass.cs) | Append the shade to preserve existing indexes. Check how its gradient looks in the picker and the widget. |
| Add or resize a shape | `NoteShape.All` in [Glass.cs](Glass.cs) | Check its toolbar, title, checklist input, and preview. Review `Rebuild()` and `Checklist()` if the new outline needs its own layout. |
| Add a template | `Glass.Modes`, the `Note` data model, and the mode switch in `NoteWindow.Rebuild()` | Give it its own saved data as needed. Check switching templates, reopening the app, and reading older note files. |
| Change what a note button does | The event handlers in `NoteWindow.Rebuild()` or `AddRow()` in [Windows.cs](Windows.cs) | Check the visible widget and the resulting data update. Shared icon changes start with `Glass.IconButton()`. |
| Change recycle retention | `Notebook.RecycleCapacity` and `Notebook.Recycle()` in [PastelNotes.cs](PastelNotes.cs) | Check the bulk confirmation text in `DockWindow.RecycleSelected()` and update documented limits. |
| Change the app icon or packaging | [make-icon.ps1](make-icon.ps1), [app.manifest](app.manifest), and [build.ps1](build.ps1) | Rebuild and check the icon in Explorer and in the tray, then verify the distributed EXE. |
