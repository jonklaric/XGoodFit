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
