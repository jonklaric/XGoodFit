# Water-year block maxima report some month-end peaks on an earlier date (Numerics 2.2.0; fixed in 2.3.0)

**Target:** [USACE-RMC/RMC-BestFit](https://github.com/USACE-RMC/RMC-BestFit), `Directory.Packages.props`, which builds against `RMC.Numerics` 2.2.0. Found in 2.0.1 at commit [`bfce2dd`](https://github.com/USACE-RMC/RMC-BestFit/tree/bfce2ddbebb8d75e6cf6e21c4fef8ecfb5058269), still `main` on 2026-12-31. The fault is in Numerics' `TimeSeries.CustomYearSeries(int startMonth, …)`, and Numerics has already fixed it in [2.3.0](https://github.com/USACE-RMC/Numerics/tree/v2.3.0) (2026-11-10).

**Type:** wrong result · **Severity:** medium

**Verification:** reproduced on 2026-12-31 with RMC-BestFit 2.0.1's own compiled code: a daily series with peaks on 30 November 2000 and 31 August 2002, and `DataFrame.CreateBlockSeries` with a water-year block. With only `Numerics.dll` replaced by 2.3.0, the dates are right. Also seen the same day by hand in the running application: a Block Series with a Water Year block gave the two peaks as 28 November and 30 August, and with a Calendar Year block as 30 November and 31 August.

Related: [Water-year block maxima are indexed by the event's calendar year](RMC-BestFit-water-year-block-maxima-indexed-by-calendar-year.md), a separate problem with the same block series, which updating Numerics doesn't fix. [Bulletin 17C's moments are wrong near zero skew](RMC-BestFit-b17c-conditional-moments-wrong-near-zero-skew.md) has the same remedy.

## Summary

To find each water year's maximum, Numerics 2.2.0 shifts every date forward by three months with `DateTime.AddMonths`, so that October becomes January, takes calendar-year blocks, and shifts the dates of the results back. `AddMonths` moves a day that the target month doesn't have to the end of that month, so shifting there and back doesn't always give the date it started from. An annual maximum on 30 November comes back dated 28 November. The value and the block it belongs to are right; only the date is wrong.

## Details and how to reproduce

In Input Data, make a block series from a daily time series: Water Year, start month October, Maximum, no smoothing. If the year's largest flow is on 30 November 2000, the Exact Data table and the seasonality plot show it on 28 November.

```
peaks on 30 Nov 2000 and 31 Aug 2002 come back dated 28 Nov 2000 and 30 Aug 2002    (Numerics 2.2.0)
peaks on 30 Nov 2000 and 31 Aug 2002 come back dated 30 Nov 2000 and 31 Aug 2002    (Numerics 2.3.0)
```

The cause in one line: `new DateTime(2000, 11, 30).AddMonths(3).AddMonths(-3)` is 28 November 2000, because 30 November plus three months is 28 February 2001.

With an October start these dates are affected:

| Event on | Reported as |
|---|---|
| 30 November | 28 November (29 November if the next year is a leap year) |
| 29 November | 28 November (right if the next year is a leap year) |
| 31 January, 31 March, 31 August | 30 January, 30 March, 30 August |

Any other start month but January has its own list, of three to seven dates in a common year; a May start, for example, moves events on 31 January, 31 March, 29 and 30 June, 31 August and 31 October.

An event never moves to another month, so it can't end up in the wrong block. Calendar-year blocks, and the custom years that RMC-BestFit makes with the overload `CustomYearSeries(startMonth, endMonth, …)`, don't shift dates and aren't affected.

## Why this is an issue and not intended behaviour

The shift is an internal device to reuse the calendar-year loop, and its last step is commented "Finally, shift the dates back", so the dates are meant to be the original ones. RMC-BestFit keeps the date with each annual maximum, shows it and plots the seasonality from it. A user who compares it with the source record finds a date on which the flow was different. Numerics 2.3.0's documentation now says it outright: "the day of month is never clamped (for example, with a start month of 10, a maximum on 30 November 2021 is reported on 30 November 2021)".

## Where in the source

- The version RMC-BestFit uses: [`Directory.Packages.props` line 16](https://github.com/USACE-RMC/RMC-BestFit/blob/bfce2ddbebb8d75e6cf6e21c4fef8ecfb5058269/Directory.Packages.props#L16), and its call: [`src/RMC.BestFit/Models/DataFrame/DataFrame.cs` line 2618](https://github.com/USACE-RMC/RMC-BestFit/blob/bfce2ddbebb8d75e6cf6e21c4fef8ecfb5058269/src/RMC.BestFit/Models/DataFrame/DataFrame.cs#L2618).
- In Numerics 2.2.0, the shift there and back: [`Numerics/Data/Time Series/TimeSeries.cs` lines 1717-1719](https://github.com/USACE-RMC/Numerics/blob/7e8e8d1c5f26e045a35ec9fc09367de95ed05b02/Numerics/Data/Time%20Series/TimeSeries.cs#L1717-L1719) and [lines 1784-1785](https://github.com/USACE-RMC/Numerics/blob/7e8e8d1c5f26e045a35ec9fc09367de95ed05b02/Numerics/Data/Time%20Series/TimeSeries.cs#L1784-L1785); `ShiftDatesByMonth` uses `AddMonths` ([line 1185](https://github.com/USACE-RMC/Numerics/blob/7e8e8d1c5f26e045a35ec9fc09367de95ed05b02/Numerics/Data/Time%20Series/TimeSeries.cs#L1185)):
  ```csharp
  int shift = startMonth != 1 ? 12 - startMonth + 1 : 0;
  smoothedSeries = startMonth != 1 ? smoothedSeries.ShiftDatesByMonth(shift) : smoothedSeries;
  ...
  // Finally, shift the dates back
  result = startMonth != 1 ? result.ShiftDatesByMonth(-shift) : result;
  ```
- In Numerics 2.3.0 the shifted date only gives the block's key, and each ordinate keeps its own date: [`TimeSeries.cs` lines 1936-1970](https://github.com/USACE-RMC/Numerics/blob/f97fb00975d9f766eaca7c0446631baf1996fff8/Numerics/Data/Time%20Series/TimeSeries.cs#L1936-L1970).

## Suggested fix

Update `RMC.Numerics` to 2.3.0 in `Directory.Packages.props`. What else that changes is in the [Bulletin 17C issue](RMC-BestFit-b17c-conditional-moments-wrong-near-zero-skew.md), under "Suggested fix". A regression test in RMC-BestFit: a peak on 30 November comes out of `CreateBlockSeries` with its own date.

Projects already saved keep the dates they have until the block series is made again.

## How XGoodFit handles it

Fixed in XGoodFit on 2026-12-31, by building Numerics 2.3.0 from source, unchanged ([`docs/differences-from-rmc-bestfit.md`](https://github.com/jonklaric/XGoodFit/blob/main/docs/differences-from-rmc-bestfit.md#numerics-230)). Before that it built 2.2.0, as RMC-BestFit 2.0.1 does, and had the same dates.
