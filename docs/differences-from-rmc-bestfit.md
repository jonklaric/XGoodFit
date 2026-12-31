# Differences from RMC-BestFit

XGoodFit aims to do what RMC-BestFit 2.0.1 does. This page lists where it does something else on purpose, because
RMC-BestFit loses users' work or gives a wrong result ([migration plan](migration-plan.md), D12): fixes in XGoodFit's
own code, and a [newer version of the numerical library](#numerics-230). RMC-BestFit's other bugs are kept as they are,
and described in [`IssuesToRaise/`](../IssuesToRaise/README.md). How the WPF code was translated to Avalonia is in the
[porting guide](porting-guide.md).

Projects stay interchangeable: none of these changes the project file's format.

In XGoodFit's code, each fix is marked with a comment that starts "XGoodFit fix".

## Fixes of bugs that lose work

| What XGoodFit does | What RMC-BestFit 2.0.1 does | Where |
|---|---|---|
| **Input Data:** an edit in the exact, interval, threshold or uncertain table changes the row it's made in. | If an earlier row holds the same values, as new rows do, the edit changes that one instead, and the value typed is lost ([report](../IssuesToRaise/RMC-BestFit-grid-row-edits-change-the-wrong-model-row.md)). | `src/BestFit/RMC.BestFit.App/GUI/Support/DataGrids/`: `ExactDataRowItem`, `IntervalDataRowItem`, `ThresholdDataRowItem`, `UncertainDataRowItem` |
| **Composite analysis:** choosing another component is a step that can be undone, and undoing a later change keeps it. | The choice isn't recorded: it can't be undone, and undoing a later change silently brings the earlier component back ([report](../IssuesToRaise/RMC-BestFit-composite-component-change-not-undoable.md)). | `src/BestFit/RMC.BestFit.UI/Elements/UnivariateAnalysis/CompositeAnalysis.cs` |
| **Bivariate analysis:** undoing or redoing a change to the model keeps the X-Y rows, and the table goes on editing them. | The rows are reset to a single (0, 0), and the next edit is lost or closes the application ([report](../IssuesToRaise/RMC-BestFit-bivariate-undo-detaches-xy-editor.md)). | `src/BestFit/RMC.BestFit.UI/Elements/BivariateAnalysis/BivariateAnalysis.cs`: `RestoreModelFromSnapshot` |
| **Bivariate analysis:** the X-Y rows come back when a project is opened again, from files RMC-BestFit saved too, if the rows are still in them. | The rows are saved, but the project opens with a single (0, 0), which the next save writes over them ([report](../IssuesToRaise/RMC-BestFit-bivariate-xy-ordinates-not-reloaded.md)). It does that with files XGoodFit saved as well. | The same file: `ReadFromTable` |
| **Bivariate analysis:** the results table is empty unless there's a result for each X-Y row. | With more rows than results, as after adding a row during a recalculation, the application closes ([report](../IssuesToRaise/RMC-BestFit-bivariate-adding-xy-rows-during-reprocess-crashes.md)). | `src/BestFit/RMC.BestFit.App/GUI/BivariateAnalysis/Bivariate/BivariateAnalysisControl.axaml.cs`: `BindFrequencyCurveDataGrid` |
| **Bivariate analysis:** checking whether the analysis is valid only reads the marginals' data. | It sorts them, while a recalculation may be reading them on another thread, and either can then fail. The fit is marked as not estimated, or a copula chosen at that moment keeps the previous one's parameter and limits, with no step to undo and nothing to show it, so the next estimate can be wrong ([report](../IssuesToRaise/RMC-BestFit-bivariate-point-estimator-race-clears-isestimated.md)). | `src/BestFit/RMC.BestFit.UI/Elements/BivariateAnalysis/BivariateAnalysis.cs`: `CountSampleData` |
| **Saving an existing project** with Ctrl+S (Cmd+S on macOS) or File > Save Project reports a write error and keeps the project open for a retry. A failure saving edits stops a pending exit or switch to another project. If only the layout has changed, the project can still close. | Ctrl+S on a read-only project ends the application and loses unsaved edits ([report](../IssuesToRaise/WPF-Framework-save-error-ends-application.md)). | `src/Framework/FrameworkUI/Main Window/MainWindow.axaml.cs`, `SaveProject` and `CloseProject` |
| **Exiting with a project that has no file yet:** XGoodFit asks whether to save it if anything was added or changed, and stays open if Save As is cancelled or fails. | After a cancelled Save As the application closes, and the project is lost. It doesn't ask at all if the last change was to add, move or sort something in the explorer ([report](../IssuesToRaise/WPF-Framework-exit-closes-after-cancelled-save-as.md)). | `src/Framework/FrameworkUI/Main Window/MainWindow.axaml.cs`: `TryPromptToSaveDirtyState`, `SaveProjectAs`; `src/BestFit/RMC.BestFit.UI/BestFitProject.cs`: `Save` |
| **Opening another project** (New, Open, a recent project, a file dropped on the window or opened from the desktop, Restore from Backup) asks about unsaved changes first, as exiting does, and only once. Cancel keeps the project open. | Changes to the project itself are saved without asking, or lost by Restore from Backup. Cancel, in the question about analyses and data with an open tab, opens the other project all the same ([report](../IssuesToRaise/WPF-Framework-opening-another-project-doesnt-ask-and-ignores-cancel.md)). | `src/Framework/FrameworkUI/Main Window/MainWindow.axaml.cs`: `OpenRecentProject`, `NewCommandBinding_Executed`, `RestoreFromBackup_Click` |
| **Opening another project** keeps that project's own name. | If the Name box in the properties had the focus, a project from the same folder gets the previous one's name, and the application closes at the next save ([report](../IssuesToRaise/WPF-Framework-name-box-gives-the-next-project-the-old-name.md)). | `src/Framework/FrameworkUI/Project Properties/ProjectPropertiesControl.axaml.cs`: `NameTextBox_LostFocus` |
| **Exiting:** Don't Save, or No, leaves the project file as it was. The question about changed analyses and data says that it's about the whole project. (As in RMC-BestFit, an item deleted in the explorer is gone from the file at once, and adding, moving or sorting one can save the project's other changes with it.) | Changes to the project itself, such as its description, are saved anyway ([report](../IssuesToRaise/WPF-Framework-no-on-exit-still-saves-the-project.md)). | `src/Framework/FrameworkUI/Main Window/MainWindow.axaml.cs`: `CloseProject` |

## Numerics 2.3.0

RMC-BestFit 2.0.1 gets its distributions, samplers, optimizers and statistical tests from Numerics 2.2.0. XGoodFit
builds Numerics 2.3.0 (released 2026-11-10) from its source, unchanged, because it fixes two causes of wrong results
([migration plan](migration-plan.md), D16):

- **Bulletin 17C fits near zero skew** could end at a wrong answer and still report Success
  ([report](../IssuesToRaise/RMC-BestFit-b17c-conditional-moments-wrong-near-zero-skew.md)).
- **Water-year block maxima** gave some month-end peaks a date up to two days early
  ([report](../IssuesToRaise/RMC-BestFit-water-year-peak-dates-moved-from-month-end.md)).

So results can differ from RMC-BestFit 2.0.1's. To see by how much, the 170 estimated analyses in RMC-BestFit's example
projects were estimated again with each version, with their saved settings and seeds (Windows x64, 2026-12-31). The
differences below are relative.

| Analyses in the examples | How the results with 2.3.0 differ |
|---|---|
| Univariate (79), distribution fitting (5), point process (3), composite (4), bivariate (16), coincident frequency (4), rating curve (4), time series (17) | Only beyond the digits shown: the curves and limits agree to 2e-10 or better. |
| Mixture (3) | One agrees to 2e-12. In the other two the sampler took another path: at the 1% AEP the curves and limits agree to 0.05%. With three components, the components also swapped places, which the data don't determine. |
| Bulletin 17C with multivariate-normal limits (29) | At the 1% AEP the computed curve moves by at most 0.01% and the limits by at most 0.02%. Nothing on any curve moves by more than 0.13%. |
| Bulletin 17C with bias-corrected bootstrap limits (6) | The computed curves move as little, but **the limits can move by a few percent**: at the 1% AEP by up to 5.0% (Example #6's lower limit, from 6,360 to 6,696 cfs), 4.7% in Example #7, 2.2% in Example #3 and about 0.1% or less in the others. They move more far out in the tail: Example #3's expected curve at an AEP of 1e-6 by 36%. |

The bootstrap's limits move because its fits now succeed. Each of the 1,000 replicates is a fit of its own, and with
2.2.0 some of them stopped at the evaluation limit or fell back to a second optimizer. In Example #7, for instance, 267
replicates fell back and 42 stopped at the limit; with 2.3.0, 6 fall back and none stops there.

In **Input Data**, two hypothesis tests give other p-values, because 2.2.0 calculated them wrongly:

- **Jarque-Bera** now uses the skew and kurtosis that define the test, as R does, and not the bias-corrected ones. In the
  examples p-values move by up to 0.11, and one of 184 crosses 5%: the log-transformed "X Data - Rho = -0.5" in
  `sum-two-normals`, from 0.045 to 0.056.
- **Mann-Whitney** was slightly off when both parts of the record it compares have an odd number of values. In the examples p-values
  move by up to 0.009, and none crosses 1%, 5% or 10%.

The other tests, the summary statistics, plotting positions, autocorrelations and kernel densities are the same to at
least ten decimals. Of the water-year maxima and minima of the examples' time series, 37 of 5,080 dates move, by one or
two days, and no value does.

**Downloads** differ in three ways, according to Numerics' [release notes](https://github.com/USACE-RMC/Numerics/releases/tag/v2.3.0):

- USGS data come from the USGS Water Data API. The service RMC-BestFit 2.0.1 downloads from is due to be retired on
  22 February 2027. The new one limits how many requests can be made without a key, which XGoodFit has no setting for.
- A USGS peak that isn't a number is left out, not stored as 0.
- GHCN snow depths other than zero were 10 times too small.

Statistics that don't apply to an analysis, such as a composite's AIC, are now saved as "not a number" instead of 0. The
application doesn't show them, and RMC-BestFit 2.0.1 opens files that have them.
