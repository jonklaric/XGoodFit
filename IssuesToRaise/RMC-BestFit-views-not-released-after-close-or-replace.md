# Closed document views stay subscribed to their elements, and are never released

**Target:** [USACE-RMC/RMC-BestFit](https://github.com/USACE-RMC/RMC-BestFit), `src/RMC.BestFit.App/GUI/MainProjectNode.cs` (`DocumentClosed`) and `src/RMC.BestFit.App/GUI/Support/Controls/ParameterSetsControl.xaml.cs`. Found in 2.0.1 at commit [`bfce2dd`](https://github.com/USACE-RMC/RMC-BestFit/tree/bfce2ddbebb8d75e6cf6e21c4fef8ecfb5058269), still `main` on 2026-10-31.

**Type:** bug (memory leak) · **Severity:** low

**Verification:** reproduced on 2026-12-31 in upstream's own application, built from this commit and hosted off-screen. Documents of all twelve types were opened and closed, and after forced collections every view was still alive (3 of 3, or 2 of 2, per type). For each type a reference path from the element or the main window to the view was found in memory. As a control, documents with plain content, opened and closed the same way, were all collected (0 of 3 alive).

Related: [Properties panels' source lists](RMC-BestFit-properties-panels-source-list-subscriptions.md). Setting `Element = null` in `PropertiesClosed` doesn't release five of the properties panels either, when they were closed before they loaded.

## Summary

Each document view subscribes to its element's `PropertyChanged` when its `Element` is set, and unsubscribes only when `Element` changes again. When a document is closed, `DocumentClosed` sets `Element = null` for only one of the twelve views it handles, so the other eleven stay subscribed to an element that lives as long as the project. Opening a document creates a new view each time, so every open and close leaves another view, with its grids and plots, in memory and handling the element's events. `ParameterSetsControl` never unsubscribes at all, so even the one view that is cleared leaves its parameter-sets grid behind. And that view, the Time Series Analysis view, isn't released either: the element's plots still hold it (see "What else holds a view", below). So clearing `Element` is needed, but isn't enough.

## Details and how to reproduce

1. Open an Input Data element, close it, and repeat a few times.
2. Change the element (for example, rename it or edit it from the properties pane).
3. Expected: only the open view, if any, handles the change; closed views are collectable. Actual: every view ever opened for the element is still referenced from `InputData.PropertyChanged` and runs `ElementPropertyChanged`.

A `WeakReference` to a closed view followed by a forced collection shows it. The path found for a closed Fitting Analysis view, and the same for the Bivariate, Point Process, Time Series, Rating Curve, Composite, Mixture and Bulletin 17C views:

```
FittingAnalysis > PropertyChanged > _invocationList > PropertyChangedEventHandler > _target: FittingAnalysisControl
```

The same holds for the Time Series, Fitting Analysis, Univariate, Bulletin 17C, Point Process, Mixture, Composite, Bivariate, Coincident Frequency and Rating Curve views. `ParameterSetsControl` (hosted by the Univariate, Bulletin 17C, Point Process, Mixture, Bivariate, Rating Curve and Time Series Analysis views) subscribes to the analysis's `PropertyChanged` with no matching unsubscribe, and returns early when the new value is null, so setting its `Element` to null doesn't release it either. Each instance holds a `DataTable` of all the posterior parameter sets.

### What else holds a view

With `Element` set to null after closing, and `ParameterSetsControl` unsubscribed by reflection, the views were still alive, held in one of these ways:

- **The influence diagnostics plot** (Univariate and Time Series Analysis views tested; the other Bayesian views call the same `SetPlot`). The plot belongs to the element's `BayesianController`, and the view puts it in its own tree and never takes it out, so the plot keeps the view as its inherited parent: `BayesianController > _influenceDiagnosticsPlot > … > TimeSeriesAnalysisControl`.
- **The plot toolbar's annotation handlers** (Input Data and Coincident Frequency views tested): a WPF-Framework issue, [filed separately](WPF-Framework-oxyplottoolbar-annotation-handlers-keep-views-alive.md).
- **The main window**, for the last document that was active (`MainWindow._previousActiveDocument`), and AvalonDock's layout items. These hold one view at a time, so they don't add up.

## Why this is an issue and not intended behaviour

- `DocumentClosed`'s own documentation says it unregisters handlers "to prevent memory leaks", and it does so for plot events. The properties views closed in `PropertiesClosed` all get `Element = null` ([lines 1201-1233](https://github.com/USACE-RMC/RMC-BestFit/blob/bfce2ddbebb8d75e6cf6e21c4fef8ecfb5058269/src/RMC.BestFit.App/GUI/MainProjectNode.cs#L1201-L1233)), and so does `TimeSeriesAnalysisControl` in `DocumentClosed`. The other document views look like an omission.
- The leaked views keep doing work: each one rebinds its grids when the element changes, or, for `ParameterSetsControl`, rebuilds the parameter-sets table when the analysis is re-estimated.

## Where in the source

- `DocumentClosed`, [`src/RMC.BestFit.App/GUI/MainProjectNode.cs` lines 1085-1185](https://github.com/USACE-RMC/RMC-BestFit/blob/bfce2ddbebb8d75e6cf6e21c4fef8ecfb5058269/src/RMC.BestFit.App/GUI/MainProjectNode.cs#L1085-L1185): only the Time Series Analysis case ends with `cntrl.Element = null;` ([line 1181](https://github.com/USACE-RMC/RMC-BestFit/blob/bfce2ddbebb8d75e6cf6e21c4fef8ecfb5058269/src/RMC.BestFit.App/GUI/MainProjectNode.cs#L1181)).
- A new view per open, for example [line 864](https://github.com/USACE-RMC/RMC-BestFit/blob/bfce2ddbebb8d75e6cf6e21c4fef8ecfb5058269/src/RMC.BestFit.App/GUI/MainProjectNode.cs#L864): `var cntrl = new InputDataControl() { Element = (InputData)element };`
- The views subscribe in their `Element` callbacks and unsubscribe only from the old value, for example [`InputData/InputDataControl.xaml.cs` lines 96 and 128](https://github.com/USACE-RMC/RMC-BestFit/blob/bfce2ddbebb8d75e6cf6e21c4fef8ecfb5058269/src/RMC.BestFit.App/GUI/InputData/InputDataControl.xaml.cs#L96-L128) and [`FittingAnalysis/FittingAnalysisControl.xaml.cs` lines 91 and 115](https://github.com/USACE-RMC/RMC-BestFit/blob/bfce2ddbebb8d75e6cf6e21c4fef8ecfb5058269/src/RMC.BestFit.App/GUI/FittingAnalysis/FittingAnalysisControl.xaml.cs#L91-L115). `InputDataControl`'s `Unloaded` handler drops only the series' `CollectionChanged` subscriptions ([lines 410-414](https://github.com/USACE-RMC/RMC-BestFit/blob/bfce2ddbebb8d75e6cf6e21c4fef8ecfb5058269/src/RMC.BestFit.App/GUI/InputData/InputDataControl.xaml.cs#L410-L414)).
- `ParameterSetsControl.ElementCallback`, [`src/RMC.BestFit.App/GUI/Support/Controls/ParameterSetsControl.xaml.cs` lines 59-69](https://github.com/USACE-RMC/RMC-BestFit/blob/bfce2ddbebb8d75e6cf6e21c4fef8ecfb5058269/src/RMC.BestFit.App/GUI/Support/Controls/ParameterSetsControl.xaml.cs#L59-L69)
  ```csharp
  if (e.NewValue == null) return;
  var newElement = e.NewValue as BayesianAnalysis;
  if (newElement == null) return;

  newElement.PropertyChanged += thisControl.Analysis_PropertyChanged;
  ```

- The influence diagnostics plot handed to the view, for example [`TimeSeriesAnalysisControl.xaml.cs` line 142](https://github.com/USACE-RMC/RMC-BestFit/blob/bfce2ddbebb8d75e6cf6e21c4fef8ecfb5058269/src/RMC.BestFit.App/GUI/TimeSeriesAnalysis/TimeSeriesAnalysisControl.xaml.cs#L142), and owned by the element: [`src/RMC.BestFit.UI/Elements/Support/BayesianController.cs` line 109](https://github.com/USACE-RMC/RMC-BestFit/blob/bfce2ddbebb8d75e6cf6e21c4fef8ecfb5058269/src/RMC.BestFit.UI/Elements/Support/BayesianController.cs#L109).
- The main window's reference: [WPF-Framework `src/FrameworkUI/Main Window/MainWindow.xaml.cs` line 217](https://github.com/USACE-RMC/WPF-Framework/blob/7f897e107db4a25cca29127ce9d564898c5fde93/src/FrameworkUI/Main%20Window/MainWindow.xaml.cs#L217).

## Suggested fix

1. In `DocumentClosed`, set `Element = null` for every document view, as for `TimeSeriesAnalysisControl` and the properties views.
2. In `ParameterSetsControl.ElementCallback`, unsubscribe from the old value first:
   ```csharp
   if (e.OldValue is BayesianAnalysis oldElement)
       oldElement.PropertyChanged -= thisControl.Analysis_PropertyChanged;
   ```
3. When a view's `Element` is cleared, take the element's influence diagnostics plot out of the view (`InfluenceDiagnosticsControl.SetPlot(null)`), and fix the toolbar's handlers in WPF-Framework. Clear `_previousActiveDocument` when that document closes.
4. Alternatively to 1, have the views subscribe in `Loaded` and unsubscribe in `Unloaded`, or use `WeakEventManager`, so closing doesn't depend on the shell.

No compatibility risk.

## How XGoodFit handles it

XGoodFit's Avalonia port keeps upstream's behaviour for now: `DocumentClosed` still clears only the Time Series Analysis view ([`src/BestFit/RMC.BestFit.App/GUI/MainProjectNode.cs` line 1252](https://github.com/jonklaric/XGoodFit/blob/a7aced180aba4493b1f8f7b676db89543ae9a0a7/src/BestFit/RMC.BestFit.App/GUI/MainProjectNode.cs#L1252)), and `ParameterSetsControl` subscribes without unsubscribing ([`ParameterSetsControl.axaml.cs` line 73](https://github.com/jonklaric/XGoodFit/blob/a7aced180aba4493b1f8f7b676db89543ae9a0a7/src/BestFit/RMC.BestFit.App/GUI/Support/Controls/ParameterSetsControl.axaml.cs#L73)).
