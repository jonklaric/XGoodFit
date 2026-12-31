# The alternatives lists enable unestimated analyses, don't sort by name, and don't follow a time series' data

**Target:** [USACE-RMC/RMC-BestFit](https://github.com/USACE-RMC/RMC-BestFit), `src/RMC.BestFit.App/GUI/Support/Controls/AlternativeControl.xaml(.cs)` and `src/RMC.BestFit.App/GUI/Support/ComboBoxItems/TimeSeriesAlternativeItem.cs`. Found in 2.0.1 at commit [`bfce2dd`](https://github.com/USACE-RMC/RMC-BestFit/tree/bfce2ddbebb8d75e6cf6e21c4fef8ecfb5058269), still `main` on 2026-10-31.

**Type:** user interface · **Severity:** low

**Verification:** reproduced on 2026-12-31 in upstream's own application, built from this commit and hosted off-screen: all three. Also seen the same day by hand in the running application, for the Univariate Analysis list: a new, unestimated analysis could be ticked, which drew nothing, and the names weren't in alphabetical order.

## Summary

Three small binding problems in the lists that let users overlay other analyses or time series on a plot:

1. **Every analysis alternative is enabled.** The check box binds `IsEnabled` to `Alternative.Analysis.IsEstimated`, but no analysis element has an `Analysis` property. The binding fails and the check box keeps its default, enabled, whether the analysis is estimated or not.
2. **The analysis list isn't sorted by name.** The sort description uses `nameof(AnalysisAlternativeItem.Alternative.Name)`, which is just `"Name"`. `AnalysisAlternativeItem` has no `Name` property, so every item sorts as equal.
3. **Time series check boxes don't follow the data.** `TimeSeriesAlternativeItem.HasData` is computed from the element's `TimeSeries`, and the check box's `IsEnabled` is bound to it, but the item raises `PropertyChanged` for `TimeSeries` and `Name` only, never for `HasData`.

## Details and how to reproduce

1. In an analysis view with alternatives (for example Mixture, Point Process or Rating Curve), add an analysis that hasn't been estimated. Expected: its check box is disabled until it's estimated. Actual: it's enabled, and the binding's status is `PathError` for every analysis, estimated or not.
2. Create alternatives named "C", "A" and "B". Expected: the list shows A, B, C. Actual: C, A, B, the order they were created in.
3. In the Time Series view's alternative list, clear a time series' data. Expected: its check box is disabled. Actual: it stays enabled until the list is rebuilt. The other way round is the same: with a time series whose rows were all deleted before the list was built, the check box is disabled, and importing data doesn't enable it. (A new time series isn't such a case. It starts with one placeholder row, so its check box is enabled from the start.)

## Why this is an issue and not intended behaviour

Each binding names what it means to do, and the analogous code elsewhere works: `IAnalysisElement` has `IsEstimated` itself; `AlternativeTimeSeriesControl` sorts by the path `"Alternative.Name"`; and `HasData` is a computed property, so the item has to raise a change for it when its input changes.

## Where in the source

1. [`src/RMC.BestFit.App/GUI/Support/Controls/AlternativeControl.xaml` line 17](https://github.com/USACE-RMC/RMC-BestFit/blob/bfce2ddbebb8d75e6cf6e21c4fef8ecfb5058269/src/RMC.BestFit.App/GUI/Support/Controls/AlternativeControl.xaml#L17):
   ```xml
   <CheckBox IsChecked="{Binding IsChecked}" IsEnabled="{Binding Alternative.Analysis.IsEstimated}">
   ```
   `Alternative` is an `IAnalysisElement` ([`AnalysisAlternativeItem.cs` line 42](https://github.com/USACE-RMC/RMC-BestFit/blob/bfce2ddbebb8d75e6cf6e21c4fef8ecfb5058269/src/RMC.BestFit.App/GUI/Support/ComboBoxItems/AnalysisAlternativeItem.cs#L42)), which declares `IsEstimated` ([`src/RMC.BestFit.UI/Elements/Support/IAnalysisElement.cs` line 59](https://github.com/USACE-RMC/RMC-BestFit/blob/bfce2ddbebb8d75e6cf6e21c4fef8ecfb5058269/src/RMC.BestFit.UI/Elements/Support/IAnalysisElement.cs#L59)). No element class in `src/RMC.BestFit.UI/Elements` has a public `Analysis` property.
2. [`AlternativeControl.xaml.cs` line 321](https://github.com/USACE-RMC/RMC-BestFit/blob/bfce2ddbebb8d75e6cf6e21c4fef8ecfb5058269/src/RMC.BestFit.App/GUI/Support/Controls/AlternativeControl.xaml.cs#L321):
   ```csharp
   csv.SortDescriptions.Add(new SortDescription(nameof(AnalysisAlternativeItem.Alternative.Name), ListSortDirection.Ascending));
   ```
   The working version: [`src/RMC.BestFit.App/GUI/TimeSeriesData/TimeSeries/AlternativeTimeSeriesControl.xaml.cs` line 256](https://github.com/USACE-RMC/RMC-BestFit/blob/bfce2ddbebb8d75e6cf6e21c4fef8ecfb5058269/src/RMC.BestFit.App/GUI/TimeSeriesData/TimeSeries/AlternativeTimeSeriesControl.xaml.cs#L256).
3. [`src/RMC.BestFit.App/GUI/Support/ComboBoxItems/TimeSeriesAlternativeItem.cs` lines 51-54](https://github.com/USACE-RMC/RMC-BestFit/blob/bfce2ddbebb8d75e6cf6e21c4fef8ecfb5058269/src/RMC.BestFit.App/GUI/Support/ComboBoxItems/TimeSeriesAlternativeItem.cs#L51-L54) (`HasData`) and [lines 110-116](https://github.com/USACE-RMC/RMC-BestFit/blob/bfce2ddbebb8d75e6cf6e21c4fef8ecfb5058269/src/RMC.BestFit.App/GUI/Support/ComboBoxItems/TimeSeriesAlternativeItem.cs#L110-L116):
   ```csharp
   if (e.PropertyName == nameof(Alternative.TimeSeries) || e.PropertyName == nameof(Alternative.Name))
   {
       PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(e.PropertyName));
   }
   ```
   The placeholder row of a new time series: [`TimeSeriesElement.cs` lines 1905-1915](https://github.com/USACE-RMC/RMC-BestFit/blob/bfce2ddbebb8d75e6cf6e21c4fef8ecfb5058269/src/RMC.BestFit.UI/Elements/TimeSeriesData/TimeSeriesElement.cs#L1905-L1915). The binding: [`AlternativeTimeSeriesControl.xaml` line 17](https://github.com/USACE-RMC/RMC-BestFit/blob/bfce2ddbebb8d75e6cf6e21c4fef8ecfb5058269/src/RMC.BestFit.App/GUI/TimeSeriesData/TimeSeries/AlternativeTimeSeriesControl.xaml#L17).

## Suggested fix

1. `IsEnabled="{Binding Alternative.IsEstimated}"`.
2. `new SortDescription("Alternative.Name", ListSortDirection.Ascending)`, as `AlternativeTimeSeriesControl` does.
3. When `TimeSeries` changes, also raise `HasData`:
   ```csharp
   if (e.PropertyName == nameof(Alternative.TimeSeries))
       PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(HasData)));
   ```

No compatibility risk.

## How XGoodFit handles it

XGoodFit's Avalonia port keeps all three for now: [`src/BestFit/RMC.BestFit.App/GUI/Support/Controls/AlternativeControl.axaml` line 22](https://github.com/jonklaric/XGoodFit/blob/5f913ad063782422048c7cf2109b081417f85faa/src/BestFit/RMC.BestFit.App/GUI/Support/Controls/AlternativeControl.axaml#L22), [`AlternativeControl.axaml.cs` line 334](https://github.com/jonklaric/XGoodFit/blob/5f913ad063782422048c7cf2109b081417f85faa/src/BestFit/RMC.BestFit.App/GUI/Support/Controls/AlternativeControl.axaml.cs#L334), and `TimeSeriesAlternativeItem.cs` compiled unchanged ([`RMC.BestFit.App.csproj` line 107](https://github.com/jonklaric/XGoodFit/blob/5f913ad063782422048c7cf2109b081417f85faa/src/BestFit/RMC.BestFit.App/RMC.BestFit.App.csproj#L107)).
