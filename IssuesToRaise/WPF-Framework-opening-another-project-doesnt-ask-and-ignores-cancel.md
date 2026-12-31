# Opening another project saves the open one's changes without asking, or loses them, and ignores Cancel

**Target:** [USACE-RMC/WPF-Framework](https://github.com/USACE-RMC/WPF-Framework), `src/FrameworkUI/Main Window/MainWindow.xaml.cs` (`OpenRecentProject`, `NewCommandBinding_Executed`, `CloseProject`, `RestoreFromBackup_Click`). Found in 1.0.5 at commit [`7f897e1`](https://github.com/USACE-RMC/WPF-Framework/tree/7f897e107db4a25cca29127ce9d564898c5fde93), still `main` on 2026-12-31.

**Type:** data loss · **Severity:** high

**Verification:** reproduced by hand in RMC-BestFit 2.0.1 on Windows on 2026-12-31 (File > Open, File > New and Tools > Restore from Backup), with the project files read afterwards. XGoodFit's port did the same in all of them before it was fixed.

## Summary

Exiting asks about unsaved changes and takes Cancel for an answer. File > New and File > Open don't, nor do a recent project or a file dropped on the window: they call `CloseProject()`, whatever has changed.

- **Changes to the project itself are saved without a question.** The user can't open another project and leave this one's file as it was.
- **Cancel is ignored.** For analyses and data with an open document, `CloseProject` does show the Save Changes dialog. On Cancel it returns early, but returns nothing, so its callers open the other project all the same. The cancelled change is lost, and the documents of the first project stay open over the second.
- **A project that hasn't been saved yet is lost.** Save in that dialog saves the changed elements into the Blank Project's temporary file, and then the other project opens. Save As never appears.
- **Tools > Restore from Backup** doesn't even call `CloseProject()`, so the open project's changes are lost without a question.

## Details and how to reproduce

The changes to the project itself:

1. Open a project, change its Description in the properties, and click in another box.
2. File > Open, and choose another project. It opens without a question, and the first file has the new description.

Cancel:

1. Open `bivariate-distribution-examples.bestfit` and open "Normal - Marginal Y" from the explorer. Change its Description and press Tab, so that its tab shows a star.
2. File > Open, choose another project, and click **Cancel** in the Save Changes dialog.

**Expected:** the first project stays open. **Actual:** the other one opens, and the change isn't in the first one's file. The Message Window fills with errors about missing input and marginals, and the next File > Open asks about "Normal - Marginal Y" again, though its project is no longer open. File > New does the same: after Cancel, the new project shows the old analysis's tab with empty axes.

The project that hasn't been saved:

1. Start RMC-BestFit and stay in the Blank Project. Add an Input Data, and change its Unit Label.
2. File > Open, choose a project, and click **Save** in the Save Changes dialog. The project opens at once, and the input data is gone.

Restore from Backup:

1. Open a project, change its Description in the properties, and click in another box.
2. Tools > Restore from Backup, and choose a `.bestfit.bak` file. The restored project opens without a question, and the first file still has the old description.

## Why this is an issue and not intended behaviour

- A dialog with a Cancel button that goes ahead anyway can't be intended. `CloseProject` does check `OpenWindows.CancelClosing` and stops closing; only its callers don't learn of it.
- Exiting asks about the same changes with `TryPromptToSaveDirtyState`, whose documentation says why: "so dirty work is never silently lost".

## Where in the source

- The callers: [`MainWindow.xaml.cs` lines 1498-1504](https://github.com/USACE-RMC/WPF-Framework/blob/7f897e107db4a25cca29127ce9d564898c5fde93/src/FrameworkUI/Main%20Window/MainWindow.xaml.cs#L1498-L1504) (New) and [lines 1554-1555](https://github.com/USACE-RMC/WPF-Framework/blob/7f897e107db4a25cca29127ce9d564898c5fde93/src/FrameworkUI/Main%20Window/MainWindow.xaml.cs#L1554-L1555) (Open, recent projects, and files dropped on the window):
  ```csharp
  CloseProject();
  OpenProject(fullFileName);
  ```
- `CloseProject`'s early return, [lines 1625-1631](https://github.com/USACE-RMC/WPF-Framework/blob/7f897e107db4a25cca29127ce9d564898c5fde93/src/FrameworkUI/Main%20Window/MainWindow.xaml.cs#L1625-L1631), and its save, [lines 1648-1650](https://github.com/USACE-RMC/WPF-Framework/blob/7f897e107db4a25cca29127ce9d564898c5fde93/src/FrameworkUI/Main%20Window/MainWindow.xaml.cs#L1648-L1650).
- Only elements with an open document are asked about: [`OpenWindows.cs` lines 227-250](https://github.com/USACE-RMC/WPF-Framework/blob/7f897e107db4a25cca29127ce9d564898c5fde93/src/FrameworkUI/Windows%20Menu/OpenWindows.cs#L227-L250).
- Restore from Backup: [`MainWindow.xaml.cs` lines 2537-2540](https://github.com/USACE-RMC/WPF-Framework/blob/7f897e107db4a25cca29127ce9d564898c5fde93/src/FrameworkUI/Main%20Window/MainWindow.xaml.cs#L2537-L2540). `OpenProject` closes the open project without saving it, [line 1577](https://github.com/USACE-RMC/WPF-Framework/blob/7f897e107db4a25cca29127ce9d564898c5fde93/src/FrameworkUI/Main%20Window/MainWindow.xaml.cs#L1577).

## Suggested fix

In the three places, ask as on exit before closing:

```csharp
if (!TryPromptToSaveDirtyState(out _, out bool discardChanges)) return;
CloseProject(discardChanges);
```

`CloseProject` then needn't ask again: elements that Don't Save reads back from an older file can count as changed at once, and would be asked about twice. `discardChanges` skips the save in `CloseProject` after a No, which exiting needs too ([its own report](WPF-Framework-no-on-exit-still-saves-the-project.md)). For a project that hasn't been saved yet, a cancelled Save As has to count as Cancel ([report](WPF-Framework-exit-closes-after-cancelled-save-as.md)); and the answer can write to the other project's file. So File > New, which asks for its file first, has to refuse that file if the open project has just been saved in it, and Restore from Backup should read the backup before it asks and write the copy afterwards: Save As deletes the open project's own backup (put it back if it isn't restored in the end), and could be told to write over the copy. No file format is involved.

## How XGoodFit handles it

Fixed in XGoodFit on 2026-12-31, as suggested above ([`MainWindow.axaml.cs`](https://github.com/jonklaric/XGoodFit/blob/main/src/Framework/FrameworkUI/Main%20Window/MainWindow.axaml.cs), `OpenRecentProject`). Tests open another project from the recent ones (File > Open, a dropped file and a file opened from the desktop run the same code), with File > New and with Restore from Backup. Cancel keeps the project, its document and its changes; No leaves its file as it was; Yes saves it first; and without changes there's no question.
