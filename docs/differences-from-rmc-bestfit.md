# Differences from RMC-BestFit

XGoodFit aims to do what RMC-BestFit 2.0.1 does. This page lists where it does something else on purpose, because
RMC-BestFit loses users' work or gives a wrong result ([migration plan](migration-plan.md), D12). RMC-BestFit's
other bugs are kept as they are, and described in [`IssuesToRaise/`](../IssuesToRaise/README.md). How the WPF code
was translated to Avalonia is in the [porting guide](porting-guide.md).

Projects stay interchangeable: none of these changes the project file's format.

In the code, each fix is marked with a comment that starts "XGoodFit fix".

## Fixes of bugs that lose work

| What XGoodFit does | What RMC-BestFit 2.0.1 does | Where |
|---|---|---|
| **Input Data:** an edit in the exact, interval, threshold or uncertain table changes the row it's made in. | If an earlier row holds the same values, as new rows do, the edit changes that one instead, and the value typed is lost ([report](../IssuesToRaise/RMC-BestFit-grid-row-edits-change-the-wrong-model-row.md)). | `src/BestFit/RMC.BestFit.App/GUI/Support/DataGrids/`: `ExactDataRowItem`, `IntervalDataRowItem`, `ThresholdDataRowItem`, `UncertainDataRowItem` |
| **Composite analysis:** choosing another component is a step that can be undone, and undoing a later change keeps it. | The choice isn't recorded: it can't be undone, and undoing a later change silently brings the earlier component back ([report](../IssuesToRaise/RMC-BestFit-composite-component-change-not-undoable.md)). | `src/BestFit/RMC.BestFit.UI/Elements/UnivariateAnalysis/CompositeAnalysis.cs` |
| **Bivariate analysis:** undoing or redoing a change to the model keeps the X-Y rows, and the table goes on editing them. | The rows are reset to a single (0, 0), and the next edit is lost or closes the application ([report](../IssuesToRaise/RMC-BestFit-bivariate-undo-detaches-xy-editor.md)). | `src/BestFit/RMC.BestFit.UI/Elements/BivariateAnalysis/BivariateAnalysis.cs`: `RestoreModelFromSnapshot` |
| **Bivariate analysis:** the X-Y rows come back when a project is opened again, from files RMC-BestFit saved too, if the rows are still in them. | The rows are saved, but the project opens with a single (0, 0), which the next save writes over them ([report](../IssuesToRaise/RMC-BestFit-bivariate-xy-ordinates-not-reloaded.md)). It does that with files XGoodFit saved as well. | The same file: `ReadFromTable` |
| **Bivariate analysis:** the results table is empty unless there's a result for each X-Y row. | With more rows than results, as after adding a row during a recalculation, the application closes ([report](../IssuesToRaise/RMC-BestFit-bivariate-adding-xy-rows-during-reprocess-crashes.md)). | `src/BestFit/RMC.BestFit.App/GUI/BivariateAnalysis/Bivariate/BivariateAnalysisControl.axaml.cs`: `BindFrequencyCurveDataGrid` |
