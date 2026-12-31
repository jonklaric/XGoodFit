# Switching a bivariate analysis's point estimator can mark the fit as not estimated

**Target:** [USACE-RMC/RMC-BestFit](https://github.com/USACE-RMC/RMC-BestFit), `src/RMC.BestFit` (`BivariateDistribution.GetEligibleExactData`, `BivariateAnalysis.UpdatePointEstimateResultsAsync`) and `src/RMC.BestFit.UI` (the `BivariateAnalysis` element's validation). Found in 2.0.1 at commit [`bfce2dd`](https://github.com/USACE-RMC/RMC-BestFit/tree/bfce2ddbebb8d75e6cf6e21c4fef8ecfb5058269), still `main` on 2026-10-31.

**Type:** bug (race condition; also test reliability) · **Severity:** medium

**Verification:** reproduced. A throwaway MSTest test against upstream's `RMC.BestFit` library, compiled unchanged, built an estimated bivariate analysis (two Normal marginals with 80 paired values, a Normal copula, injected MCMC draws, as upstream's `BivariateAnalysisXYOrdinatesReprocessTests.CreateInjectedAnalysis` does) and switched its point estimator. Straight after, on the same thread, it called `GetSampleDataAlignmentCounts()`, which is what the element's validation does for the same notification, after a delay swept from 0 to 1 ms. That cleared `IsEstimated` in 3 of 400 runs on an idle 16-core laptop. Without the validation call it never did (0 of 400). Each failure was an `InvalidOperationException`, "Collection was modified; enumeration operation may not execute.", thrown in `UpdatePointEstimateResultsAsync`'s worker. It was first seen through upstream's `PointEstimatorControlContractTests` (its Bivariate row): run after other test classes on a two-core machine it failed in about a third of runs, and on a Windows CI runner it failed in its own process too. On 2026-12-31 it was reproduced in upstream's own application, hosted off-screen, where it's far more frequent (see "In the application", below).

Related: [Editing XY ordinates during a background reprocess clears `IsEstimated`](RMC-BestFit-reprocess-race-clears-isestimated.md), the same reprocess pattern losing the same state through another input.

## Summary

Changing the point estimator of an estimated bivariate analysis starts `UpdatePointEstimateResultsAsync` on a thread-pool thread, which enumerates both marginals' exact series to compute the RMSE. The same `PointEstimator` notification also reaches the element's `SetIsValid` on the UI thread, through `BayesianController`'s handler. `SetIsValid` validates the marginals with `GetSampleDataAlignmentCounts`, which sorts both exact series in place. `List.Sort` invalidates any enumeration of the list, even when the order doesn't change. If the sort lands while the worker is enumerating, the worker throws, and `ReprocessIfEstimated`'s `catch` sets `IsEstimated = false`. A valid MCMC fit is then reported as not estimated. Its draws and results are still there, but nothing says so, and the visible remedy is to run the analysis again.

## Details and how to reproduce

The order of events for one change of point estimator, for example from the Bivariate properties panel's **Point Estimator** selector:

1. `BayesianAnalysis.PointEstimator` raises `PropertyChanged`. Its first handler is the model analysis's (it subscribed when the analysis was built), which calls `ReprocessIfEstimated(UpdatePointEstimateResultsAsync)`. That queues the reprocess on the thread pool and returns.
2. The next handler is `BayesianController.BayesianAnalysis_UseDefaultsChanged` (subscribed later, in the element's `SetupBridges`), which calls its `_onValidate` callback, the element's `SetIsValid`, for any property.
3. `SetIsValid` → `ValidateMarginals` → `BivariateDistribution.GetSampleDataAlignmentCounts()` → `GetEligibleExactData()`, which calls `ExactSeries.SortByIndex()` on both marginals.
4. Meanwhile the worker runs `marginalX.DataFrame.ExactSeries.Where(...).ToList()`. `DataSeries` enumerates its inner `List<Data>` directly, so a `Sort` during that loop throws.

The test's core (`CreateInjected` builds the estimated analysis):

```csharp
var analysis = CreateInjected(80);
await analysis.CreateFrequencyAnalysisResultsAsync();
var ba = analysis.BayesianAnalysis;
ba.PointEstimator = ba.PointEstimator == PointEstimateType.PosteriorMode ? PointEstimateType.PosteriorMean : PointEstimateType.PosteriorMode;
SpinFor((r % 50) * 0.02 /* ms */);
analysis.BivariateDistribution.GetSampleDataAlignmentCounts();   // what SetIsValid does
// wait for the reprocess gate
if (!analysis.IsEstimated) lost++;
```

Output:

```
validation call after the switch: False; IsEstimated cleared in 0 of 400 runs (Environment.ProcessorCount 16)
validation call after the switch: True; IsEstimated cleared in 3 of 400 runs (Environment.ProcessorCount 16)
   first-chance: InvalidOperationException: Collection was modified; enumeration operation may not execute. @ RMC.BestFit.Analyses.BivariateAnalysis.<UpdatePointEstimateResultsAsync>b__26_0()
```

On a busy or slower machine the window is wider, as the test failures show.

### In the application

The same switch on the real element, with its panel and view open (a shipped bivariate example with 10,000 stored draws, 16-thread laptop):

| How the estimator was switched | Fit reported as not estimated |
|---|---|
| Property set on the element, 80 ms between switches (three runs) | 5 of 57, 6 of 69 and 6 of 75 switches |
| The same, 300 ms between switches | 1 of 27 |
| Through the Output tab's bound combo box, 520 ms or more between switches (two runs) | on the 19th and the 31st switch |

So one ordinary click is enough, a few times in a hundred. In one of the 57 switches the exception came out on the UI thread instead, in `GetEligibleExactData`, where the sort and the worker's enumeration met the other way round.

What is lost is only the element's flag. After a failed switch `IsEstimated` was false, but the Bayesian analysis was still estimated, with all 10,000 draws and the frequency results. After saving and reopening the project the analysis was estimated again: `NormalizeRestoredEstimatedState` ([`BivariateAnalysis.cs` lines 184-197](https://github.com/USACE-RMC/RMC-BestFit/blob/bfce2ddbebb8d75e6cf6e21c4fef8ecfb5058269/src/RMC.BestFit/Analyses/Bivariate/BivariateAnalysis.cs#L184-L197)) sets the flag when the stored draws and results are there. Nothing tells the user that, and reopening currently [resets the analysis's X-Y ordinates](RMC-BestFit-bivariate-xy-ordinates-not-reloaded.md).

### Choosing a copula during a recalculation can be left half done

The same sort can also stop the UI thread, with a worse result. Choosing another copula while a recalculation runs, such as the one an X-Y edit starts, clears the draws, so the recalculation fails. Its worker then raises `IsEstimated` and `AnalysisResults`, and the element validates itself on that thread, while the UI thread is still in the `CopulaType` setter and validating too. If one sorts while the other enumerates, the UI thread throws "Collection was modified" from `GetEligibleExactData`, inside `BayesianAnalysis.ClearResults`. The two-way binding that called the setter hides the exception. The setter has replaced the copula by then, but hasn't got to `SetDefaultParameters` or to raising `CopulaType`, so:

- the analysis has the new copula with **the previous copula's parameter, limits and prior**. After changing from Ali-Mikhail-Haq to Clayton, θ was still limited to −1 to 1, where Clayton's own limits in this example are −1 to 100;
- it's reported as valid. The next estimate takes its priors from the model's parameters, so it would search within the wrong limits (read in the source, not run);
- the change isn't in the undo history, and Undo reverses the edit before it.

This was found on 2026-12-31 in XGoodFit, which compiles the model library unchanged and has the same element code, through its own binding (Avalonia's, not WPF's). It first failed one test on a CI machine. In a test that chose Clayton 0 to 25 ms after an X-Y edit, on a 16-thread laptop, it happened in 4 of 150 tries, and in none of 400 with fix 1 below. It hasn't been tried in upstream's own application.

## Why this is an issue and not intended behaviour

- Switching the point estimator is documented to keep the fit: "PointEstimator changes update the point-estimate output without re-running the chain" ([`BivariateAnalysis.cs` lines 229-233](https://github.com/USACE-RMC/RMC-BestFit/blob/bfce2ddbebb8d75e6cf6e21c4fef8ecfb5058269/src/RMC.BestFit/Analyses/Bivariate/BivariateAnalysis.cs#L229-L233)). Losing `IsEstimated` here is the failure path, not the design.
- A validation read shouldn't mutate shared data. `GetEligibleExactData`'s remarks say it sorts the underlying series "matching the historical behavior of `SetSampleData`", but nothing about validation needs the stored order to change; it needs sorted copies.
- The cost is the same as in the related issue: a user who sees the fit gone will run it again, which takes minutes for a bivariate MCMC, and the reason isn't shown (the exception only goes to `Debug.WriteLine`).

## Where in the source

- The in-place sort: [`src/RMC.BestFit/Models/BivariateDistribution/BivariateDistribution.cs` lines 491-511](https://github.com/USACE-RMC/RMC-BestFit/blob/bfce2ddbebb8d75e6cf6e21c4fef8ecfb5058269/src/RMC.BestFit/Models/BivariateDistribution/BivariateDistribution.cs#L491-L511):
  ```csharp
  MarginalX.DataFrame.ExactSeries.SortByIndex();
  MarginalY.DataFrame.ExactSeries.SortByIndex();
  ```
  called by `GetSampleDataAlignmentCounts` ([lines 473-477](https://github.com/USACE-RMC/RMC-BestFit/blob/bfce2ddbebb8d75e6cf6e21c4fef8ecfb5058269/src/RMC.BestFit/Models/BivariateDistribution/BivariateDistribution.cs#L473-L477)). `SortByIndex` is `List.Sort` on the series' inner list ([`ExactSeries.cs` lines 189-199](https://github.com/USACE-RMC/RMC-BestFit/blob/bfce2ddbebb8d75e6cf6e21c4fef8ecfb5058269/src/RMC.BestFit/Models/DataFrame/DataCollections/ExactSeries.cs#L189-L199)), and the series enumerates that list directly ([`DataSeries.cs` lines 156-159](https://github.com/USACE-RMC/RMC-BestFit/blob/bfce2ddbebb8d75e6cf6e21c4fef8ecfb5058269/src/RMC.BestFit/Models/DataFrame/DataCollections/DataSeries.cs#L156-L159)).
- The worker's enumeration: [`src/RMC.BestFit/Analyses/Bivariate/BivariateAnalysis.cs` lines 438-439](https://github.com/USACE-RMC/RMC-BestFit/blob/bfce2ddbebb8d75e6cf6e21c4fef8ecfb5058269/src/RMC.BestFit/Analyses/Bivariate/BivariateAnalysis.cs#L438-L439), inside `UpdatePointEstimateResultsAsync` (from [line 403](https://github.com/USACE-RMC/RMC-BestFit/blob/bfce2ddbebb8d75e6cf6e21c4fef8ecfb5058269/src/RMC.BestFit/Analyses/Bivariate/BivariateAnalysis.cs#L403)), started by the `PointEstimator` handler at [lines 243-247](https://github.com/USACE-RMC/RMC-BestFit/blob/bfce2ddbebb8d75e6cf6e21c4fef8ecfb5058269/src/RMC.BestFit/Analyses/Bivariate/BivariateAnalysis.cs#L243-L247), which subscribed at [line 138](https://github.com/USACE-RMC/RMC-BestFit/blob/bfce2ddbebb8d75e6cf6e21c4fef8ecfb5058269/src/RMC.BestFit/Analyses/Bivariate/BivariateAnalysis.cs#L138).
- The failure handling: [`src/RMC.BestFit/Analyses/Support/AnalysisBase.cs` lines 191-227](https://github.com/USACE-RMC/RMC-BestFit/blob/bfce2ddbebb8d75e6cf6e21c4fef8ecfb5058269/src/RMC.BestFit/Analyses/Support/AnalysisBase.cs#L191-L227) (`IsEstimated = false` in the `catch`).
- The UI-thread path: [`src/RMC.BestFit.UI/Elements/Support/BayesianController.cs` lines 1008-1014](https://github.com/USACE-RMC/RMC-BestFit/blob/bfce2ddbebb8d75e6cf6e21c4fef8ecfb5058269/src/RMC.BestFit.UI/Elements/Support/BayesianController.cs#L1008-L1014) (`_onValidate?.Invoke()` on any property), subscribed at [line 979](https://github.com/USACE-RMC/RMC-BestFit/blob/bfce2ddbebb8d75e6cf6e21c4fef8ecfb5058269/src/RMC.BestFit.UI/Elements/Support/BayesianController.cs#L979); the element passes `SetIsValid` at [`src/RMC.BestFit.UI/Elements/BivariateAnalysis/BivariateAnalysis.cs` lines 1725-1726](https://github.com/USACE-RMC/RMC-BestFit/blob/bfce2ddbebb8d75e6cf6e21c4fef8ecfb5058269/src/RMC.BestFit.UI/Elements/BivariateAnalysis/BivariateAnalysis.cs#L1725-L1726); `SetIsValid` ([line 867](https://github.com/USACE-RMC/RMC-BestFit/blob/bfce2ddbebb8d75e6cf6e21c4fef8ecfb5058269/src/RMC.BestFit.UI/Elements/BivariateAnalysis/BivariateAnalysis.cs#L867)) calls `ValidateMarginals` ([lines 611-680](https://github.com/USACE-RMC/RMC-BestFit/blob/bfce2ddbebb8d75e6cf6e21c4fef8ecfb5058269/src/RMC.BestFit.UI/Elements/BivariateAnalysis/BivariateAnalysis.cs#L611-L680)), which calls `GetSampleDataAlignmentCounts` at line 674.

## Suggested fix

1. **Don't sort shared data to read it.** In `GetEligibleExactData`, sort copies: `MarginalX.DataFrame.ExactSeries.Cast<ExactData>().Where(d => !d.IsLowOutlier).OrderBy(d => d.Index).ToList()`. If `SetSampleData` relies on the series being sorted afterwards, sort there, under the reprocess gate, not on every validation.
2. **Snapshot in the reprocess.** Copy both marginals' eligible data at the start of `UpdatePointEstimateResultsAsync` (and `CreateFrequencyAnalysisResultsAsync`), on the caller's thread if possible, rather than enumerating the live series on the worker.
3. **Don't clear `IsEstimated` for an exception caused by inputs changing mid-run**, as the related issue suggests; retry or discard instead.

Fix 1 alone removes this race. None of this changes what's saved.

## How XGoodFit handles it

Fixed since 2026-12-31. XGoodFit compiles the model library unchanged, so the fix is in its copy of the element: `CountSampleData` in [`BivariateAnalysis.cs`](../src/BestFit/RMC.BestFit.UI/Elements/BivariateAnalysis/BivariateAnalysis.cs) counts the paired data in copies, as fix 1 suggests, and validation no longer calls `GetSampleDataAlignmentCounts`. `BivariateOrdinatesTests` tests it. Until then, its test script had to retry `PointEstimatorControlContractTests`.
