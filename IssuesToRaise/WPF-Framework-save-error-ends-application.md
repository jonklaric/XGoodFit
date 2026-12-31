# A failure writing an existing project on Ctrl+S can end the application

**Target** — [USACE-RMC/WPF-Framework 1.0.5](https://github.com/USACE-RMC/WPF-Framework/tree/7f897e107db4a25cca29127ce9d564898c5fde93), used by RMC-BestFit 2.0.1.

**Type** — Crash and possible loss of unsaved work. **Severity** — High.

**Verification** — Reproduced in RMC-BestFit 2.0.1 on Windows on 2027-01-01. Windows Event Log recorded an unhandled SQLite exception when writing a read-only database.

## Summary

If an existing project file becomes unwritable, the Save command lets the exception reach the UI thread. The user can lose edits made since the last successful save.

## How to reproduce

1. Open a disposable copy of a project outside the temporary folder.
2. Make the copy read-only. Edit the project's description and press Tab.
3. Press Ctrl+S.

RMC-BestFit exited. The application should explain the error and keep the edit available so the user can restore write access and try again.

## Why this is a bug

The user can often fix a permission or storage problem without closing the project. An unhandled exception takes away that opportunity. The same save runs when the user answers Yes to saving on exit.

Even when only the layout has changed, [closing the project](https://github.com/USACE-RMC/WPF-Framework/blob/7f897e107db4a25cca29127ce9d564898c5fde93/src/FrameworkUI/Main%20Window/MainWindow.xaml.cs#L1645-L1651) tries the write again. That automatic save can fail for the same reason.

## Where in the source

- [MainWindow.xaml.cs, lines 1662–1706](https://github.com/USACE-RMC/WPF-Framework/blob/7f897e107db4a25cca29127ce9d564898c5fde93/src/FrameworkUI/Main%20Window/MainWindow.xaml.cs#L1662-L1706) calls `ProjectNode.Project.Save()` directly. The wait cursor resets only on normal return.
- [BestFitProject.cs, lines 818–871](https://github.com/USACE-RMC/RMC-BestFit/blob/bfce2ddbebb8d75e6cf6e21c4fef8ecfb5058269/src/RMC.BestFit.UI/BestFitProject.cs#L818-L871) closes the database in a `finally` block. Write errors propagate to the caller.

## Suggested fix

Catch save failures in the shell, clear the wait cursor, show the reason and return failure. Only record a successful save after the write has succeeded. Stop any action that depended on saving, including exit and update installation.

## How XGoodFit handles it

[`MainWindow.SaveProject`](https://github.com/jonklaric/XGoodFit/blob/main/src/Framework/FrameworkUI/Main%20Window/MainWindow.axaml.cs) reports the error in the same dialog as Save As. A test sends the shortcut, tries to save on exit, then retries. Another test makes SQLite reject an update before opening a second project and checks the original project stays open and a retry writes the edit to disk.

On Windows, both Ctrl+S and answering Yes on exit kept the edit in XGoodFit. After restoring write access and pressing Ctrl+S again, we checked the new description in the database.

If only the layout has changed, an explicit Save still reports a failure. The automatic layout write on close is optional so users can leave a read-only project without changing its permissions.
