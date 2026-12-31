# Opening a project while the Name box has the focus gives it the previous project's name, and saving then crashes

**Target:** [USACE-RMC/WPF-Framework](https://github.com/USACE-RMC/WPF-Framework), `src/FrameworkUI/Project Properties/ProjectPropertiesControl.xaml.cs` (`NameTextBox_GotFocus`, `NameTextBox_LostFocus`). Found in 1.0.5 at commit [`7f897e1`](https://github.com/USACE-RMC/WPF-Framework/tree/7f897e107db4a25cca29127ce9d564898c5fde93), still `main` on 2026-12-31.

**Type:** crash, data loss · **Severity:** high

**Verification:** reproduced by hand in RMC-BestFit 2.0.1 on Windows on 2026-12-31, and in XGoodFit's port before it was fixed.

## Summary

When the project's Name box gets the focus, it remembers the project's name and lists the names of the other projects in the folder. When it loses the focus and its name is one of those, it puts the remembered name back. If another project from the same folder was opened in between, that project's own name is on the list, so it's replaced with the name of the project before. The next save then tries to rename the project's file to the previous project's, which exists, and the application ends with an `IOException`.

## Details and how to reproduce

1. Put two projects, First and Second, in one folder. Open First, and click its Name in the project's properties without changing it.
2. Press Ctrl+Shift+O and open Second. The title bar shows Second's file, but the Project Explorer and the Name box show **First**.
3. Change the Description, press Tab and then Ctrl+S.

**Expected:** Second keeps its name and is saved. **Actual:** the application closes with "Cannot create a file when that file already exists", from `File.Move` in RMC-BestFit's `BestFitProject.Save`. The change is lost.

If First has been moved away or deleted by then, the save should go through by reading, and rename Second's file to First.

## Why this is an issue and not intended behaviour

The method's comment says what it's for: "if the name is not unique, revert the name". Nobody has entered a name here, and Second's is unique: it's on the list only because the list was made for First.

## Where in the source

- `NameTextBox_GotFocus` remembers the name and makes the list: [lines 131-145](https://github.com/USACE-RMC/WPF-Framework/blob/7f897e107db4a25cca29127ce9d564898c5fde93/src/FrameworkUI/Project%20Properties/ProjectPropertiesControl.xaml.cs#L131-L145).
- `NameTextBox_LostFocus` puts the name back, whichever project is open by then: [lines 150-154](https://github.com/USACE-RMC/WPF-Framework/blob/7f897e107db4a25cca29127ce9d564898c5fde93/src/FrameworkUI/Project%20Properties/ProjectPropertiesControl.xaml.cs#L150-L154):
  ```csharp
  if (NameTextBox.NameTextBox.IsValid == true) return;
  Project.Name = _previousName ?? string.Empty;
  ```

## Suggested fix

Remember the project's file with its name. If the project has another file when the box loses the focus, its name is that file's:

```csharp
if (Project.FullFileName != _previousFile)
{
    Project.Name = Path.GetFileNameWithoutExtension(Project.FullFileName);
    NameTextBox_GotFocus(sender, e); // lists the other names again
    return;
}
```

That covers Save As over another project in the folder too. No file format is involved.

## How XGoodFit handles it

Fixed in XGoodFit on 2026-12-31, as suggested above ([`ProjectPropertiesControl.axaml.cs`](https://github.com/jonklaric/XGoodFit/blob/main/src/Framework/FrameworkUI/Project%20Properties/ProjectPropertiesControl.axaml.cs)). A test opens another project with the focus in the Name box, clicks elsewhere, saves, and checks the name and the file.
