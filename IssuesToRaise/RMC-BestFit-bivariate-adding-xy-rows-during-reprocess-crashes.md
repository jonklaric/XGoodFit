# A bivariate analysis with more X-Y rows than results crashes the application

**Target:** [USACE-RMC/RMC-BestFit](https://github.com/USACE-RMC/RMC-BestFit), `src/RMC.BestFit.App/GUI/BivariateAnalysis/Bivariate/BivariateAnalysisControl.xaml.cs` (`BindFrequencyCurveDataGrid`). Found in 2.0.1 at commit [`bfce2dd`](https://github.com/USACE-RMC/RMC-BestFit/tree/bfce2ddbebb8d75e6cf6e21c4fef8ecfb5058269), still `main` on 2026-12-31.

**Type:** crash · **Severity:** medium (it loses unsaved work, but needs edits made during a recalculation)

**Verification:** reproduced on 2026-12-31 in upstream's own application, built from this commit and hosted off-screen, in both of the ways below: the exception was thrown on the UI thread, reached the dispatcher and was left unhandled. That the process then ends, and what the backup saves, is from reading the source.

Related: [Editing X-Y ordinates while a background reprocess runs can mark the fit as not estimated](RMC-BestFit-reprocess-race-clears-isestimated.md), which is how the first way starts. One fix can cover both. [After undoing a bivariate model change, ending the next X-Y edit with Enter closes the application](RMC-BestFit-bivariate-undo-detaches-xy-editor.md) is a different crash in the same table.

## Summary

The bivariate view's frequency table loops over the X-Y rows as they are now, but reads results sized for the rows as they were when they were calculated. If there are more rows than results, the loop runs past the end, and an `IndexOutOfRangeException` goes unhandled on the UI thread. The application closes, and changes since the last save are lost.

There are two ways to get there. If a row is deleted during a recalculation, later additions aren't calculated any more, and the next return to the document crashes. That happened every time it was tried. A row added just as a recalculation ends can do it at once, but that's rare.

## Details and how to reproduce

Each edit to the X-Y rows of an estimated bivariate analysis starts a recalculation on a background thread. It takes about 0.2 to 0.5 s for up to 40 rows.

### After a row was deleted during a recalculation

1. Open an estimated bivariate analysis, for example "AMH Copula" in `examples/5-bivariate-distribution-analysis/1-bivariate-distributions/bivariate-distribution-examples.bestfit`, and add rows on the **Output** tab until there are 10 or 20.
2. Add a row, and delete one while the analysis is still recalculating. The recalculation fails, which marks the analysis as not estimated (the related issue), but leaves its results in place.
3. Add a row. Nothing is recalculated, because the analysis isn't estimated any more, so there's now one row more than there are results.
4. Go to another document and come back. The view fills its table again as it loads, and the exception is thrown.

```
20 rows:                              rows=20, results for 20; IsEstimated=True,  BayesianAnalysis.IsEstimated=True
added a row, deleted one 60 ms later: rows=20, results for 20; IsEstimated=False, BayesianAnalysis.IsEstimated=True
added a row:                          rows=21, results for 20; IsEstimated=False, BayesianAnalysis.IsEstimated=True
another document, and back:           System.IndexOutOfRangeException
   at RMC_BestFit.BivariateAnalysisControl.BindFrequencyCurveDataGrid()
   at RMC_BestFit.BivariateAnalysisControl.UserControl_Loaded(Object sender, RoutedEventArgs e)
```

It was the same in 3 of 3 runs, from 10 or 20 rows and with 1, 3 or 5 deleted. The view does check that the analysis is estimated, but it reads `BayesianAnalysis.IsEstimated`, which stays true.

### A row added just as a recalculation ends

1. A row is added. On a background thread, `CreateFrequencyAnalysisResultsAsync` sizes the curve and its limits for the rows it finds, and fills them.
2. Another row is added on the UI thread while that runs. There are now more rows than the results have. The next recalculation is queued behind the first.
3. The first recalculation finishes and raises `AnalysisResults` on its own thread. The view posts the refresh to the UI thread with `Dispatcher.BeginInvoke`.
4. The next recalculation starts by setting `AnalysisResults` to null, which makes the refresh do nothing. If the UI thread gets to the refresh before that, `BindFrequencyCurveDataGrid` finds results that are too short.

How often, adding rows one at a time through the real editor on a 16-thread laptop:

| Rows to start with | Time between additions | Crashes |
|---|---|---|
| 15 | 120 ms | 1 in 269 additions |
| 40 | 200 ms, 350 ms | 0 (one was seen at 350 ms on a busier machine, and not again) |
| 80 | 500 ms | 0 |

Two other testers saw 1 in about 295 additions and 0 in 343, 20 to 350 ms apart. When the UI thread was held up on purpose at step 4, it happened every time (2 of 2).

## Why this is an issue and not intended behaviour

Editing the table while the analysis catches up is normal use: the recalculation runs in the background so that the user can go on. The application handles only one exception at this level, a clipboard error. For the rest it makes a backup, if that's turned on, and lets the application close. The backup is a copy of the project file on disk, so the unsaved changes aren't in it.

## Where in the source

- The loop over the live rows: [`BivariateAnalysisControl.xaml.cs` lines 833-842](https://github.com/USACE-RMC/RMC-BestFit/blob/bfce2ddbebb8d75e6cf6e21c4fef8ecfb5058269/src/RMC.BestFit.App/GUI/BivariateAnalysis/Bivariate/BivariateAnalysisControl.xaml.cs#L833-L842):
  ```csharp
  for (int i = 0; i < Element.XYOrdinates.Count; i++)
  {
      ...
      var up = Element.AnalysisResults.ConfidenceIntervals[i, 1];
  ```
- The check that reads `BayesianAnalysis.IsEstimated`: [line 827](https://github.com/USACE-RMC/RMC-BestFit/blob/bfce2ddbebb8d75e6cf6e21c4fef8ecfb5058269/src/RMC.BestFit.App/GUI/BivariateAnalysis/Bivariate/BivariateAnalysisControl.xaml.cs#L827). The refresh when the view loads: [line 233](https://github.com/USACE-RMC/RMC-BestFit/blob/bfce2ddbebb8d75e6cf6e21c4fef8ecfb5058269/src/RMC.BestFit.App/GUI/BivariateAnalysis/Bivariate/BivariateAnalysisControl.xaml.cs#L233).
- The refresh posted to the UI thread: [the same file, lines 270-292](https://github.com/USACE-RMC/RMC-BestFit/blob/bfce2ddbebb8d75e6cf6e21c4fef8ecfb5058269/src/RMC.BestFit.App/GUI/BivariateAnalysis/Bivariate/BivariateAnalysisControl.xaml.cs#L270-L292).
- The results, sized once at the start and filled where the view can see them: [`src/RMC.BestFit/Analyses/Bivariate/BivariateAnalysis.cs` lines 501-526](https://github.com/USACE-RMC/RMC-BestFit/blob/bfce2ddbebb8d75e6cf6e21c4fef8ecfb5058269/src/RMC.BestFit/Analyses/Bivariate/BivariateAnalysis.cs#L501-L526). `UpdatePointEstimateResultsAsync` then sizes one of the three arrays again, from the rows as they are by then ([lines 428-435](https://github.com/USACE-RMC/RMC-BestFit/blob/bfce2ddbebb8d75e6cf6e21c4fef8ecfb5058269/src/RMC.BestFit/Analyses/Bivariate/BivariateAnalysis.cs#L428-L435)), so the arrays can also differ from each other.
- The queue, and the `catch`: [`src/RMC.BestFit/Analyses/Support/AnalysisBase.cs` lines 191-227](https://github.com/USACE-RMC/RMC-BestFit/blob/bfce2ddbebb8d75e6cf6e21c4fef8ecfb5058269/src/RMC.BestFit/Analyses/Support/AnalysisBase.cs#L191-L227).
- The unhandled exceptions: [`src/RMC.BestFit.App/App.xaml.cs` lines 144-157](https://github.com/USACE-RMC/RMC-BestFit/blob/bfce2ddbebb8d75e6cf6e21c4fef8ecfb5058269/src/RMC.BestFit.App/App.xaml.cs#L144-L157).

## Suggested fix

1. In the recalculation, copy the X-Y rows first, compute into a local `UncertaintyAnalysisResults`, and assign `AnalysisResults` once when it's complete. That also fixes the related issue, where a deleted row makes the recalculation itself fail.
2. In the view, read `AnalysisResults` into a local variable once, and fill the table only if its arrays have as many entries as there are rows. If they don't, leave the table empty: either another recalculation is on its way, or the last one failed. Check `Element.IsEstimated` there too, not only `BayesianAnalysis.IsEstimated`.

The second step alone stops both crashes. A test: with results for two rows and three rows in the collection, raising `AnalysisResults` doesn't throw.

## How XGoodFit handles it

Fixed in XGoodFit on 2026-12-31 with step 2 above ([`BivariateAnalysisControl.axaml.cs`](https://github.com/jonklaric/XGoodFit/blob/main/src/BestFit/RMC.BestFit.App/GUI/BivariateAnalysis/Bivariate/BivariateAnalysisControl.axaml.cs), `BindFrequencyCurveDataGrid`): the table is filled only if the analysis is estimated and there's a result for each row. Otherwise it's empty, until the next recalculation or run ends. Before that XGoodFit threw the same exception in both of the ways above. [`BivariateOrdinatesTests`](https://github.com/jonklaric/XGoodFit/blob/main/tests/BestFit/RMC.BestFit.App.Tests/XGoodFit/BivariateOrdinatesTests.cs) covers both, with a recalculation held at a known row so that they don't depend on timing, and also a row deleted as a recalculation ends, after which the table used to show the old results beside the wrong rows.

The recalculation itself is the model library's, which XGoodFit compiles unchanged. So deleting a row during one can still leave the analysis marked as not estimated, and the table then stays empty until the analysis is run again.
