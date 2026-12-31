# After undoing a bivariate model change, the next X-Y edit is lost, and ending it with Enter closes the application

**Target:** [USACE-RMC/RMC-BestFit](https://github.com/USACE-RMC/RMC-BestFit), `src/RMC.BestFit.UI/Elements/BivariateAnalysis/BivariateAnalysis.cs` (`RestoreModelFromSnapshot`). Found in 2.0.1 at commit [`bfce2dd`](https://github.com/USACE-RMC/RMC-BestFit/tree/bfce2ddbebb8d75e6cf6e21c4fef8ecfb5058269), still `main` on 2026-10-31.

**Type:** crash, data loss · **Severity:** high

**Verification:** reproduced on 2026-12-31 in upstream's own application, built from this commit and hosted off-screen (the real panel, editor and key events). By hand in the running application the same day, typing a value and pressing Enter after the undo closed it both times it was tried, and Windows' event log has the exception below. Without the undo the same edits were kept.

Related: [A bivariate analysis's X-Y ordinates are lost when its project is reopened](RMC-BestFit-bivariate-xy-ordinates-not-reloaded.md). The same mistake makes the undo itself reset the whole X-Y table, which is the larger loss.

## Summary

Undoing or redoing a change to a bivariate analysis's model (its copula, estimation method, parameters or priors) rebuilds the inner analysis from XML, which gives it a new `XYOrdinates` list. `RestoreModelFromSnapshot` raises property changes for the distribution, the Bayesian analysis, `IsEstimated` and the results, but not for `XYOrdinates`. The properties panel's Output tab stays bound to the old list, so the next edit made there changes a list the analysis no longer uses. The value is lost, without an undo step or a message. If the edit is ended with Enter, an `ArgumentOutOfRangeException` goes unhandled as well: the application closes, and all changes since the last save are lost.

Ended in another way, that first edit makes the panel bind to the new list, so later edits work. If the first edit adds a row, the grid and the model are left with different numbers of rows, and the next Add Row throws.

## Details and how to reproduce

1. Open a bivariate analysis and its properties panel.
2. Change the copula type, then undo.
3. On the Output tab, type a value in an X-Y row and press Enter.
4. Expected: the value is in the grid, the analysis and the saved project. Actual: the application closes.

| How the first edit after the undo ends | What happens |
|---|---|
| Enter | the application closes |
| Tab, leaving the row, or pasting the value | the value vanishes from the grid and isn't in the analysis; entering it again works |

```
System.ArgumentOutOfRangeException: index ('-1') must be a non-negative value. (Parameter 'index')
   at System.Windows.Controls.DataGridCellsPanel.BringIndexIntoView(Int32 index)
   at System.Windows.Controls.DataGrid.ScrollCellIntoView(ItemInfo info, DataGridColumn column)
   at System.Windows.Controls.DataGrid.OnEnterKeyDown(KeyEventArgs e)
```

Enter first commits the edit. The commit makes the panel bind to the new list, and the editor then sets its grid's `ItemsSource` again, which generates new columns. When the grid goes on to scroll to the column the edit was in, that column is no longer in the grid and its display index is −1.

What the grid and the model held in the shipped "AMH Copula" analysis (one row), when the values were set through the row items the grid binds to:

```
after Undo: undo=0 []; editor bound to the model's list: False
typed 5 in row 1's X: grid shows [0, 0]; model [0, 0]; undo=0 []; editor bound to the model's list: True
typed 6 in row 1's X: grid shows [6, 0]; model [6, 0]; undo=1 [Edit XY ordinates]
```

Without the copula change and undo, the first value is kept (`typed 5 …: grid shows [5, 0]; model [5, 0]; undo=1`).

Adding a row as the first edit can end in a crash too. The grid then shows two rows for the model's one, and the next **Add Row** throws, because the grid asks for the row to be inserted at its own row count:

```
added a row: grid shows [0, 0 | 0, 0]; model [0, 0]; undo=0 []
adding a row threw ArgumentOutOfRangeException: Index was out of range. … (Parameter 'index')
```

`App.xaml.cs` handles only a clipboard error among the exceptions that reach the dispatcher, so in the application this one would close it. (The test called the grid's `AddRows`, so the application closing wasn't seen. Typing values between the two adds made no difference.)

Why only the first edit is lost: the old list keeps the element's `XYOrdinates_CollectionChanged` subscription, which `RestoreModelFromSnapshot` doesn't remove. So the edit still runs the element's handler. The handler validates and reprocesses the inner analysis's new, unedited list, finds nothing to record for undo, and then raises `XYOrdinates`, which makes the panel bind to the new list.

## Why this is an issue and not intended behaviour

`XYOrdinates` is a pass-through to `_innerAnalysis.XYOrdinates`, so replacing `_innerAnalysis` changes its value, and bindings need to be told. The method already notifies the other pass-through properties it replaces, so `XYOrdinates` looks like an oversight.

## Where in the source

- `RestoreModelFromSnapshot`, [`src/RMC.BestFit.UI/Elements/BivariateAnalysis/BivariateAnalysis.cs` lines 1579-1600](https://github.com/USACE-RMC/RMC-BestFit/blob/bfce2ddbebb8d75e6cf6e21c4fef8ecfb5058269/src/RMC.BestFit.UI/Elements/BivariateAnalysis/BivariateAnalysis.cs#L1579-L1600):
  ```csharp
  if (_innerAnalysis != null)
      _innerAnalysis.PropertyChanged -= InnerAnalysis_PropertyChanged;
  ...
  var analysisXml = _innerAnalysis?.ToXElement();
  var newModel = new BivariateDistribution(margX, margY, snapshot);
  _innerAnalysis = new ModelAnalyses.BivariateAnalysis(newModel, analysisXml);
  ...
  SetupBridges();
  RaisePropertyChange(nameof(BivariateDistribution));
  RaisePropertyChange(nameof(BayesianAnalysis));
  RaisePropertyChange(nameof(IsEstimated));
  RaisePropertyChange(nameof(AnalysisResults));
  ```
- The rebuilt analysis creates a new list. It's meant to read it from the XML, but looks for the wrong element name and always gets the default single (0, 0) row ([separate issue](RMC-BestFit-bivariate-xy-ordinates-not-reloaded.md)): [`src/RMC.BestFit/Analyses/Bivariate/BivariateAnalysis.cs` lines 55-63](https://github.com/USACE-RMC/RMC-BestFit/blob/bfce2ddbebb8d75e6cf6e21c4fef8ecfb5058269/src/RMC.BestFit/Analyses/Bivariate/BivariateAnalysis.cs#L55-L63).
- The pass-through property: [UI `BivariateAnalysis.cs` lines 504-506](https://github.com/USACE-RMC/RMC-BestFit/blob/bfce2ddbebb8d75e6cf6e21c4fef8ecfb5058269/src/RMC.BestFit.UI/Elements/BivariateAnalysis/BivariateAnalysis.cs#L504-L506). `SetupBridges` subscribes to the new list ([lines 1708-1709](https://github.com/USACE-RMC/RMC-BestFit/blob/bfce2ddbebb8d75e6cf6e21c4fef8ecfb5058269/src/RMC.BestFit.UI/Elements/BivariateAnalysis/BivariateAnalysis.cs#L1708-L1709)).
- The handler that re-binds the panel after the stale edit: [UI `BivariateAnalysis.cs` lines 800-806](https://github.com/USACE-RMC/RMC-BestFit/blob/bfce2ddbebb8d75e6cf6e21c4fef8ecfb5058269/src/RMC.BestFit.UI/Elements/BivariateAnalysis/BivariateAnalysis.cs#L800-L806).
- The editor rebuilding its grid when it's given another list: WPF-Framework's [`UncertainOrderedTableEditor.xaml.cs` lines 266-289](https://github.com/USACE-RMC/WPF-Framework/blob/7f897e107db4a25cca29127ce9d564898c5fde93/src/NumericControls/Data/Uncertain%20Curve%20Editor/UncertainOrderedTableEditor.xaml.cs#L266-L289) and `Refresh` ([lines 437-454](https://github.com/USACE-RMC/WPF-Framework/blob/7f897e107db4a25cca29127ce9d564898c5fde93/src/NumericControls/Data/Uncertain%20Curve%20Editor/UncertainOrderedTableEditor.xaml.cs#L437-L454)), with [`AutoGenerateColumns="True"`](https://github.com/USACE-RMC/WPF-Framework/blob/7f897e107db4a25cca29127ce9d564898c5fde93/src/NumericControls/Data/Uncertain%20Curve%20Editor/UncertainOrderedTableEditor.xaml#L54).
- The insert that throws: WPF-Framework's [`CopyPasteDataGrid.AddRows` lines 1094-1101](https://github.com/USACE-RMC/WPF-Framework/blob/7f897e107db4a25cca29127ce9d564898c5fde93/src/GenericControls/DataGrid/CopyPasteDataGrid.cs#L1094-L1101) passes `Items.Count`, and [`UncertainOrderedTableEditor.xaml.cs` line 558](https://github.com/USACE-RMC/WPF-Framework/blob/7f897e107db4a25cca29127ce9d564898c5fde93/src/NumericControls/Data/Uncertain%20Curve%20Editor/UncertainOrderedTableEditor.xaml.cs#L558) inserts there, in a list that is one row shorter.
- What records these undo steps: [lines 369-373](https://github.com/USACE-RMC/RMC-BestFit/blob/bfce2ddbebb8d75e6cf6e21c4fef8ecfb5058269/src/RMC.BestFit.UI/Elements/BivariateAnalysis/BivariateAnalysis.cs#L369-L373) (`"Parameters", "CopulaType", "CopulaEstimationMethod", "UseJeffreysRuleForScale", "EnableQuantilePriors", "QuantilePriors", "UseDefaultFlatPriors"`) and `RecordModelUndo` ([lines 1553-1570](https://github.com/USACE-RMC/RMC-BestFit/blob/bfce2ddbebb8d75e6cf6e21c4fef8ecfb5058269/src/RMC.BestFit.UI/Elements/BivariateAnalysis/BivariateAnalysis.cs#L1553-L1570)).
- The Output tab's editor: [`src/RMC.BestFit.App/GUI/BivariateAnalysis/Bivariate/BivariateAnalysisPropertiesControl.xaml` line 214](https://github.com/USACE-RMC/RMC-BestFit/blob/bfce2ddbebb8d75e6cf6e21c4fef8ecfb5058269/src/RMC.BestFit.App/GUI/BivariateAnalysis/Bivariate/BivariateAnalysisPropertiesControl.xaml#L214): `UncertainOrderedData="{Binding Path=Element.XYOrdinates}"`.

## Suggested fix

In `RestoreModelFromSnapshot`, unsubscribe the old list before replacing the inner analysis, and raise the change afterwards:

```csharp
if (_innerAnalysis?.XYOrdinates != null)
    _innerAnalysis.XYOrdinates.CollectionChanged -= XYOrdinates_CollectionChanged;
...
RaisePropertyChange(nameof(XYOrdinates));
```

With that change raised after the undo, the same edit ended with Enter was kept, and nothing was thrown.

Better still, keep the same `XYOrdinates` object across the rebuild (assign the old list to the new inner analysis), since the snapshot only describes the model, not the ordinates. That also stops the undo from resetting the table. A regression test: record a copula change, undo, add an ordinate through `Element.XYOrdinates` as bound before the undo, and check that the inner analysis has it. No file-format risk.

## How XGoodFit handles it

Fixed in XGoodFit on 2026-12-31 by keeping the same `XYOrdinates` object, as suggested above ([`BivariateAnalysis.cs`](https://github.com/jonklaric/XGoodFit/blob/main/src/BestFit/RMC.BestFit.UI/Elements/BivariateAnalysis/BivariateAnalysis.cs), `RestoreModelFromSnapshot`). The undo or redo leaves the rows as they were, and the table still edits the analysis's own list.

Before that XGoodFit lost the edit too. Ending it with Enter, or by clicking another row, threw a `NullReferenceException` in its grid (a different one from WPF's), which nothing handles; a pasted value was lost without a message; and the second Add Row after the undo threw. [`BivariateOrdinatesTests`](https://github.com/jonklaric/XGoodFit/blob/main/tests/BestFit/RMC.BestFit.App.Tests/XGoodFit/BivariateOrdinatesTests.cs) covers those, Tab, deleting a row, and undoing and redoing X-Y edits made before and after the copula change.
