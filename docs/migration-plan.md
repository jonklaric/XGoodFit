# RMC-BestFit Cross-Platform Port (WPF → Avalonia): Migration Plan

**Status (2026-12-31):** **XGoodFit** ([github.com/jonklaric/XGoodFit](https://github.com/jonklaric/XGoodFit), MIT) · Phases 0 to 7 done, 8 and 9 with open items ([§7](#7-phased-roadmap)) · decisions in [§12](#12-decisions-resolved-2026-10-29) · after-1.0 items in [§13](#13-post-10-backlog)

**Upstream versions analysed** (2026-10-29, pinned in [`upstream.lock`](../upstream.lock)): RMC-BestFit 2.0.1 (`bfce2dd`), WPF-Framework 1.0.5 (`7f897e1`), Numerics 2.2.0 (`7e8e8d1`), hec-dss 7-JA-7 (`1da5976`, the newest release, not `HEAD`; see §7, Phase 0) and hec-dss-dotnet 2.0.3 (`f8f576f`).

---

## 0. Summary

XGoodFit is an unofficial port of RMC-BestFit's Windows desktop application from WPF to Avalonia, for Windows, macOS and Linux. The statistical engine is upstream's, unchanged. The desktop layers are ported 1:1, with the same projects, classes, files and code-behind flow, so the logic is preserved and each upstream release can be ported change by change.

- The libraries it's built on: [§4.2](#42-dependency-stack-all-mitoflzlibpublic-domain-versions-as-of-2026-10-29)
- The decisions behind it: [§12](#12-decisions-resolved-2026-10-29)
- What comes after 1.0: [§13](#13-post-10-backlog)

---

## 1. Goals, non-goals, principles

**Goals**
- Run RMC-BestFit natively on **Windows x64, macOS (Apple Silicon and Intel) and Linux x64** from a single Avalonia codebase, which also replaces the WPF app on Windows.
- Release it as an **unofficial community port under its own name** (§1.1).
- Make it **as visually close to the WPF original as possible**: Light, Dark and Blue VS2013 themes, the same layout, the same plots.
- Change **no** statistical logic and remove **no** functionality.
- Keep `.bestfit` files **bidirectionally compatible** with the Windows WPF release.

**Non-goals (for 1.0):** redesigning the UI; refactoring to MVVM; adding features; changing the model library or Numerics.

**Guiding principles**
1. **Port, don't redesign.** Keep file, class, member and namespace names identical. Re-type, don't restructure: avoid MVVM extraction, renames and "improvements" (they can come later as separate, reviewable changes). Upstream deltas then map 1:1 onto the port.
2. **Leave the model library untouched.** Build `RMC.BestFit` and `RMC.Numerics` from the vendored upstream source (Numerics was 2.2.0, the version RMC-BestFit 2.0.1 uses, until D16 moved it to 2.3.0); the root `Directory.Build.rsp` turns on RMC-BestFit's own `UseLocalRmcNumerics` switch.
3. **Data compatibility is non-negotiable.** Both apps must produce the same SQLite content and the **same plot-settings XML**.
4. **Look-alike over native look.** Reproduce the VS2013 themes. Accept only unavoidable OS differences: font rasterization, and the Linux title bar.
5. **Use an OSS-only dependency stack** (MIT, OFL or public domain) with pinned versions. Wrap third-party controls behind the framework's existing APIs so they can be swapped.
6. **Show parity, don't just claim it.** Use CI on all three OSes, ported tests, file round-trip suites, and plots compared with RMC-BestFit's own exports.

### 1.1 Name and identity (D3)

- **Name: XGoodFit** (chosen 2026-10-29). Keep "RMC" and "USACE" out of product names, since they suggest an official release. Run a quick trademark search before the first public release.
- **Only the branding layer changes:** window title, About box, executable and `.app` names, bundle ID and Velopack pack ID, settings folder, installer and update-feed names. Library and namespace names (`RMC.BestFit.*`, `FrameworkUI`, …) stay identical to upstream, so upstream diffs stay small.
- **Keep the `.bestfit` extension**, because files are shared with RMC-BestFit. Register as an additional "Open with" handler instead of taking over the default when RMC-BestFit is installed.
- **Its own version** (chosen 2026-11-01): XGoodFit numbers its releases from 0.1.0 (`Version` in `Directory.Build.props`, or the release's), which the window title and About box show. Projects still record RMC-BestFit's 2.0.1, so files stay compatible both ways.
- **The Help menu says whose documents are whose** (chosen 2026-11-01): the User Guide, Technical Reference, Example Projects and Terms & Conditions items are RMC-BestFit's and start with "RMC-BestFit"; About is XGoodFit's.
- **Credit and disclaimer** in the About box and README: "Based on RMC-BestFit by the USACE Risk Management Center. Not affiliated with or endorsed by USACE." The 0BSD licence doesn't require attribution; this is about clarity.
- **Licence: MIT** (chosen), plus `THIRD_PARTY_NOTICES.md`. It lists the 0BSD upstream projects and the bundled MIT/OFL components (Avalonia, Dock, ProDataGrid, OxyPlot, AvaloniaEdit, Velopack, Selawik, Cascadia Mono, Caladea, Carlito) as they are adopted, and the BSD-3-Clause HTML Renderer core inside Avalonia.HtmlRenderer (free and open source, as D5 requires).

---

## 2. What the analysis found

### 2.1–2.2 Projects and their portability

The model library (`RMC.BestFit`), `RMC.Numerics`, and WPF-Framework's `DAG`, `DatabaseManager`, `ExpressionParser` and OxyPlot core already targeted plain .NET, with no Windows-only APIs. `RMC.BestFit.UI` used WPF lightly (icons, colours, and the plots it saves); `RMC.BestFit.App` and the rest of WPF-Framework are WPF code, which had to be ported or replaced. `RMC.BestFit.Api` (REST and MCP) is out of scope.

### 2.3 Windows-only code (complete list for the BestFit path)

| Where | What | Cross-platform replacement |
|---|---|---|
| `FrameworkUI/.../Node.cs` | `user32!GetDoubleClickTime` | `PointerPressedEventArgs.ClickCount` / platform settings |
| `FrameworkUI/Recent Files/RecentFiles.cs` | `shell32!SHGetFileInfo` (file-type icon) | App's own `.bestfit` icon |
| `GenericControls/.../FolderBrowser.cs` | `IShellItem` COM folder dialog | `StorageProvider.OpenFolderPickerAsync` |
| `GenericControls/.../RecentFileList.cs` | MRU stored in **Registry** | **Not used by BestFit**, whose recent files are XML (`FrameworkUI/Recent Files`); they stay XML, in the per-user app-data dir (§9.1) |
| `Microsoft.Win32.Open/SaveFileDialog` (47 sites) | Win32 dialogs | `StorageProvider` pickers (WPF filter-string adapter) |
| `DatabaseControls/.../CalculatorHelpWindow` | `WebBrowser` (IE) | **`Avalonia.HtmlRenderer`** (chosen 2026-10-30: managed, the same on every OS, testable headlessly; the help pages are plain HTML 4) |
| `ExpressionParserControls/ExpressionControl` | `RichTextBox` + `FlowDocument` (syntax colouring) | **AvaloniaEdit** |
| App reports (`MCMCReport`, `GMMReport`, USGS raw text), Terms & Conditions | Read-only `RichTextBox` | WpfCompat's read-only `RichTextBox` |
| AvalonDock (`HwndHost`, `HwndSource`, `WindowInteropHelper`) | Win32 windowing | Replaced by Dock.Avalonia |
| `OxyPlot.Wpf/XpsExporter` | XPS printing | **Not used by BestFit**; drop (PDF export remains) |
| `RMC.BestFit.UI/.../DssTimeSeriesReader.cs` + `Hec.Dss` | P/Invoke to native `hecdss` | Same P/Invoke; ship `hecdss` natives for every RID (§9.2) |
| `ApplicationSettingsBase` (`Properties.Settings`) | `user.config` | XML in the per-user app-data dir, as upstream's `UserSettings`; importing an RMC-BestFit install's settings and recent files is still to do (Phase 8) |
| Updater (`SoftwareUpdate.Updater.exe`, `.exe` assumptions) | Windows file-swap updater | Velopack (D7) |

### 2.4 Critical constraints discovered

1. **`.bestfit` files are SQLite databases.** They are opened via `DatabaseManager` → `System.Data.SQLite` 2.0.2 plus `SourceGear.sqlite3`. In 2.0, everything is a P/Invoke to `e_sqlite3`, with natives for win, osx and linux (x64 and arm64), so it should work everywhere. *Validate in Phase 0.* Database passwords can't be supported cross-platform (the legacy codec was removed upstream in 2020). BestFit never calls the password API.
2. **Plot customizations are persisted as XML inside project files.** `PlotSerializer.ToXElement(OxyPlot.Wpf.Plot)` writes them into SQLite columns, and there is a legacy-format fallback. The Avalonia port must read and write **exactly** the same XML.
3. **The OxyPlot fork's core has custom additions:** `NormalProbabilityAxis` and `GumbelProbabilityAxis` (the exceedance-probability axes), plus modified series and `DataPoint` types. Stock `OxyPlot.Avalonia` (which needs `OxyPlot.Core` ≥ 2.2.0 from NuGet) can't be used as-is. Its source must be compiled against the fork. *The port ports the fork's own WPF layer instead (Phase 4).*
4. **DataGrid semantics:**

   | Feature | Uses |
   |---|---:|
   | `SelectionUnit="Cell"` | 53 |
   | `SelectionUnit="CellOrRowHeader"` | 15 |
   | `SelectedCells` | 116 |
   | `CanUserAddRows` | 55 |
   | `DataGridTemplateColumn` | 97 |
   | `CellStyle` | 487 |

   The official Avalonia DataGrid supports **none** of the first three (row selection only, no add-row, no paste) and is **deprecated**.
5. **Synchronous modal UX everywhere.** WPF's `ShowDialog`/`MessageBox` run a nested dispatcher loop. Avalonia's dialogs are `async`. See §5.3.
6. **Hidden WPF behaviours the port must reproduce:**
   - WPF bindings format with **en-US** unless `Language` is overridden, and it isn't here. That's why the screenshot shows `4/3/2026 6:31:11 AM`. Avalonia uses the OS culture.
   - `Visibility.Hidden` (keeps layout space) has no Avalonia equivalent.
   - `ValidationRule` doesn't exist in Avalonia.
   - The default `UpdateSourceTrigger` differs for `TextBox.Text` (only 6 bindings are affected).
7. **HEC-DSS** (DSS time-series import) only resolves today through a sibling checkout and a Windows-only pre-build step.
   - HEC publishes win/linux x64 natives for every version, but macOS only for `7-JA-7` (single-arch, needs macOS 14+, unbundled `libz` rpath).
   - There's **no linux-arm64** build and **no NuGet package**.
   - The C library is MIT and builds with CMake (C only), so it can be built in CI.

---

## 3. Approaches considered

| Option | Effort | Pros | Cons |
|---|---|---|---|
| **A. Native Avalonia port** *(recommended; what you asked for)* | High | Fully open source (matches 0BSD); idiomatic; long-term maintainable; free dependency stack | Largest effort; needs disciplined parity testing |
| B. Avalonia XPF (commercial WPF-compatible runtime) | Low–Med | "Change one SDK reference"; keeps XAML; Avalonia's own blog says XPF is often the better start for apps heavy in DependencyProperty, DataTrigger and code-behind, which this app is | Per-app licence (Internal €9.5K, Business €29.5K, Enterprise from €124.5K); closed runtime, so outside contributors can't build it freely; `HwndHost` (used by AvalonDock's auto-hide) "unlikely" to be supported; no OSS/government programme found |
| C. Uno / MAUI / web rewrite | Very high | — | Uno uses WinUI XAML (not WPF), MAUI has no Linux desktop, a web app discards the UI; none preserves the look cheaply |

---

## 4. Target architecture

### 4.1 Repository layout

**Standalone (D11): all code needed to build is in this repository.** The upstream code is vendored in `upstream/`, not fetched or linked as submodules, which would have downloaded RMC-BestFit's whole history, over 1 GB. [`upstream/README.md`](../upstream/README.md) says what is copied, from where, and how it's kept byte-identical.

The portable upstream projects compile **directly from `upstream/` via `ProjectReference`**, never copied. They are the OxyPlot core fork, `DatabaseManager`, `ExpressionParser`, `RMC.Numerics` and `RMC.BestFit`. HEC's `Hec.Dss` wrapper sources also compile unmodified, all but `DssNative.cs` (Phase 0), but through an XGoodFit project, because the wrapper's own project file downloads Windows-only binaries. The native `hecdss` library is built from `upstream/hec-dss` with CMake (§9.2). Ported files keep the upstream relative path, so `diff upstream/<file>.xaml src/<file>.axaml` is always meaningful. Product branding comes from a few properties in `Directory.Build.props`: name, executable, bundle ID, Velopack pack ID and settings folder.

### 4.2 Dependency stack (all MIT/OFL/zlib/public domain; versions as of 2026-10-29)

| Need | Package | Version | Notes |
|---|---|---|---|
| UI framework | `Avalonia`, `Avalonia.Desktop`, `Avalonia.Themes.Simple` | 12.1.4 | Base templates for anything we don't restyle |
| Docking | `Dock.Avalonia.AvalonDock` (wieslawsoltes) | 12.1.0.13 | AvalonDock's API (namespace `AvalonDock`) and layout XML over Dock's controls: tabs, tool panes, auto-hide, floating, drag-and-drop docking |
| Data grid | `ProDataGrid` (wieslawsoltes) | 12.1.0.x | Cell, `CellOrRowHeader` … selection; `SelectedCells`; `CanUserAddRows`; TSV copy **and paste** |
| Charts | The fork's `OxyPlot.Wpf`, ported (`src/Framework/OxyPlot`) | fork | Declarative `Plot` with Avalonia-element series and axes, on the fork's core; oxyplot-avalonia is the reference |
| Code editor | `Avalonia.AvaloniaEdit` | 12.0.0 | Expression editor with syntax colouring |
| HTML help | `Avalonia.HtmlRenderer` | 12.0.0 | MIT, with the BSD-3-Clause HTML Renderer core; no native web view to ship (WebView2, WebKitGTK, WKWebView) |
| Tests | `Avalonia.Headless` | 12.1.4 | MSTest via a manual `HeadlessUnitTestSession` |
| SQLite | `System.Data.SQLite` + `SourceGear.sqlite3` | 2.0.x / 3.50.x | Same as upstream; fallback `Microsoft.Data.Sqlite` |
| DSS import | HEC `hec-dss` (C) + `Hec.Dss` wrapper (C#), from pinned source; zlib | 7-JA-7 / 2.0.3; 1.3.1 | Natives built per RID in CI (§9.2). The wrapper has no licence file and is treated as MIT for now (R17) |
| Fonts | Selawik · Cascadia Mono · Caladea · Carlito (all OFL) | 1.01 · 2407.24 · Google Fonts `6157dfa` | Substitutes for Segoe UI, Consolas, Cambria and Calibri off Windows (`Themes.ThemeFonts`) |
| Packaging/updates | `Velopack` (D7) | 1.2.x | Setup/MSI, `.app`/`.pkg`, AppImage; GitHub Releases; deltas; signing and notarization |

Rejected or avoided:
- Avalonia **Pro** TreeDataGrid / Rich Text Editor (€899/seat/yr; needs a licence key, so outside contributors couldn't build).
- **XPF**, see §3.
- The official **deprecated** `Avalonia.Controls.DataGrid`.

### 4.3 Component mapping

The [porting guide](porting-guide.md) (§3 and §4) says what each WPF control, property and class becomes. Two mappings are choices of a library:

| WPF (today) | Avalonia (port) |
|---|---|
| AvalonDock + VS2013 theme, `XmlLayoutSerializer` | `Dock.Avalonia.AvalonDock` with the same layout classes and `XmlLayoutSerializer`, plus a VS2013 Light/Dark/Blue dock theme. Projects store AvalonDock layout XML (`AvalonDockLayout`), so it must stay readable both ways: a sample project's layout loads and saves byte for byte |
| `RichTextBox` (editable expression) | AvaloniaEdit |

### 4.4 The `WpfCompat` shim layer

`src/Framework/WpfCompat` gathers the API differences in one small, well-tested assembly, so the 40K-line App code-behind stays close to upstream. The [porting guide](porting-guide.md) names each shim where it's used.

Shims are for **high-frequency, semantically equivalent** APIs only. Everything else is ported idiomatically.

---

## 5. Porting rules (applied file by file)

### 5.1 Per-file recipe
The [porting guide](porting-guide.md) is the recipe. Two rules frame it:
- Start with reflection bindings (`<AvaloniaUseCompiledBindingsByDefault>false`); adopt `x:DataType` later.
- Done = it builds without warnings, its ported tests pass, its captures match the WPF app in all 3 themes, and a behaviour checklist has been run against the WPF app.

### 5.2 Behavioural gotchas (must not silently change logic)

| WPF behaviour | Avalonia default | Port rule |
|---|---|---|
| Bindings format with **en-US** (no `Language` override in this code) | OS culture | Route all binding/`StringFormat` formatting through one `FormattingCulture` setting, defaulting to en-US for parity (D8; mechanism verified in Phase 0). Code-behind keeps `CurrentCulture` as today. Switching to the OS locale later is then a setting plus a test pass (§13). **Charts are different:** OxyPlot axis labels already use the OS culture in the WPF app (verified on an en-AU machine), so plots keep `CurrentCulture` |
| `TextBox.Text` default `UpdateSourceTrigger=LostFocus` | Immediate | Add explicit `LostFocus` to the 6 affected bindings and to custom text controls that relied on it |
| `Visibility.Hidden` reserves space (177 uses) | No equivalent | Compat `Hidden` = `Opacity=0` + `IsHitTestVisible=false` |
| `ValidationRule` (18), `ValidatesOnDataErrors` (2) | Not supported | Converter or exception-based data validation, same messages |
| Synchronous `ShowDialog` / `MessageBox` (nested loop) | `async` | §5.3 |
| `Loaded`, focus scopes, keyboard navigation, mouse-wheel routing | Subtly different | Covered by ported tests + UAT scripts |
| DataGrid edit-commit timing (`CommitEdit` 6×, `BeginEdit` 2×) | ProDataGrid semantics | Explicit tests per grid |

### 5.3 Dialog strategy (decided in Phase 0; revised 2026-10-30)
- **Default: synchronous, as in WPF.** WpfCompat gives the ported code WPF's blocking calls:
  - `ShowDialog()` returning `DialogResult`, `MessageBox.Show`, the file and folder dialogs, and the clipboard.
  - They wait in a nested dispatcher frame: Avalonia 12's public `Dispatcher.PushFrame`, the mechanism WPF itself uses.
  - The volume decided it: 604 `Visibility` assignments, 103 `MessageBox.Show`, 33 `ShowDialog()`, 40 file dialogs and 18 clipboard calls. Upstream's control flow (property setters, deep call chains, `Closing` handlers) stays as it is.
  - Nested frames work on Win32, macOS, X11 and Wayland. One X11 repaint issue is open (#22195), and the Linux test pass must cover it.
- **Async where it's natural:** new code, and sites where a nested loop causes trouble, can await Avalonia's APIs directly.
- **Window `Closing`:** cancel, then show the "save changes?" prompt, then call `Close()` again if needed.

---

## 6. Visual fidelity strategy

For 1.0, every OS gets the same VS2013 look, including the in-window menu bar (D4); macOS-native conventions come after 1.0 (§13).

1. **Palettes 1:1.** Port `LightColors`/`DarkColors`/`BlueColors.xaml` (~460 resources each) and `ColorKeys.cs` verbatim. Only the XML namespace changes.
2. **Control templates.** Port each of the ~31 theme XAML files (Button … DataGrid, Calendar, Menu, TabControl, TreeView, ScrollBar, Expander, MetroWindowStyle) to `ControlTheme`s that reproduce the WPF visual tree: borders, padding, glyph paths, sizes. Then port the FrameworkUI-, OxyPlotControls- and App-level styles (`BestFitStyles.xaml`, `IconDictionary.xaml`).
3. **Docking chrome.** Build a VS2013-style Dock theme (pane headers with the dotted grip, pin/close glyphs, document tab strip and overflow) in all 3 variants. *Done (2026-10-30): `FrameworkUI/Themes/VS2013/Dock`, XGoodFit's own theme from upstream's colours and key names; against upstream's screenshots, pane edges, captions and tabs match within a pixel and colours within JPEG noise.*
4. **Typography.** WPF defaults are Segoe UI at 12 DIP. Use real Segoe UI/Consolas on Windows. Elsewhere, use embedded **Selawik** (Segoe UI metric fallback; check its shorter line height) and **Cascadia Mono**. Turn on subpixel antialiasing on Windows to match ClearType. *Done (2026-10-30):* `Themes.ThemeFonts.UseThemeFonts()` embeds Selawik, Cascadia Mono, and Caladea and Carlito (metric-compatible with Cambria and Calibri, which upstream names for its f(x) icon glyphs and one expander header). Outside Windows it maps each Windows font to its substitute and makes Selawik the default family; every application builder calls it (the App too). Before it, a named Windows font fell back to the platform's default, which differs per OS and is missing on GitHub's Linux runner.
5. **Geometry.** Both frameworks use 96-DIP units, so sizes, margins and vector icons (~1,000 `Path` geometries) carry over unchanged.
6. **Window chrome.**
   - Windows: custom caption matching `MetroWindow`.
   - macOS: extended client area with native traffic lights.
   - Linux: native decorations (the only intentional visual difference).
7. **Plots.** Use the same OxyPlot core, so layout maths are identical. Differences come only from text measurement and the renderer.
8. **Checking parity.** Tests compare the plots, point for point, with RMC-BestFit's own exports of the examples; a person compares captures of the views, in each theme, with RMC-BestFit's screenshots.

---

## 7. Phased roadmap

The sizes are relative, for one developer with AI-assisted porting: S ≈ ≤2 wk, M ≈ 2–4 wk, L ≈ 4–8 wk, XL ≈ 8+ wk.

### Phase 0: Groundwork & de-risking spikes (M)
**Done (2026-10-30).** CI builds and tests on Windows, macOS and Linux. Upstream's portable suites pass there, but for the tests `scripts/run-upstream-tests.sh` leaves out, with its reasons. All 32 example projects read identically on every OS (`tools/ProjectProbe`). HEC-DSS is built from source for all four RIDs ([`native/README.md`](../native/README.md)), and `src/Hec.Dss` ships it. The spikes settled the libraries (§4.2, §4.3), dialogs (§5.3), culture (§5.2) and fonts (§6).

- Don't register personal machines as self-hosted runners for a public repo: pull requests from forks could run code on them.

**Findings**

- **The same locale formats dates differently by OS.**
  - .NET on Windows uses Windows' regional data: en-AU is `d/MM/yyyy`, so `2/01/2011`.
  - On macOS and Linux it uses ICU data: en-AU is `d/M/yyyy`, so `2/1/2011`.
  - .NET on macOS does pick up the system locale even when launched without `LANG`.
  - So Windows output matches WPF exactly, and macOS/Linux follow their native conventions. Cross-OS screenshot comparisons must pin one culture.
- **The upstream default connection uses WAL journal mode.** It converts any non-WAL database when opened and creates `-wal`/`-shm` side files. Tools such as the probe therefore read temporary copies, and the file-compatibility suite must do the same.
- **HEC-DSS usage is read-only.** BestFit reads DSS files only: open, catalogue paths, read time series. It goes through HEC's `Hec.Dss` wrapper (2.0.3, net9.0, 31 native calls), plus one direct call, `hec_dss_tsGetDateTimeRange`, which is present in the current C library.
  - The wrapper ships only win-x64 and linux-x64 natives (HEC build 7-IU-6), and its pre-build step (PowerShell + 7-Zip download) only works on Windows.
  - **Which C library version: release 7-JA-7, with corrected wrapper declarations.** BestFit ships HEC's prebuilt 7-IU-6, which has no source tag.
    - **No hec-dss release matches wrapper 2.0.3.** In March and April 2025 (HEC PRs #271 and #280), five of the 31 functions it declares gained trailing parameters, and in November 2025 (#341) a sixth gained one in the middle. The wrapper was never updated:
      - the reads `hec_dss_tsRetrieve` and `hec_dss_pdRetrieve` gained a time-zone output buffer and its length;
      - the writes `hec_dss_tsStoreRegular`, `hec_dss_tsStoreIregular` and `hec_dss_pdStore` gained a time zone, and the first two a storage flag;
      - `hec_dss_gridStore` gained `compressionSize` among its parameters.
    - **Pairing 2.0.3 with any later native is unsafe.** The missing arguments are leftover stack values, and the read functions write the record's time zone through that "buffer" whenever a record has one. BestFit's import uses `hec_dss_tsRetrieve`, and its tests create DSS files with the store functions.
    - **The last matching source isn't practical.** That is `ee6dff5` (February 2025), and its `hecdss` links HEC's Fortran library, so every platform would need a Fortran toolchain, and macOS builds would have to bundle the Fortran runtime.
    - **HEC's `main` can't be followed either.** After 7-JA-7 it also inserts two parameters (`cnotesBuffer`, `cnoteSize`) in the middle of `hec_dss_tsRetrieve`.
    - **So: 7-JA-7**, the newest release: CMake, C only, no Fortran. HEC's CI builds and tests it on Windows, Linux and macOS. It is paired with a ported `DssNative.cs` that declares the six functions with their current parameters, and keeps the old C# signatures as overloads that behave like 7-IU-6 (no time zone, passed as `""` because 7-JA-7 calls `strlen` on it; `REPLACE_ALL` and `DELETE_INSERT` storage as at `ee6dff5`; grids not pre-compressed), so every other wrapper file compiles unmodified. The new `hec_dss_api_version()` lets that file reject a mismatched native at load time ("0.3.0" for 7-JA-7), with the `DllNotFoundException` BestFit already handles; the same checked library answers `RMC.BestFit.UI`'s own `DllImport("hecdss")`.
    - **The other 22 declared functions match 7-JA-7 parameter for parameter** (a test checks every declaration against `hecdss.h`). Three more no longer exist: `hec_dss_convertToVersion7`, used only by `DssWriter`'s v6 conversion, and two `hec_dss_deprecated_ifltab*` helpers that nothing calls. .NET binds P/Invokes on first call, so they're harmless.
    - **DSS 6 files aren't a regression.** 7-JA-7 dropped DSS 6 support, and BestFit can't import them today either: 7-IU-6's `hec_dss_open` returns -700. 7-JA-7's fails inside `zopen` instead, which would read "Error opening DSS file", so `DssNative.cs` maps it back to -700 and BestFit's "This library only supports DSS version 7 files".
    - **Windows parity with 7-IU-6:** checked against BestFit 2's own `Hec.Dss.dll` and `hecdss.dll` (byte-identical to HEC's 7-IU-6), loaded side by side when `XGOODFIT_BESTFIT_REFERENCE` names a BestFit install. BestFit's example reads identically (every record, series and block read), and 20 of HEC's files read the same, with two expected differences: HEC's DSS-255 fix gives three series in `CantSaveEdits4.dss` the units and type 7-IU-6 left blank (the values are identical), and some records' quality flags change on every run in both libraries (BestFit doesn't read them).
    - **Found while building:** HEC's library writes to a fixed `/tmp` on Linux and macOS when squeezing files or sorting catalogues (BestFit's unsorted catalogue never does). Linux natives need the glibc they were built with or later, so release builds should come from an older distribution (Phase 8). The macOS dylibs are only ad-hoc signed, so the app's signing must cover them (Phase 8). BestFit's error message names `hecdss.dll`; the App port should word it for every OS.
    - **Upstream quirks kept:** the wrapper passes catalogue filters without a terminating null; the quality array isn't trimmed to the values read; `IsDPartARange()` is true for `TS-PATTERN`.
  - **Build-time downloads:** hec-dss's CMake build fetches zlib (tag v1.3.1) and HEC's test data (unpinned `master`) while configuring. XGoodFit's own top-level CMake file (`native/hecdss`) uses the vendored zlib and the pinned test data instead, so it needs no network access.
  - **Licensing:** the C library (`hec-dss`) is MIT, but the .NET wrapper repo (`hec-dss-dotnet`) has **no licence**: no file, no source headers, no GitHub licence metadata. HEC's sample data (`dss-test-data`) has none either, but it's only used by tests and never redistributed.
    - **Working assumption (2026-10-29): treat the wrapper as MIT, like the C library, for now.** Confirm with HEC before the first public release (R17).
    - Fallback: implement the small read-only API slice BestFit uses (`DssReader`, catalogue, `DssPath`, `TimeSeries`) directly over the MIT C library, verified against the official wrapper on the same DSS files.

### Phase 1: Foundation (M)
**Done (2026-10-30):** `WpfCompat` (§4.4), `FrameworkInterfaces`, and `Themes`: the three palettes, the embedded fonts and WPF's defaults. `tools/ThemeGallery` shows them.

### Phase 2: Walking-skeleton shell (`FrameworkUI`) (L)
**Done (2026-10-30):** the main window, project explorer, properties host, Message Window and their dialogs, with docking on `Dock.Avalonia.AvalonDock` in XGoodFit's own VS2013 theme (§4.3, §6). §13 lists what docking still lacks.

### Phase 3: Control library (`Themes` templates + `GenericControls`) (XL)
**Done (2026-10-30):** a theme for every standard control upstream uses, and the part of `GenericControls` BestFit uses; its project file lists what isn't ported (D10). The rules that came of it are in the [porting guide](porting-guide.md), and the remaining gaps in §13.

### Phase 4: Plotting (L)
**Done (2026-10-30):** the fork's WPF layer is ported, rather than vendoring OxyPlot.Avalonia (decided 2026-10-30). That keeps the fork's own classes and changes (the declarative `Plot` with dirty-tracked synchronisation, the DrawingVisual backend, the probability axes, `ExtrapolationLineSeries`, `Serialization`), with oxyplot-avalonia as the reference for the Avalonia parts.
Its tests compare the plot XML, byte for byte, with what the WPF fork writes. `OxyPlotControls` is ported on it.

### Phase 5: Numeric, database & expression controls (L)
**Done (2026-10-30):** `ExpressionParserControls` on AvaloniaEdit, `DatabaseControls` (`TableViewer` and every window it opens), and the part of `NumericControls` BestFit uses; its project file lists what isn't ported (D10). The upstream bugs found and kept are written up in [`IssuesToRaise/`](../IssuesToRaise/README.md).

### Phase 6: BestFit project layer (`RMC.BestFit.UI`) (M)
**Done (2026-10-30):** the project layer is ported, and upstream's tests of it run unchanged. The file-compatibility suite opens and saves every example project and compares each saved file, cell by cell, with RMC-BestFit's: [`Golden/README.md`](../tests/BestFit/RMC.BestFit.FileCompat.Tests/Golden/README.md).

### Phase 7: BestFit App, in vertical slices (XL)
**Done (2026-10-31):** every view and window is ported, and every upstream App test runs against the port. XGoodFit's own tests compare the views with RMC-BestFit's exports, open every element of every example (the example tour), and follow the walkthroughs step by step ([`docs/walkthrough-coverage/`](walkthrough-coverage)).

### Phase 8: Platform integration & distribution (L)
**Built (2026-10-30):** [`packaging/README.md`](../packaging/README.md) describes the packages, their signing and the workflow that makes them, and [`install.md`](install.md) how to install them.
- Still open: a real release-to-release update; Developer ID signing and notarization (if notarization rejects Velopack's `codesign --deep`, use `--signDisableDeep`); importing MRU and settings from an existing RMC-BestFit install; checks on KDE and X11; SignPath; a DMG if wanted. The bundle declares macOS 12.0, the highest minimum among its binaries; set it to .NET 10's own minimum before release.

### Phase 9: Verification & release (M)
- Numerical reproducibility on every OS: **done (2026-10-31).** [`docs/reproducibility.md`](reproducibility.md) has the method and the findings.
- Visual parity sign-off (view × theme × OS).
- **Bidirectional file matrix** (WPF 2.0.x ↔ port): **done (2026-10-31).** CI's job "RMC-BestFit opens the port's files from every OS" checks it; [`Golden/README.md`](../tests/BestFit/RMC.BestFit.FileCompat.Tests/Golden/README.md) says how, and what it found.
  - Not covered: text that RMC-BestFit stores as given keeps the line ends it was given through RMC-BestFit's save, such as a multi-line description typed on macOS or Linux (the text reads the same). The project's dock and explorer layouts are written only by the GUI, so these files don't contain them. D13's fixed date format will remove the narrow no-break spaces; this job checks that RMC-BestFit still reads the dates.
- Performance benchmarks versus WPF: large time-series grids, MCMC plots, startup.
- Keyboard and accessibility pass.
- A "known differences" page (D12): **done** ([`docs/differences-from-rmc-bestfit.md`](differences-from-rmc-bestfit.md)); each new difference is added to it.
- RC → beta testers → 1.0.

---

## 8. Testing & verification

| Layer | How |
|---|---|
| Model/numerics | Upstream suites unchanged, run on win/mac/linux × x64/arm64 (the verification suite weekly); every estimated example analysis re-estimated on each OS and by RMC-BestFit 2.0.1 on Windows, and compared ([`docs/reproducibility.md`](reproducibility.md), weekly); differences beyond tolerance are reported upstream (this is life-safety software) |
| Framework controls | Unit and headless tests for compat shims, grid clipboard, add-row, validation, undo/redo |
| Project layer | Ported `RMC.BestFit.UI.Tests` (711) on Avalonia.Headless; most become plain tests once WPF/STA is gone |
| App | Ported `RMC.BestFit.App.Tests` (465); MSTest via a manual `HeadlessUnitTestSession` |
| File compatibility | Round-trip all 32 example projects; exact plot-XML fixtures from WPF; WPF opens, saves and reopens the files the port saved on each OS, and four it changed (Windows CI job "RMC-BestFit opens the port's files from every OS") |
| Visual parity | Plots against RMC-BestFit's exports; captures per view × theme, compared by eye (§6) |
| Acceptance | The `examples/` tutorial walkthroughs become UAT scripts run on each OS |

---

## 9. Platform integration & distribution

### 9.1 Per-OS concerns
- **Paths:** one `AppPaths` helper.

  | OS | Location |
  |---|---|
  | Windows | `%AppData%`, `%LocalAppData%` |
  | macOS | `~/Library/Application Support/XGoodFit` |
  | Linux | XDG dirs (`~/.config`, `~/.local/share`) |

  Linux file systems are case-sensitive, so resource and asset names must match exactly.
- **Shortcuts and menus:**
  - Ctrl becomes Cmd on macOS (WpfCompat's `ApplicationCommands` and `ModifierKeys`).
  - The in-window menu is kept on every OS for 1.0 (D4); the macOS global menu (`NativeMenu`) comes after 1.0 (§13).
- **File association:** `.bestfit` on all three OSes, including opening files from Finder or a file manager.

### 9.2 HEC-DSS natives
- Build `libhecdss` per RID in CI from the pinned `hec-dss` source (7-JA-7) and zlib, linked statically (done: `native/build-hecdss.sh`; the library loads only the OS's C runtime).
- Ship the natives under `runtimes/<rid>/native/`.
- If they're missing at runtime, DSS import shows a clear "not available on this platform" message instead of crashing.

### 9.3 Updates
**Decision (D7): Velopack** (MIT), on every OS. It covers:
- Windows Setup/MSI, macOS `.app`/`.pkg` and Linux AppImage packages;
- GitHub Releases as the update feed;
- delta updates;
- built-in signing and notarization.

The port publishes releases from its own repository. `SoftwareUpdate`'s `IUpdateService` stays, so the main window's update UI is unchanged; `XGoodFit.Platform.VelopackUpdateService` implements it (same states, events and skipped versions), and upstream's `GitHubUpdateService` and updater exe go unused. Velopack is pinned at 1.2.161.

Velopack is a fast-moving 1.x release, so pin its version. Note that its macOS updater checks file hashes, not the code signature.

---

## 10. Tracking upstream

USACE is actively developing BestFit (2.0.1 shipped recently).

1. **Baseline pins.** `upstream.lock` records the upstream commit every ported file came from, and `upstream/` holds that exact code.
2. **For each upstream release:**
   - Bump the commit in `upstream.lock` and run `scripts/vendor-upstream.sh <name>`. The new upstream code is staged, byte-identical to the new commit.
   - Review the upstream changes with `git diff --cached -- upstream/RMC-BestFit/src/RMC.BestFit.App upstream/RMC-BestFit/src/RMC.BestFit.UI` (and the framework).
   - Port each hunk to the mirrored file in `src/`, and commit the re-vendored code and the port together.
   - Re-run the App and file-compatibility suites.
3. **Model-library changes need no porting** (they are compiled from the pinned source or taken from NuGet).
4. **Keep the 1:1 structure.** This is what makes step 2 cheap.
5. **Move the HEC-DSS pins and the ported `DssNative.cs` together.** Before bumping `hec-dss`, compare every function the wrapper declares with the new `hecdss.h`, parameter for parameter, and update `DssNative.cs` to match. Then re-run the DSS suites on every OS. HEC's `main` after 7-JA-7 already changes `hec_dss_tsRetrieve` again (Phase 0 findings).

---

## 11. Risk register

| # | Risk | L | I | Mitigation |
|---|---|:-:|:-:|---|
| R1 | ProDataGrid gaps or abandonment (single maintainer, created Jul 2025) | M | H | Pin; wrap behind `CopyPasteDataGrid` API; MIT, so we can fork |
| R2 | The ported plotting layer doesn't render identically to WPF's | M | H | WPF-written fixtures; plots compared with RMC-BestFit's exports |
| R3 | Plot-XML incompatibility breaks `.bestfit` round-trip | M | H | Golden WPF fixtures; exact-XML tests; schema frozen |
| R4 | Async dialog conversion changes control flow | M | M–H | Dialogs wait, as in WPF (§5.3); tests per site |
| R5 | HEC-DSS natives needed on every OS at 1.0 (D6), but HEC publishes macOS only for 7-JA-7 (`libz` rpath) and the pre-build step is Windows-only | M | H | Build from source in CI for win-x64, linux-x64, osx-arm64 and osx-x64; sign with the app; keep a clear "not available" message as a safety net |
| R6 | Dock.Avalonia can't match AvalonDock look or behaviour (auto-hide, Wayland floating) | M | M | Custom theme (done 2026-10-30; matches the screenshots within a pixel); managed floating windows on Linux |
| R7 | Silent behaviour changes (culture, `UpdateSourceTrigger`, `Hidden`, validation, focus, `Loaded`) | H | M | §5.2 rules, grep/analyzer checks, ported tests, UAT |
| R8 | Upstream drift during a multi-month port | H | M | §10 process |
| R9 | Cross-platform floating-point differences in results | L–M | H | Run test/verification suites per RID; document tolerances |
| R10 | macOS signing/notarization pipeline (Developer ID provided, D5) breaks or leaks credentials | L | M | Velopack signing + notarization on GitHub macOS runners; certificates and notary key in encrypted secrets; Gatekeeper test on a clean user account |
| R11 | Linux: no custom chrome on X11; Wayland backend experimental | H | L | Native decorations; default XWayland |
| R12 | Font metrics (Selawik vs Segoe UI line height) cause clipping | M | L–M | Embedded fonts; captures compared by eye |
| R13 | Performance (big grids, dense plots) | M | M | Benchmarks in Phase 9; virtualization tuning |
| R14 | `System.Data.SQLite` 2.0 untested upstream on macOS/Linux | L–M | H | Phase 0 validation; fallback `Microsoft.Data.Sqlite` inside `DatabaseManager` |
| R15 | Unsigned Windows builds (free-only, D5) trigger SmartScreen warnings | H | L–M | Apply to the SignPath Foundation (free signing for OSS); otherwise document "More info → Run anyway" |
| R16 | Name conflicts with a trademark, or users mistake the port for an official USACE release | L | M | Distinct name plus trademark search; disclaimer in the About box and README (§1.1) |
| R17 | HEC's .NET wrapper (`hec-dss-dotnet`) has no licence, so it may not be safe to redistribute; DSS import is required at 1.0 (D6) | M | H | Working assumption: treat it as MIT, like the C library (2026-10-29); confirm with HEC before the first public release. Fallback: own read-only wrapper over the MIT C library, verified against the official one |
| R18 | HEC changes `hecdss` function signatures without updating the .NET wrapper (already happened: 2.0.3 matches no hec-dss release), so a mismatched pair corrupts memory instead of failing | H | H | Mitigated (2026-10-30): ported `DssNative.cs` matching the pinned native; a mismatched native is rejected at load (`hec_dss_api_version()`); a test compares every declaration with `hecdss.h`, parameter for parameter; DSS read tests on every OS (§10) |

---

## 12. Decisions (resolved 2026-10-29)

| # | Decision | Answer | What it changes |
|---|---|---|---|
| D1 | Goal and home | Own community port, in this repo | Monorepo layout (§4.1); upstream vendored at the pins in `upstream.lock` (D11) |
| D2 | Platforms | Windows x64, macOS arm64 + x64, Linux x64; more later | CI matrix and HEC-DSS natives for 4 RIDs; arm64 Linux/Windows moved to §13 |
| D3 | Windows | One Avalonia codebase, replacing WPF on Windows too; a new product name is welcome | Branding layer and naming (§1.1) |
| D4 | Look on macOS/Linux | Identical look for 1.0; native macOS conventions later | In-window menu everywhere, Cmd shortcuts on macOS; native conventions in §13 |
| D5 | Budget | Free/open-source only; you provide an Apple Developer ID | macOS signed and notarized; Windows unsigned unless free OSS signing is obtained (R15) |
| D6 | DSS import | Required on every platform at 1.0 | HEC-DSS natives built and signed for all 4 RIDs, on Phase 0's critical path (R5) |
| D7 | Install and update | Velopack | Replaces `SoftwareUpdate`; this repo's GitHub Releases are the feed (§9.3) |
| D8 | Locale | US formats for parity now; follow the OS locale eventually | Central `FormattingCulture` (default en-US) from Phase 1 (§5.2); the switch is in §13 |
| D9 | Test hardware | M4 Pro MacBook Pro over Tailscale | macOS arm64 dev/test, x64 via Rosetta 2; Linux x64 on an Ubuntu 26.04 GNOME (Wayland) desktop |
| D10 | Framework scope | BestFit only; the whole framework later | Port only what BestFit uses; keep notes for a later framework port (§13) |
| D11 | Self-containment (2026-10-30) | As standalone as possible: all code needed to build lives in this repo, citing the original repos | Upstream code vendored byte-identically in `upstream/` with a provenance README (§4.1); RMC.Numerics built from source; only NuGet packages and optional sample data are downloaded |

### 12.2 Decisions of 2026-10-31

| # | Decision | Answer | What it changes |
|---|---|---|---|
| D12 | Upstream bugs that lose data | Fix them in the port, and document every such change | The fixes (and every other deliberate difference) are listed in [`docs/differences-from-rmc-bestfit.md`](differences-from-rmc-bestfit.md); upstream's other bugs stay as they are and are documented in `IssuesToRaise/` |
| D13 | Dates in project files | A fixed format for now: what RMC-BestFit writes on a US machine (`M/d/yyyy h:mm:ss tt`, UTC) | Project and element dates load and save the same in every culture; choosing an import's date format comes after the port (§13) |
| D14 | Icon | An XGoodFit logo broadly like RMC-BestFit's, with an X: distinct, and cross-platform | Replaces the stand-in icon in the packages and the window |
| D15 | Upstream issues | Keep collecting them in `IssuesToRaise/`; the user contacts USACE/HEC-RMC about how to report them | Nothing is posted upstream |

### 12.3 Decision of 2026-12-31

| # | Decision | Answer | What it changes |
|---|---|---|---|
| D16 | Numerics 2.3.0 before RMC-BestFit uses it | Yes | Fixes wrong Bulletin 17C results near zero skew and the dates of some water-year peaks, and downloads USGS data from the service that replaces the one retiring on 2027-02-22. Results can differ from RMC-BestFit 2.0.1's, which uses 2.2.0: [differences](differences-from-rmc-bestfit.md#numerics-230) |

---

## 13. Post-1.0 backlog

- **macOS-native conventions (D4):** global menu bar (`NativeMenu`), the app menu (About, Settings, Quit), standard Mac shortcuts and window behaviour.
- **OS locale for dates and numbers (D8), with a user override.** First test parsing and formatting under e.g. en-AU and de-DE, including grid paste and CSV import. NumericUpDown and NumericSlider then need their bindings to parse in the culture their text is formatted in ([issue draft](../IssuesToRaise/WPF-Framework-numericupdown-numericslider-misread-values-on-comma-decimal-machines.md)).
- **Importing data (the user's request, 2026-10-31):** choose the date format of an imported file, and a dedicated CSV importer that selects which columns to import and their formats.
- **A humorous title** such as "GoodEnoughFit" (the user's idea, 2026-10-31; not now).
- **Let closed views go (upstream leaks, as in RMC-BestFit):** a closed document's view stays in memory for as long as its element, because two upstream roots hold it: the view stays subscribed to its element (`IssuesToRaise/RMC-BestFit-views-not-released-after-close-or-replace.md`), and OxyPlotToolbar never detaches the handlers it adds to its plot's annotations. Fixing one without the other frees nothing. A fix would release the view when its document closes, then detach the toolbar's annotation handlers on Unloaded and reattach them on Loaded. Releasing the view needs care: Avalonia's two-way bindings write into a source their path has left, so clearing a view's element can write into it. The walkthrough tests do both by reflection (`WalkthroughTesting.CloseDocuments`). It changes no behaviour, so it needs the user's OK only as a difference from RMC-BestFit.
- **More architectures (D2):** Linux arm64 and Windows arm64, which need HEC-DSS natives for those RIDs.
- **The rest of WPF-Framework (D10)**, reusing the BestFit lessons, for RMC-RFA, TotalRisk and LifeSim.
- **Avalonia's native Wayland backend**, once it's no longer experimental.
- **Gradual MVVM extraction and compiled bindings**, where they don't make re-porting upstream changes harder.
- **Small gaps in the ported controls:** an auto-hide flyout's caption stays inactive (the docking adapter doesn't activate its pane); Shift+click after keyboard navigation extends a grid's selection from the last clicked cell (ProDataGrid keeps its click anchor private); a combo box's drop-down is at most 360 pixels high, where WPF's is a third of the screen.
- **OxyPlot's own tests on macOS and Linux:** the test assembly requires an STA thread, so `scripts/run-upstream-tests.sh` runs them only on Windows.

---

## Appendix A: References

**Avalonia migration docs** (each page is also served as Markdown by appending `.md`)
- Index: https://docs.avaloniaui.net/docs/migration/wpf.md
- Pages under the same path: `cheat-sheet`, `controls`, `data-templates`, `events`, `layout`, `properties`, `styling`.

**Avalonia API and how-to pages**
- Avalonia 12 breaking changes: https://docs.avaloniaui.net/docs/avalonia12-breaking-changes
- Theme variants: https://docs.avaloniaui.net/docs/styling/theme-variants
- Control themes: https://docs.avaloniaui.net/docs/styling/control-themes
- DataGrid (deprecated notice): https://docs.avaloniaui.net/controls/data-display/structured-data/datagrid
- Build MCP (AI migration tooling): https://docs.avaloniaui.net/tools/ai-tools/build-mcp

**Libraries**
- AvaloniaEdit: https://www.nuget.org/packages/Avalonia.AvaloniaEdit
- System.Data.SQLite 2.0 news: https://system.data.sqlite.org/home/doc/trunk/www/news.md
- Avalonia XPF: https://avaloniaui.net/xpf
