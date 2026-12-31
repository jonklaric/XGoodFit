# File-compatibility golden data

What upstream's WPF RMC-BestFit 2.0.1 saves when it opens and saves each of RMC-BestFit's 32 example
projects (`sample-data/RMC-BestFit/examples`), described table by table and cell by cell. A `.bestfit`
file is a SQLite database, and the port must save exactly what the original saves
([migration plan](../../../../docs/migration-plan.md), Phase 6). `FileCompatibilityTests` does the same
with the port, on every OS, and compares.

`tools/BestFitFileCompat.Wpf` writes these files with upstream's own code: `upstream/RMC-BestFit/src/
RMC.BestFit.UI`, built as upstream builds it against the `RMC.Wpf.Framework.*` 1.0.5 packages from
nuget.org. The steps, the description and the comparison are the tests' `Shared/*.cs`, compiled into both.

## What each file holds

One file per example, at the example's path plus `.txt`:

- **The steps** (`ProjectRoundTrip`): copy the example into a new folder under its own name, open it as
  File > Open does, save every element and then the project, and close it. Saving each element makes
  RMC-BestFit rewrite all its cells, plots included. The culture is en-US, the one the examples were
  saved in: upstream writes dates in the current culture.
- **`pragma`, `object`, `table`, `column`**: the database settings, the schema, and each table's columns.
- **`row`**: one line per row, in rowid order, with a token per cell, such as `i:42`, or `t#bytes:sha` for a long
  text (`FileDescription` defines them).
- **`state`**: a hash of each element's in-memory state after the example was opened, and a second one that
  leaves numbers out (`StateSnapshot`).
- **`reopen`**: what differed in memory after the saved file was opened again, property by property.
  Upstream itself has three differences, all in one example (below).
- **`reopened`**: the `state` hashes of the elements that differed then.
- A cell or state that changed between two saves of the same file would start with `~` (volatile). There
  are none: upstream saved every example identically twice.

The whole set is about 400 KB of text for 455 MB of examples; the saved databases aren't kept.

## What the tests accept

- **Everything compares exactly** on Windows: every cell, the in-memory state after opening, and the
  state the saved file opens to. The port matches upstream on all 32 examples (2026-10-30, and the
  reopened states 2026-10-31).
- **On macOS and Linux**, the tests report and accept differences that disappear in canonical form:
  - line ends: RMC-BestFit stores `XElement.ToString()`, which ends lines with `Environment.NewLine`, so
    XML written there has "\n" where Windows has "\r\n" (3,450 text cells and 60 compressed ones here
    have Windows line ends; the 3,258 that RMC-BestFit writes rather than copies change);
  - the narrow no-break space ICU puts before AM and PM in en-US dates (710 dates in the examples' saves
    on macOS and Linux; .NET on Windows writes a plain space);
  - the path separator in `Project.FullFileName`, which holds the project's own path;
  - in-memory statistics that differ only in their numbers, as each platform's maths library rounds.
- **Compressed bytes** may differ everywhere if the runtime's zlib does, as long as what they hold doesn't.
  So far they haven't.

Each run writes to `artifacts/filecompat/<rid>/`, which CI uploads:
- the port's descriptions and a `summary.txt`;
- the files it saved, beside their descriptions: `<example>` (CI's `filecompat-saved-<os>` artifact);
- under `changed/<case>/`, the files `ChangedFileTests` changed before saving (re-estimated, edited, added
  to). Each has its description, with the state the port had after saving, and that state's values
  before and after reopening (`.state.txt`, `.reopened.state.txt`).

When a test fails, the content of the port's differing cells is in `cells/<sha>.txt`, and the port's
in-memory state in `<example>.state.txt`.

## RMC-BestFit opens the port's files (the file matrix)

`tools/BestFitFileCompat.Wpf open-saved` checks the other direction, with upstream's own WPF code. It
opens each file the port saved, saves it again and opens that save, and compares each step with this
folder: RMC-BestFit's save of the same example, and the state that save opens to. For the changed files
it compares with the port's own description and state instead, value by value. Files saved on Windows
must match exactly; from macOS and Linux the platform differences above are accepted, and reported with
how many of them are still in RMC-BestFit's save. CI's job "RMC-BestFit opens the port's files from
every OS" runs it for each OS's files:

```sh
dotnet run -c Release --project tools/BestFitFileCompat.Wpf -- open-saved artifacts/filecompat/win-x64 tests/BestFit/RMC.BestFit.FileCompat.Tests/Golden artifacts/filecompat-matrix/win-x64
```

Found (2026-10-31): RMC-BestFit opens every example the port saves to the state its own save opens to, and
saves it exactly as it saves the example, whichever OS saved it: it writes back none of the platform
differences. The four changed files from Windows open to the port's state and save unchanged.

To try macOS's or Linux's files on Windows, download that OS's `filecompat-saved-<os>` (kept for 7 days)
and `filecompat-<os>` artifacts from a CI run into one folder, and run `open-saved` on its `<rid>` folder.

## Regenerating

On Windows, from the repository root, with the sample data fetched (`scripts/fetch-sample-data.sh
RMC-BestFit`):

```sh
dotnet run -c Release --project tools/BestFitFileCompat.Wpf -- reference sample-data/RMC-BestFit/examples tests/BestFit/RMC.BestFit.FileCompat.Tests/Golden
```

It saves every example twice (about 3 minutes) and marks anything that differs between the two runs as
volatile. Regenerate when upstream's RMC.BestFit.UI or WPF-Framework packages change, when the examples
change, or when `Shared/*.cs` changes what a description holds, and commit the files with that change.

Other commands of the tool help when something differs:

- `reference ... --dump <folder>` also writes the content of every hashed cell to `<folder>/<sha>.txt`,
  so a hash in a description leads to its text; `state <examples> <folder>` writes the in-memory state
  each example opens to, to compare with the port's `.state.txt`.
- `compare <expected> <actual>` compares two folders of descriptions, such as this one and
  `artifacts/filecompat/<rid>` from a CI run.
- `describe <examples> <folder>` describes the examples as they are, without RMC-BestFit: comparing that
  with this folder shows what saving changes.

The tool builds RMC.Numerics from the vendored source, like the rest of XGoodFit, so that a difference
points to the port and not to the library. To build it with the package that RMC-BestFit 2.0.1 itself
uses instead (Numerics 2.2.0, where XGoodFit has 2.3.0):

```sh
dotnet build tools/BestFitFileCompat.Wpf -c Release -p:UseLocalRmcNumerics=false -restoreProperty:UseLocalRmcNumerics=false --artifacts-path artifacts/filecompat-nuget
artifacts/filecompat-nuget/bin/BestFitFileCompat.Wpf/release/BestFitFileCompat.Wpf.exe reference sample-data/RMC-BestFit/examples <folder>
```

## What upstream itself does to the examples

Saving rewrites 30 of the 32 examples beyond their own path (`Project.FullFileName`), in upstream as in
the port, because 2.0 betas saved them: `SoftwareVersion` becomes 2.0.1, plot settings are rewritten in
the current serializer's format (newer attributes such as `Layer` and `ClipTitle`), data frames write
numbers with 17 significant digits and dates in ISO form, booleans stored as text become integers, and
time series move into compressed columns. `tools/BestFitFileCompat.Wpf describe` and `compare` show it
cell by cell.

Three more upstream behaviours shape the suite:

- It pins en-US, because upstream reads and writes dates in the current culture
  ([issue](../../../../IssuesToRaise/WPF-Framework-dates-depend-on-current-culture.md)).
- One save of an opened project keeps its stored `LastModified`, which upstream writes one save late, so two runs
  give the same file.
- The three `reopen` differences are B17C Example #3's in `bulletin-17c-bayesian-examples`, which loses its results
  when saved ([issue](../../../../IssuesToRaise/RMC-BestFit-b17c-example-3-loses-results-on-save.md)).
