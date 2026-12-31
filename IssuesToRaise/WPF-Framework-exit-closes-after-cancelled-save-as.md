# Exiting closes the application after Save As is cancelled, and the unsaved project is lost

**Target:** [USACE-RMC/WPF-Framework](https://github.com/USACE-RMC/WPF-Framework), `src/FrameworkUI/Main Window/MainWindow.xaml.cs` (`TryPromptToSaveDirtyState`, `SaveProject`, `SaveProjectAs`, `PersistProjectExplorerLayout`). Found in 1.0.5 at commit [`7f897e1`](https://github.com/USACE-RMC/WPF-Framework/tree/7f897e107db4a25cca29127ce9d564898c5fde93), still `main` on 2026-12-31.

**Type:** data loss · **Severity:** high

**Verification:** the main case was reproduced by hand in RMC-BestFit 2.0.1 on Windows on 2026-12-31, and XGoodFit's port did the same before it was fixed. The two related cases below were found by reading the source; a test showed them in XGoodFit's port.

## Summary

A project that hasn't been saved yet (the "Blank Project" the application starts with) lives in the temporary folder, so saving it asks for a file with Save As. When the user exits, answers that they want to save, and then cancels Save As, the application closes anyway. `SaveProject` and `SaveProjectAs` return nothing, so `TryPromptToSaveDirtyState` can't tell that nothing was saved and reports that it was.

## Details and how to reproduce

1. Start RMC-BestFit and stay in the Blank Project. Right-click Input Data > New Input Data, name it, change its Unit Label and press Tab.
2. Press Alt+F4 and click **Save** in the Save Changes dialog.
3. Press Escape in Save Project As.

**Expected:** the application stays open with the project, as after Cancel in the first dialog. **Actual:** it exits. The input data isn't in the next session. (By reading, what was typed is only in a file with a random name in the temporary folder, `<guid>.bestfit`, which isn't in the recent files and which nothing tells the user about.)

It's the same when only the project itself has changed: answer **Yes** to "The project has unsaved changes. Would you like to save before closing?" and cancel Save As. The update's "The application will now close to install the update" uses the same method, and by reading would go on to install it.

Two related cases:

- **No question at all.** After something is added, moved or sorted in the Project Explorer, `PersistProjectExplorerLayout` saves the project so that the explorer's layout survives a crash. Its documentation expects that to write the layout only, but the project is marked changed by then, so `Save()` writes everything into the temporary file and clears the mark. A Blank Project with a new item therefore closes without a question unless something is edited afterwards.
- **Save As fails**, for example because the file is read-only or the disk is full. `SaveProjectAs` doesn't catch the exception, so the application ends.

## Why this is an issue and not intended behaviour

- The user has just said that they want to save. Cancelling the file dialog, for example to look something up first, isn't a decision to throw the work away; the first dialog has "Don't Save" for that.
- The method's own documentation says it exists "so dirty work is never silently lost when the process exits", and that `userSaved` is true if "project was saved".

## Where in the source

- `TryPromptToSaveDirtyState` sets `userSaved = true` before saving, and goes on whatever happens: [lines 1878-1882](https://github.com/USACE-RMC/WPF-Framework/blob/7f897e107db4a25cca29127ce9d564898c5fde93/src/FrameworkUI/Main%20Window/MainWindow.xaml.cs#L1878-L1882) and [lines 1916-1920](https://github.com/USACE-RMC/WPF-Framework/blob/7f897e107db4a25cca29127ce9d564898c5fde93/src/FrameworkUI/Main%20Window/MainWindow.xaml.cs#L1916-L1920):
  ```csharp
  if (saveElementsDialog.Result == SaveElementsDialog.DialogResultType.YesSave)
  {
      userSaved = true;
      SaveProject();
  }
  ```
- `SaveProject` hands over to Save As for a temporary project: [lines 1670-1677](https://github.com/USACE-RMC/WPF-Framework/blob/7f897e107db4a25cca29127ce9d564898c5fde93/src/FrameworkUI/Main%20Window/MainWindow.xaml.cs#L1670-L1677). `SaveProjectAs` does nothing when its dialog or a `PreviewSaveAs` handler cancels: [lines 1721-1729](https://github.com/USACE-RMC/WPF-Framework/blob/7f897e107db4a25cca29127ce9d564898c5fde93/src/FrameworkUI/Main%20Window/MainWindow.xaml.cs#L1721-L1729).
- `PersistProjectExplorerLayout` saves whatever has changed: [lines 978-980](https://github.com/USACE-RMC/WPF-Framework/blob/7f897e107db4a25cca29127ce9d564898c5fde93/src/FrameworkUI/Main%20Window/MainWindow.xaml.cs#L978-L980).
- The callers: `MainWindow_Closing`, [line 1786](https://github.com/USACE-RMC/WPF-Framework/blob/7f897e107db4a25cca29127ce9d564898c5fde93/src/FrameworkUI/Main%20Window/MainWindow.xaml.cs#L1786), and the update, [line 2717](https://github.com/USACE-RMC/WPF-Framework/blob/7f897e107db4a25cca29127ce9d564898c5fde93/src/FrameworkUI/Main%20Window/MainWindow.xaml.cs#L2717).

## Suggested fix

Have `SaveProject` and `SaveProjectAs` return whether the project was saved, and treat a cancelled Save As as Cancel:

```csharp
userSaved = SaveProject();
if (!userSaved) return false;
```

For the related cases, remember when a temporary project that has changed is saved into its temporary file, and ask on exit while that is so; and catch the exception in `SaveProjectAs`, tell the user, and return false. No file format is involved.

An application that stays open after a failed save must still be in the project's own file:

- `SaveProjectAs` changes the project's `FullFileName` and `Name` to the new file's before the last `Save()`. Put them back if that fails.
- In RMC-BestFit, `BestFitProject.Save` renames a renamed project's file, and sets `FullFileName` first: [lines 813-814](https://github.com/USACE-RMC/RMC-BestFit/blob/bfce2ddbebb8d75e6cf6e21c4fef8ecfb5058269/src/RMC.BestFit.UI/BestFitProject.cs#L813-L814). If the move fails, the next save goes into whatever file has that name, and leaves out everything that was already saved. Set it after the move.

## How XGoodFit handles it

Fixed in XGoodFit on 2026-12-31, as suggested above ([`MainWindow.axaml.cs`](https://github.com/jonklaric/XGoodFit/blob/main/src/Framework/FrameworkUI/Main%20Window/MainWindow.axaml.cs), `TryPromptToSaveDirtyState`). The related cases are fixed too: a Blank Project with a new item asks on exit, and a failed Save As shows why and keeps the project open. After a failure the project is still in its own file, also when renaming the file failed (`BestFitProject.Save`). Tests cancel Save As, or have it fail, check that the application stays open, and then save to a file and check what is in it.
