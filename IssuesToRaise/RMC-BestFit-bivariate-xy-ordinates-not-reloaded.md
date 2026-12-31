# A bivariate analysis's X-Y ordinates are lost when its project is reopened

**Target:** [USACE-RMC/RMC-BestFit](https://github.com/USACE-RMC/RMC-BestFit), `src/RMC.BestFit/Analyses/Bivariate/BivariateAnalysis.cs` (the constructor that reads XML). Found in 2.0.1 at commit [`bfce2dd`](https://github.com/USACE-RMC/RMC-BestFit/tree/bfce2ddbebb8d75e6cf6e21c4fef8ecfb5058269), still `main` on 2026-12-31.

**Type:** data loss · **Severity:** high

**Verification:** reproduced on 2026-12-31 in upstream's own application, built from this commit and hosted off-screen: rows entered through the panel's editor, the project saved and reopened, and the saved file read with SQLite. Also seen the same day by hand in the running application: three rows pasted into AMH Copula of the bivariate-distribution example came back as the one row (0, 0) after saving and reopening, and were gone from the file after the next save.

Related: [After undoing a bivariate model change, the next edit in the Output tab's XY editor is lost](RMC-BestFit-bivariate-undo-detaches-xy-editor.md), where the same mistake makes an undo reset the table.

## Summary

The X-Y ordinates a user enters on a bivariate analysis's Output tab are written to the project file, but never read back. They are written as an element called `UncertainOrderedPairedData`; the constructor looks for one called `XYOrdinates`, doesn't find it, and creates the default single row (0, 0) instead. So after saving and reopening a project, the table holds one (0, 0) row, while the stored curve and its results are still the ones computed from the user's rows. Nothing reports it. The rows are still in the file at that point. The next time that analysis is saved, for example after a change to its description, they are overwritten with the default row and gone.

## Details and how to reproduce

1. Open an estimated bivariate analysis, for example "AMH Copula" in `examples/5-bivariate-distribution-analysis/1-bivariate-distributions/bivariate-distribution-examples.bestfit`.
2. On the **Output** tab, enter three X-Y rows. The curve and the frequency table update.
3. Save, close the project and open it again.
4. Expected: the three rows. Actual: one row, (0, 0).

```
three rows entered through the editor: model [100, 200 | 200, 400 | 300, 600]; valid=True, estimated=True
after saving, still in memory:         [100, 200 | 200, 400 | 300, 600]
reopened:                              [0, 0]; estimated=True, results=3 points on the stored curve
```

In the saved file both places that store the rows hold all three: the `XYOrdinates` column and the `AnalysisXml` column of the bivariate table.

Undoing a change to the analysis's model, such as its copula type, has the same effect within a session. The undo rebuilds the inner analysis from the same XML, so three rows become one:

```
three rows entered:                    model [100, 0 | 200, 0 | 300, 0]
copula changed to Clayton:             model [100, 0 | 200, 0 | 300, 0]
copula change undone:                  model [0, 0]
```

## Why this is an issue and not intended behaviour

- The element saves the rows twice and its `Open` reads them from their column, so they are meant to come back. The XML constructor has a branch for them, which can never run.
- The reopened analysis contradicts itself: results for three points beside a table with one. The frequency table then shows the new (0, 0) row with the probabilities of the first row that was lost, so it's also a wrong result.
- Two things hid it. All 16 bivariate analyses in the shipped examples hold only the default row, and the round-trip test, `XmlSerialization_RoundTrip_PreservesConfiguration`, checks only that the restored `XYOrdinates` isn't null, which the default row satisfies.

## Where in the source

- The read, which looks for `XYOrdinates`: [`src/RMC.BestFit/Analyses/Bivariate/BivariateAnalysis.cs` lines 54-63](https://github.com/USACE-RMC/RMC-BestFit/blob/bfce2ddbebb8d75e6cf6e21c4fef8ecfb5058269/src/RMC.BestFit/Analyses/Bivariate/BivariateAnalysis.cs#L54-L63):
  ```csharp
  var xyElement = xElement.Element(nameof(XYOrdinates));
  if (xyElement != null)
      XYOrdinates = new UncertainOrderedPairedData(xyElement);
  else
      XYOrdinates = new UncertainOrderedPairedData(new List<UncertainOrdinate>() { new UncertainOrdinate(0, new Deterministic(0)) }, …);
  ```
- The write: [line 591](https://github.com/USACE-RMC/RMC-BestFit/blob/bfce2ddbebb8d75e6cf6e21c4fef8ecfb5058269/src/RMC.BestFit/Analyses/Bivariate/BivariateAnalysis.cs#L591), `root.Add(XYOrdinates.SaveToXElement());`. The element's name is fixed in Numerics: [`Numerics/Data/Paired Data/UncertainOrderedPairedData.cs` line 798](https://github.com/USACE-RMC/Numerics/blob/7e8e8d1c5f26e045a35ec9fc09367de95ed05b02/Numerics/Data/Paired%20Data/UncertainOrderedPairedData.cs#L798), `new XElement("UncertainOrderedPairedData")`.
- The element reads the rows from their own column first ([`src/RMC.BestFit.UI/Elements/BivariateAnalysis/BivariateAnalysis.cs` lines 1163-1170](https://github.com/USACE-RMC/RMC-BestFit/blob/bfce2ddbebb8d75e6cf6e21c4fef8ecfb5058269/src/RMC.BestFit.UI/Elements/BivariateAnalysis/BivariateAnalysis.cs#L1163-L1170)), and then replaces the inner analysis that holds them with one built from `AnalysisXml` ([lines 1228-1231](https://github.com/USACE-RMC/RMC-BestFit/blob/bfce2ddbebb8d75e6cf6e21c4fef8ecfb5058269/src/RMC.BestFit.UI/Elements/BivariateAnalysis/BivariateAnalysis.cs#L1228-L1231)). The fallback for older files ([lines 1219-1226](https://github.com/USACE-RMC/RMC-BestFit/blob/bfce2ddbebb8d75e6cf6e21c4fef8ecfb5058269/src/RMC.BestFit.UI/Elements/BivariateAnalysis/BivariateAnalysis.cs#L1219-L1226)) adds the rows to that XML under the same name, so they are lost too.
- The undo that rebuilds from the same XML: `RestoreModelFromSnapshot`, [lines 1579-1600](https://github.com/USACE-RMC/RMC-BestFit/blob/bfce2ddbebb8d75e6cf6e21c4fef8ecfb5058269/src/RMC.BestFit.UI/Elements/BivariateAnalysis/BivariateAnalysis.cs#L1579-L1600).
- The test: [`src/RMC.BestFit.Tests/Bivariate/BivariateAnalysisTests.cs` lines 194-205](https://github.com/USACE-RMC/RMC-BestFit/blob/bfce2ddbebb8d75e6cf6e21c4fef8ecfb5058269/src/RMC.BestFit.Tests/Bivariate/BivariateAnalysisTests.cs#L194-L205).

## Suggested fix

Read the name that is written, and keep accepting the other:

```csharp
var xyElement = xElement.Element(nameof(UncertainOrderedPairedData)) ?? xElement.Element(nameof(XYOrdinates));
```

Fixing the read rather than the write matters: it also brings back the rows in projects that users have already saved, as long as that analysis hasn't been saved again since. There's no file-format change. Extend the round-trip test to compare the rows, and add one for the element (`Save`, then `Open`).

## How XGoodFit handles it

Fixed in XGoodFit on 2026-12-31, in the element, because XGoodFit compiles the model library unchanged ([`BivariateAnalysis.cs`](https://github.com/jonklaric/XGoodFit/blob/main/src/BestFit/RMC.BestFit.UI/Elements/BivariateAnalysis/BivariateAnalysis.cs), `ReadFromTable`). The rows are also in a column of their own, which upstream's `Open` reads and then drops with the analysis it replaces. XGoodFit gives them to the analysis it rebuilds, under the name the constructor looks for. What is saved hasn't changed, so rows that are still in a file saved by either application come back, with the saved results and without recalculating them. RMC-BestFit still drops the rows when it opens a file that XGoodFit saved.

An undo no longer resets the table either: see [the related report](RMC-BestFit-bivariate-undo-detaches-xy-editor.md). Before the fixes XGoodFit lost the rows in both ways. [`BivariateOrdinatesTests`](https://github.com/jonklaric/XGoodFit/blob/main/tests/BestFit/RMC.BestFit.App.Tests/XGoodFit/BivariateOrdinatesTests.cs) saves three rows, opens the project again and saves it again, and does the same with files that lack the analysis's XML, its Bayesian settings or its marginals.
