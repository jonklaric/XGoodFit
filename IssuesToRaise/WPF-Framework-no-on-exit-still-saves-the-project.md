# Answering No to saving on exit saves the project anyway

**Target:** [USACE-RMC/WPF-Framework](https://github.com/USACE-RMC/WPF-Framework), `src/FrameworkUI/Main Window/MainWindow.xaml.cs` (`MainWindow_Closing`, `CloseProject`). Found in 1.0.5 at commit [`7f897e1`](https://github.com/USACE-RMC/WPF-Framework/tree/7f897e107db4a25cca29127ce9d564898c5fde93), still `main` on 2026-12-31.

**Type:** data loss · **Severity:** medium

**Verification:** reproduced by hand in RMC-BestFit 2.0.1 on Windows on 2026-12-31, after No and after Don't Save, with the project file read afterwards. XGoodFit's port did the same before it was fixed.

## Summary

When only the project itself has changed, for example its description, exiting asks "The project has unsaved changes. Would you like to save before closing?" After **No**, `MainWindow_Closing` calls `CloseProject()`, which saves any project that is still marked changed. So No and Yes do the same: the file is overwritten with the changes the user just refused.

## Details and how to reproduce

1. Open a project, change its Description in the properties, and click in another box.
2. Exit, and answer **No**.
3. Open the project again. **Expected:** the old description. **Actual:** the new one.

After **Don't Save** in the Save Changes dialog, which lists the changed analyses and data, those are read back from the file as they should be. But the project's own changes made in the same session are saved then too.

## Why this is an issue and not intended behaviour

The question offers Yes, No and Cancel, and No has no other meaning than not saving. `CloseProject`'s save is there for the window layout: its comment says "Only call Save() if something actually needs to be persisted".

## Where in the source

- The answer: [`MainWindow.xaml.cs` lines 1921-1924](https://github.com/USACE-RMC/WPF-Framework/blob/7f897e107db4a25cca29127ce9d564898c5fde93/src/FrameworkUI/Main%20Window/MainWindow.xaml.cs#L1921-L1924), which only sets `userSaved = false`.
- `MainWindow_Closing` goes on to `CloseProject()`: [line 1816](https://github.com/USACE-RMC/WPF-Framework/blob/7f897e107db4a25cca29127ce9d564898c5fde93/src/FrameworkUI/Main%20Window/MainWindow.xaml.cs#L1816).
- `CloseProject` saves: [lines 1648-1650](https://github.com/USACE-RMC/WPF-Framework/blob/7f897e107db4a25cca29127ce9d564898c5fde93/src/FrameworkUI/Main%20Window/MainWindow.xaml.cs#L1648-L1650):
  ```csharp
  if (ProjectNode.Project.IsDirty || ProjectNode.Project.LayoutDirty)
      ProjectNode.Project.Save();
  ```

## Suggested fix

Have `TryPromptToSaveDirtyState` say that the user answered No or Don't Save, pass that on to `CloseProject`, and don't save then:

```csharp
if (!discardChanges && (ProjectNode.Project.IsDirty || ProjectNode.Project.LayoutDirty))
    ProjectNode.Project.Save();
```

After that, Don't Save in the Save Changes dialog also discards the project's own changes, which the dialog doesn't list. So its text should say that it's about the whole project, for example "Save all changes to the project, including these items?"

A session's window layout isn't kept after a No, because `Save()` can't write the layout alone while the project is marked changed, and No should leave the file alone. No file format is involved.

## How XGoodFit handles it

Fixed in XGoodFit on 2026-12-31, as suggested above ([`MainWindow.axaml.cs`](https://github.com/jonklaric/XGoodFit/blob/main/src/Framework/FrameworkUI/Main%20Window/MainWindow.axaml.cs), `CloseProject`). Tests change a project's description and answer No, or change an item's too and answer Don't Save, and check that the file still has the old ones.
