# Bulletin 17C fits use conditional moments that are wrong near zero skew, and can end at a wrong answer that reports Success (Numerics 2.2.0; fixed in 2.3.0)

**Target:** [USACE-RMC/RMC-BestFit](https://github.com/USACE-RMC/RMC-BestFit), `Directory.Packages.props`, which builds against `RMC.Numerics` 2.2.0. Found in 2.0.1 at commit [`bfce2dd`](https://github.com/USACE-RMC/RMC-BestFit/tree/bfce2ddbebb8d75e6cf6e21c4fef8ecfb5058269), still `main` on 2026-12-31. The fault is in Numerics' `PearsonTypeIII.ConditionalMoments`, and Numerics has already fixed it in [2.3.0](https://github.com/USACE-RMC/Numerics/tree/v2.3.0) (2026-11-10).

**Type:** wrong result · **Severity:** high

**Verification:** reproduced on 2026-12-31 with RMC-BestFit 2.0.1's own compiled code: the moments against direct numerical integration, and Bulletin 17C fits of the Blakely Mountain Dam example. The same runs were repeated with only `Numerics.dll` replaced by 2.3.0, and with 2.3.0 with just its new moment calculation switched off.

Related: [Bulletin 17C's penalized GMM fits depend on the last bits of the arithmetic](RMC-BestFit-b17c-penalized-gmm-stops-at-tolerance-or-evaluation-limit.md), which describes what users see and is caused by this. [Water-year block maxima report some month-end peaks on an earlier date](RMC-BestFit-water-year-peak-dates-moved-from-month-end.md) has the same remedy.

## Summary

For low outliers, intervals and thresholds, Bulletin 17C's moment conditions use the moments of a Pearson III variable within an interval, from `PearsonTypeIII.ConditionalMoments(a, b)`. In Numerics 2.2.0 those are inaccurate for small skews and badly wrong near zero: with a skew of 0.0001, the third moment below the mean comes out as −12,505 σ³ where the right value is −1.6 σ³. At a skew of exactly zero all four are NaN, and between zero and about 1e-8 the calculation never ends.

The GMM objective built from them has false minima near zero skew. A fit that wanders there can stop and report Success. In the Blakely Mountain Dam example, one analysis then gives a 1% AEP flow 5.5% too high and a 1-in-a-million flow 35% too high. With Numerics 2.3.0 it doesn't happen.

## Details and how to reproduce

### The moments

Third central moment over σ³, for X below the mean (µ = 3.0962, σ = 0.224; central about the unconditional mean, as the method documents):

| Skew | Numerics 2.2.0 | Direct integration, and Numerics 2.3.0 |
|---|---|---|
| 0.01 | −1.58367 | −1.58369 |
| 0.005 | −1.59032 | −1.58972 |
| 0.003 | −1.57127 | −1.59214 |
| 0.001 | −2.65526 | −1.59456 |
| 0.0005 | **+9.00** | −1.59516 |
| 0.0001 | **−12,505** | −1.59565 |
| 0.00002 | **+18,250,000** | −1.59574 |
| 0 | **NaN** | −1.59577 |

Closer to zero, the gamma function's series adds 1 to 4/γ² without changing it, and the loop never ends: a skew of 1e-7 took 2.2 s, and one of 1e-8 was still running after 8 s. With 2.3.0 both take a few milliseconds at most.

The errors are erratic, with no clear threshold, and they appear for negative skews and for other intervals too. The second moment is affected as well: 1.625 σ² instead of 1.000 σ² at a skew of 0.0001. Smaller errors reach much further: against a second, independent integration, at least one of the four moments is off by more than one part in a thousand at skews up to ±0.05 for some intervals, and by more than one in a million at ±0.1 for all those tried.

### The fits

"Systematic + Historical + QPen" and "Systematic + Historical + Paleo + QPen" in `4-univariate-distribution-analysis/2-bulletin-17C-analysis/2-information-expansion/Case Study/blakely-mountain-dam-b17c-metric.bestfit`, estimated from the default start with each parameter moved by a relative 1e-12 or less. That's the size of the differences between two machines' maths libraries.

| | Historical + QPen: ended near zero skew | Historical + Paleo + QPen: ended near zero skew |
|---|---|---|
| Numerics 2.2.0 | 26 of 99 starts | 22 of 39 |
| Numerics 2.3.0 | 0 of 1,626 | 0 of 1,150 |
| Numerics 2.3.0 with only its new moments switched off | 60 of 383 | 63 of 143 |

(Every run had the same time, so the number of starts also shows the speed: with 2.3.0 these fits are 16 and 29 times faster.)

The right answer and an example of the wrong one, for the first analysis:

| | Skew | 1% AEP | 1e-6 AEP | Status |
|---|---|---|---|---|
| Saved in the example, and the usual result | −0.1797 | 3,868.95 | 10,477.95 | Success |
| Near zero skew | 0.0015 | 4,080.32 | 14,163.23 | Success |

The wrong answer isn't a second solution. The GMM objective there is 0.000038, far below the right answer's 0.0019, but only because of the wrong moments. With correct moments and the same weights it's 0.0054, the worse of the two.

### What this means for other studies

A fit is at risk when it has low outliers, intervals or thresholds and its search passes near zero log skew. The example's default start happens to give the right answer on Windows x64, Linux x64 and macOS arm64, and the wrong one on macOS x64. Another study's could give the wrong one on Windows.

## Why this is an issue and not intended behaviour

The moments are a mathematical function of the parameters, continuous through zero skew, where they're the truncated normal's. The method's own comments call its result a "smooth" blend. A fit that reports Success shouldn't depend on the last bit of its starting point.

## Where in the source

- The version RMC-BestFit uses: [`Directory.Packages.props` line 16](https://github.com/USACE-RMC/RMC-BestFit/blob/bfce2ddbebb8d75e6cf6e21c4fef8ecfb5058269/Directory.Packages.props#L16).
- RMC-BestFit's calls, in [`src/RMC.BestFit/Models/UnivariateDistribution/Bulletin17CDistribution.cs`](https://github.com/USACE-RMC/RMC-BestFit/blob/bfce2ddbebb8d75e6cf6e21c4fef8ecfb5058269/src/RMC.BestFit/Models/UnivariateDistribution/Bulletin17CDistribution.cs#L1484-L1568): lines 1491 (low outliers), 1531 (intervals), 1546 and 1557 (thresholds), and the same four again from lines 2144, 2352 and 2582.
- Numerics 2.2.0, [`Numerics/Distributions/Univariate/PearsonTypeIII.cs` lines 882-1172](https://github.com/USACE-RMC/Numerics/blob/7e8e8d1c5f26e045a35ec9fc09367de95ed05b02/Numerics/Distributions/Univariate/PearsonTypeIII.cs#L882-L1172). Three calculations are blended by the size of the skew: truncated gamma, Wilson-Hilferty and normal. The gamma one has a shape of 4/γ² and subtracts raw moments of up to its fourth power, which cancels away every significant digit as γ goes to zero. The blend ([lines 1147-1166](https://github.com/USACE-RMC/Numerics/blob/7e8e8d1c5f26e045a35ec9fc09367de95ed05b02/Numerics/Distributions/Univariate/PearsonTypeIII.cs#L1147-L1166)) still gives it a weight of 0.1% to 4% there, and the normal calculation loses digits in the same way, because it too expands and then subtracts powers of 4/γ²:
  ```csharp
  double wWH = Sigmoid(absGamma1, 0.10, 0.03);   // near 1 at very small skew (favor WH)
  ...
  double wN = Sigmoid(absGamma1, 1e-3, 3e-4);    // near 1 below ~1e-3 (favor Normal)
  ```
- The loop that doesn't end, in Numerics 2.2.0: [`Numerics/Mathematics/Special Functions/Gamma.cs` lines 838-844](https://github.com/USACE-RMC/Numerics/blob/7e8e8d1c5f26e045a35ec9fc09367de95ed05b02/Numerics/Mathematics/Special%20Functions/Gamma.cs#L838-L844).
- Numerics 2.3.0, [lines 1040-1097](https://github.com/USACE-RMC/Numerics/blob/f97fb00975d9f766eaca7c0446631baf1996fff8/Numerics/Distributions/Univariate/PearsonTypeIII.cs#L1040-L1097): for skews below 0.6 in size, an exact recurrence on the standardized variable, with [a test against high-precision quadrature](https://github.com/USACE-RMC/Numerics/blob/f97fb00975d9f766eaca7c0446631baf1996fff8/Test_Numerics/Distributions/Univariate/Test_PearsonTypeIIISmallSkew.cs#L239) through zero. The 2.3.0 release notes say that these moments are "bitwise unchanged", but that holds only for skews of 0.6 or more in size, which is also all that Numerics' own bit-for-bit test covers ([lines 341-342](https://github.com/USACE-RMC/Numerics/blob/f97fb00975d9f766eaca7c0446631baf1996fff8/Test_Numerics/Distributions/Univariate/Test_PearsonTypeIIISmallSkew.cs#L341-L342)).

## Suggested fix

Update `RMC.Numerics` to 2.3.0 in `Directory.Packages.props`. What that changes, as far as we checked:

- RMC-BestFit's model code compiles against 2.3.0 without changes. Of its 3,544 model tests we ran, 3,543 pass. The other, `ExactDataHypothesisTests.Test_JarqueBera`, expects half of R's p-value (`3.444E-05 / 2`), and 2.3.0 now returns R's own (3.444e-05), so the test needs updating. The verification suite, the API and the application's tests weren't run with it.
- Bulletin 17C results with censored data move a little when they're estimated again: in the Blakely example the skews move by up to 5e-4 relative (−0.22155 to −0.22143) and the 1% AEP flows by up to 2e-5. Unlike with 2.2.0, they no longer depend on rounding: 20 starts moved by 1e-12 agree to about 1e-8 or better, and all report Success.
- Numerics' release notes list other results that move.

A regression test for RMC-BestFit: estimate "Systematic + Historical + QPen" from starts moved by 1e-12 and require the same answer.

## How XGoodFit handles it

Fixed in XGoodFit on 2026-12-31, by building Numerics 2.3.0 from source, unchanged ([`docs/differences-from-rmc-bestfit.md`](https://github.com/jonklaric/XGoodFit/blob/main/docs/differences-from-rmc-bestfit.md#numerics-230), which also says how far the examples' results moved). Before that it built 2.2.0, as RMC-BestFit 2.0.1 does: its Bulletin 17C fits were RMC-BestFit's on Windows, and on macOS x64 one of the example's fits ended at the wrong answer.
