# Bulletin 17C's GMM fits with a regional skew or quantile penalty depend on the last bits of the arithmetic: the skew is good to about 1e-4, the optimizer's status varies, and two of the examples' fits can land on a wrong answer near zero skew (Numerics 2.2.0; fixed in 2.3.0)

**Target:** [USACE-RMC/RMC-BestFit](https://github.com/USACE-RMC/RMC-BestFit), `RMC.BestFit` (`Estimation/GeneralizedMethodOfMoments.cs`, `Analyses/Univariate/Bulletin17CAnalysis.cs`). Found in 2.0.1 at commit [`bfce2dd`](https://github.com/USACE-RMC/RMC-BestFit/tree/bfce2ddbebb8d75e6cf6e21c4fef8ecfb5058269), still `main` on 2026-12-31. The cause is in Numerics 2.2.0, which RMC-BestFit 2.0.1 uses; Numerics 2.3.0 (2026-11-10) fixes it.

**Type:** wrong result · **Severity:** high (raised from low to medium on 2026-10-31, when a macOS x64 run found a different solution reported as Success, and to high on 2026-12-31, when the same happened on Windows)

**Verification:** reproduced with upstream's model library built from this commit, on the Blakely Mountain Dam examples, on Windows x64 (RMC-BestFit 2.0.1's own WPF element layer) and Linux x64 (.NET 10), then on GitHub's runners: Windows x64, Linux x64, macOS arm64 and macOS x64 (XGoodFit's reproducibility workflow, [run 41183231534](https://github.com/jonklaric/XGoodFit/actions/runs/41183231534), 2026-10-31). On 2026-12-31 the different solution was reproduced on Windows, with upstream's own compiled application, and the cause was found: the same runs with only `Numerics.dll` replaced by 2.3.0 show none of the three symptoms.

Related: [Bulletin 17C fits use conditional moments that are wrong near zero skew](RMC-BestFit-b17c-conditional-moments-wrong-near-zero-skew.md), the cause of everything described here, with the fix. This issue records what users see.

## Summary

A Bulletin 17C analysis fits its log-Pearson III distribution by iterative GMM, each step a BFGS minimization that stops when the objective agrees to 1e-8 or after 2,000 evaluations. Without penalties, the fits of the Blakely Mountain Dam examples agree between Windows and Linux to 1e-10 or better. With a regional skew penalty or quantile penalties, the same fits differ between the two by 1.6e-6 to 8e-5 in the skew, and in the fifth or sixth significant digit of the computed quantiles. For one analysis the optimizer reports "Success" on Windows and "MaximumFunctionEvaluationsReached" on Linux, which the GMM report shows as its Optimizer Status.

On macOS x64 (Intel) one fit goes further: "Systematic + Historical + QPen" in the metric project converges to a different solution, with a skew of 0.0018 instead of −0.1797. Its 1% AEP flow is 5.5% higher and its 1-in-a-million flow 35% higher. The status is still Success, so nothing tells the user. Its AIC is 1.43 higher (1,455.915 against 1,454.488), so it is the worse fit by the likelihood. The fault isn't macOS's: from the default start Windows, Linux and macOS arm64 give the saved solution, but on Windows a start moved by 1e-12 lands on the other one about a quarter of the time (see "A different solution near zero skew", below).

## Details and how to reproduce

`4-univariate-distribution-analysis/2-bulletin-17C-analysis/2-information-expansion/blakely-mountain-dam-b17c.bestfit` and its metric copy under `Case Study/`: estimate each analysis again on Windows and on Linux (the same build, seed and settings):

| Analysis (metric project) | Skew on Windows | Skew on Linux | Relative | Optimizer status (saved / Windows / Linux) |
|---|---|---|---|---|
| Systematic | −0.24615307 | −0.24615307 | 8.5e-11 | Success / Success / Success |
| Systematic + Historical + Paleo | −0.28172460 | −0.28172459 | 5.6e-9 | Success / Success / Success |
| Systematic + Reg Skew | −0.21846557 | −0.21846625 | 3.1e-6 | Success / Success / Success |
| Systematic + Historical + Paleo + Reg Skew | −0.25780196 | −0.25779395 | 3.1e-5 | Success / Success / **MaximumFunctionEvaluationsReached** |
| Systematic + Historical + Paleo + QPen | −0.23261162 | −0.23262602 | 6.2e-5 | Success / Success / Success |

In the non-metric project the "Systematic + Historical + Paleo + Reg Skew" fit was saved with MaximumFunctionEvaluationsReached, reports Success on Windows today, and MaximumFunctionEvaluationsReached on Linux; its "+ QPen" variant's skew differs by 8.1e-5 between the two. The 1% AEP flows move by up to 1e-5 (133,224.99 against 133,223.65 cfs). .NET's `Math.Log`, `Math.Exp` and `Math.Pow` come from each OS's C maths library and can differ in the last bit; the unpenalized fits show that is harmless when the optimum is well defined.

### A different solution near zero skew

"Systematic + Historical + QPen" (`Case Study/blakely-mountain-dam-b17c-metric.bestfit`), estimated again with its saved settings and seed 12345:

| Value | Saved, and Windows x64, Linux x64, macOS arm64 | macOS x64 |
|---|---|---|
| Mean (of log) µ | 3.09617 | 3.09332 |
| Standard deviation σ | 0.224042 | 0.222249 |
| Skew γ | −0.179742 | 0.001802 |
| 1% AEP | 3,868.95 | 4,079.86 (+5.5%) |
| 0.1% AEP | 5,390.05 | 6,035.24 (+12%) |
| 1e-6 AEP | 10,477.95 | 14,164.74 (+35%) |
| AIC | 1,454.488 | 1,455.915 |
| RMSE | 92.19 | 133.56 |
| GMM status | Success (1) | Success (1) |

(The other three agree with the saved values to about 1e-6 or better.)

It isn't particular to that machine. On Windows x64, the same fit was started again and again from the default start with each parameter moved by a relative 1e-12 or less, which is the size of the differences between maths libraries:

| Analysis (metric project) | Starts | Ended near zero skew | Example of that answer |
|---|---|---|---|
| Systematic + Historical + QPen | 99 | 26 (17 of them Success) | skew 0.0015; 1% AEP 4,080.32; 1e-6 AEP 14,163.23 (saved: −0.1797; 3,868.95; 10,477.95) |
| Systematic + Historical + Paleo + QPen | 39 | 22 (15 of them Success) | skew 0.0029; 1% AEP 3,876.78; 1e-6 AEP 12,676.18 (saved: −0.2326; 3,772.47; 9,475.25) |
| Systematic + QPen | 689 | 0 | |
| Systematic + Historical + Paleo + Reg Skew + QPen | 78 | 0 | |

The answer near zero skew isn't a second solution of the GMM equations. It's a false minimum made by a numerical fault: for low outliers and for historical and paleoflood thresholds the moment conditions use Numerics' `PearsonTypeIII.ConditionalMoments`, whose third moment in 2.2.0 is wrong, by up to orders of magnitude, when the skew is close to zero ([separate issue](RMC-BestFit-b17c-conditional-moments-wrong-near-zero-skew.md)).

### The cause of all three symptoms

Away from zero skew the same moments have smaller errors that vary erratically from one skew to the next. The optimizer has to find its way through that noise, and where it stops depends on the last bits of the arithmetic. Numerics 2.3.0 replaced the calculation. The same fits on Windows x64, with 2.2.0, with 2.3.0, and with 2.3.0 but only its new moment calculation switched off:

| | Numerics 2.2.0 | Numerics 2.3.0 | 2.3.0 without its new moments |
|---|---|---|---|
| Systematic + Historical + QPen: starts that ended near zero skew | 26 of 99 | 0 of 1,626 | 60 of 383 |
| Systematic + Historical + Paleo + QPen: the same | 22 of 39 | 0 of 1,150 | 63 of 143 |
| Systematic + Historical + Paleo + Reg Skew: starts that reported MaximumFunctionEvaluationsReached | 20 of 75 | 0 of 2,267 | 28 of 121 |
| The same analysis: spread of the skew over 20 starts | 3e-5 | 8e-12 | 9e-6 |
| The same analysis: most evaluations used, of 2,000 allowed per minimization | 5,511 | 93 | 4,554 |

The largest spread over 20 starts, in any of the twelve analyses of that project, is 1e-8 with 2.3.0, and all of them report Success.

## Why this is an issue and not intended behaviour

An estimate whose sixth digit, and whether it "converged", depend on the machine is hard to verify and to reproduce, for example when a study is checked on another computer. An estimate that lands on a wrong answer, 35% apart in the extreme quantiles, while it reports Success, is a wrong result for whoever gets it, and nothing tells them. The status matters beyond the report: the jackknife in `Bulletin17CAnalysis` keeps only replicates whose GMM status is Success (line 2874).

## Where in the source

- [`GeneralizedMethodOfMoments.cs` lines 204-210](https://github.com/USACE-RMC/RMC-BestFit/blob/bfce2ddbebb8d75e6cf6e21c4fef8ecfb5058269/src/RMC.BestFit/Estimation/GeneralizedMethodOfMoments.cs#L204-L210): BFGS, iterative GMM, tolerances of 1e-8 and at most 2,000 function evaluations. They are reasonable; it's the noise in the objective that keeps the fits from meeting them.
  ```csharp
  private OptimizationMethod _optimizerMethod = OptimizationMethod.BFGS;
  private GMMEstimationStrategy _estimationStrategy = GMMEstimationStrategy.Iterative;
  private int _maxGMMIterations = 100;
  ...
  private double _absoluteTolerance = 1E-8;
  private double _relativeTolerance = 1E-8;
  private int _maxFunctionEvaluations = 2000;
  ```
- The moments used for thresholds: [`Bulletin17CDistribution.cs` line 1491](https://github.com/USACE-RMC/RMC-BestFit/blob/bfce2ddbebb8d75e6cf6e21c4fef8ecfb5058269/src/RMC.BestFit/Models/UnivariateDistribution/Bulletin17CDistribution.cs#L1491) and the similar calls after it; the calculation itself is described in the [other issue](RMC-BestFit-b17c-conditional-moments-wrong-near-zero-skew.md).
- [`Bulletin17CAnalysis.cs` line 3688](https://github.com/USACE-RMC/RMC-BestFit/blob/bfce2ddbebb8d75e6cf6e21c4fef8ecfb5058269/src/RMC.BestFit/Analyses/Univariate/Bulletin17CAnalysis.cs#L3688): the GMM report's Optimizer Status.

## Suggested fix

Update `RMC.Numerics` to 2.3.0; the [other issue](RMC-BestFit-b17c-conditional-moments-wrong-near-zero-skew.md) says what else that changes. The optimizer's tolerances and evaluation limit don't need to change. Then check that the Blakely fits agree across machines: we compared 2.2.0 and 2.3.0 on Windows x64 only.

Restarting from other points isn't a way round it with 2.2.0, because the false minimum has the lower objective: about 4e-5 there against 0.0019 at the saved solution, each with its own weighting.

## How XGoodFit handles it

XGoodFit has built Numerics 2.3.0 from source, unchanged, since 2026-12-31 ([`docs/differences-from-rmc-bestfit.md`](https://github.com/jonklaric/XGoodFit/blob/main/docs/differences-from-rmc-bestfit.md#numerics-230)). Before that it built 2.2.0, as RMC-BestFit 2.0.1 does, and on Windows its fits were RMC-BestFit's, bit for bit. Its reproducibility check ([`docs/reproducibility.md`](https://github.com/jonklaric/XGoodFit/blob/main/docs/reproducibility.md)) classes a Bulletin 17C fit's values as located by an optimizer, which may differ between machines up to 1e-3, and lists the largest such differences in each report.
