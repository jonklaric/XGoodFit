# Time series plots repeat axis labels for small values and short records, and show only one or two dates for a record of one or two years

**Target:** [USACE-RMC/RMC-BestFit](https://github.com/USACE-RMC/RMC-BestFit), `src/RMC.BestFit.App/GUI/TimeSeriesData/TimeSeries/TimeSeriesControl.xaml.cs` and `src/RMC.BestFit.UI/Elements/TimeSeriesData/TimeSeriesElement.cs`. Found in 2.0.1 at commit [`bfce2dd`](https://github.com/USACE-RMC/RMC-BestFit/tree/bfce2ddbebb8d75e6cf6e21c4fef8ecfb5058269), still `main` on 2026-10-31.

**Type:** user interface · **Severity:** low

**Verification:** reproduced on 2026-12-31 in upstream's own time series view, built from this commit and laid out off-screen at several widths; the labels below are the ones the axes gave. Upstream's own plot exporter corrects both cases. Also seen the same day by hand in the running application: with the Project Explorer and Properties panes closed, the HEC-DSS example's date axis showed Mar-2007 three times, Apr-2007 and May-2007 four times each and Jun-2007 five times, and a series with a maximum of 1.5 had `0, 0, 1, 1, 1, 1, 1` on its Y axis. With both panes open the plots were small enough for neither to repeat.

## Summary

The time series and seasonality plots fix the Y axis format at `"N0"`, so when the ticks are less than 1 apart their integer labels repeat. The time series plot's date axis switches to `"MMM-yyyy"` for any record from 90 days to 4 years long, so when ticks are less than a month apart the month repeats. That happens for records of about three to seven months, the more so the wider the plot. For one or two years it goes the other way: OxyPlot puts one tick at each new year, so only one or two dates are shown. RMC-BestFit's `tools/PlotReferenceExporter` detects both and corrects them before exporting the examples' figures, so the figures don't show what users see.

## Details and how to reproduce

- **Y axis.** For a series whose largest value is about 2 or less, such as daily precipitation in inches at many sites, OxyPlot's ticks are fractional (0, 0.2, 0.4, …). A series with a maximum of 1.5 showed:
  ```
  time series plot:  0, 0, 0, 1, 1, 1, 1, 1
  seasonality plot:  0, 0, 0, 0, 0
  ```
  In the shipped `ghcn-download-example.bestfit`, "GHCN - USC00046685 - Daily Snow" (maximum 1.75 in) shows `0, 0, 1, 2`. The daily precipitation beside it (maximum 9.43 in) is fine: `0, 2, 4, 6, 8`.
- **Date axis.** Whether months repeat depends on the record's length and the plot's width:

  | Record | Labels repeat when the plot is | Example |
  |---|---|---|
  | 95 days | about 600 px wide or more | `Mar-2007, Mar-2007, Apr-2007, Apr-2007, May-2007, May-2007, Jun-2007` |
  | 116 days (the HEC-DSS example, 16 March to 10 July 2007) | 904 px wide, not at 604 px | `Mar-2007, Mar-2007, Apr-2007, Apr-2007, May-2007, May-2007, Jun-2007, Jun-2007, Jul-2007` |
  | 150 days | 904 px wide, not at 604 px | `Mar-2007, Mar-2007, Apr-2007, Apr-2007, …, Aug-2007` |
  | 200 days | 1,404 px wide, not at 904 px | `Mar-2007, Mar-2007, Apr-2007, Apr-2007, …, Sept-2007` |
  | 365 days | never (300 to 2,100 px): only one label | `Jan-2008` |
  | 730 days | never: only two labels | `Jan-2008, Jan-2009` |

Expected: enough labels, which tell the ticks apart. Actual: repeated labels, which also hide where the ticks fall, or almost none.

## Why this is an issue and not intended behaviour

Upstream's own exporter says so. In [`tools/PlotReferenceExporter/Program.cs` lines 227-243](https://github.com/USACE-RMC/RMC-BestFit/blob/bfce2ddbebb8d75e6cf6e21c4fef8ecfb5058269/tools/PlotReferenceExporter/Program.cs#L227-L243):

```csharp
if (axis.StringFormat == "N0" && span > 0 && span < 10)
{
    axis.StringFormat = "G4";
    displayCorrections.Add($"{axis.Key}: fractional tick precision avoids repeated integer labels; coordinates unchanged.");
}
if (options["plot-id"] == "time_series_data.series" && axis is OxyPlot.Axes.DateTimeAxis dates && span > 0 && span < 731)
{
    dates.IntervalType = span > 120 ? OxyPlot.Axes.DateTimeIntervalType.Months : OxyPlot.Axes.DateTimeIntervalType.Days;
    ...
    dates.StringFormat = span > 120 ? "MMM yyyy" : "dd MMM yyyy";
    displayCorrections.Add($"{axis.Key}: short-record calendar ticks made explicit; source dates unchanged.");
}
```

## Where in the source

- The default plots' Y axes: [`src/RMC.BestFit.UI/Elements/TimeSeriesData/TimeSeriesElement.cs` line 2499](https://github.com/USACE-RMC/RMC-BestFit/blob/bfce2ddbebb8d75e6cf6e21c4fef8ecfb5058269/src/RMC.BestFit.UI/Elements/TimeSeriesData/TimeSeriesElement.cs#L2499) (`CreateDefaultTimeSeriesPlot`) and [line 2547](https://github.com/USACE-RMC/RMC-BestFit/blob/bfce2ddbebb8d75e6cf6e21c4fef8ecfb5058269/src/RMC.BestFit.UI/Elements/TimeSeriesData/TimeSeriesElement.cs#L2547) (`CreateDefaultSeasonalityPlot`): `StringFormat = "N0",`
- The seasonality plot's Y axis, set again when it's populated: [`src/RMC.BestFit.App/GUI/TimeSeriesData/TimeSeries/TimeSeriesControl.xaml.cs` line 1063](https://github.com/USACE-RMC/RMC-BestFit/blob/bfce2ddbebb8d75e6cf6e21c4fef8ecfb5058269/src/RMC.BestFit.App/GUI/TimeSeriesData/TimeSeries/TimeSeriesControl.xaml.cs#L1063).
- The date format chosen by span, in `TimeSeriesPlotModelUpdated`: [lines 792-803](https://github.com/USACE-RMC/RMC-BestFit/blob/bfce2ddbebb8d75e6cf6e21c4fef8ecfb5058269/src/RMC.BestFit.App/GUI/TimeSeriesData/TimeSeries/TimeSeriesControl.xaml.cs#L792-L803) (condensed):
  ```csharp
  if (dateSpan.TotalDays > 365 * 4)      dateTimeAxis.StringFormat = "yyyy";
  else if (dateSpan.TotalDays > 90)      dateTimeAxis.StringFormat = "MMM-yyyy";
  else if (dateSpan.TotalDays > 2)       dateTimeAxis.StringFormat = "dd-MMM";
  ```

## Suggested fix

- **Y axis:** leave `StringFormat` unset (OxyPlot's default format shows fractional ticks), or choose the format from the axis range when the plot updates, as the exporter does (`"G4"` below a span of 10).
- **Dates:** set `IntervalType` with the format, as the exporter does: months with `"MMM yyyy"` above about 120 days, days with `"dd MMM yyyy"` below. Or pick the format from the actual tick interval rather than the record length.

Then the exporter's corrections can be removed, and the examples' figures will match the application. I haven't checked whether projects save an axis's `StringFormat` with their plot settings; if they do, plots saved with `"N0"` would keep it until reset, unless a saved `"N0"` is treated like the default.

## How XGoodFit handles it

XGoodFit's Avalonia port keeps upstream's formats for now: [`src/BestFit/RMC.BestFit.UI/Elements/TimeSeriesData/TimeSeriesElement.cs` lines 2503 and 2551](https://github.com/jonklaric/XGoodFit/blob/5f913ad063782422048c7cf2109b081417f85faa/src/BestFit/RMC.BestFit.UI/Elements/TimeSeriesData/TimeSeriesElement.cs#L2503), and [`TimeSeriesControl.axaml.cs` lines 823 and 1088](https://github.com/jonklaric/XGoodFit/blob/5f913ad063782422048c7cf2109b081417f85faa/src/BestFit/RMC.BestFit.App/GUI/TimeSeriesData/TimeSeries/TimeSeriesControl.axaml.cs#L823).
