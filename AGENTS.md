# Working on XGoodFit

[docs/porting-guide.md](docs/porting-guide.md) has the porting rules; section 7 covers the tests. Never
edit `upstream/`.

## Use the machine and CI sparingly

Several agents often share one machine, and a full run of the App tests has taken up to 25 minutes.

**Tests**

- While you work, run only the classes your change affects:
  `bash scripts/run-app-tests.sh Release <Class>`. Leave the example tour and the walkthroughs
  (`Tour`, `Walkthroughs`) to CI, unless your change is about them.
- Don't run the whole App suite in each worktree. Whoever merges the branches runs it once, on the merged
  result, and CI runs it on three operating systems anyway. Don't repeat a run that passed when nothing it
  depends on has changed.
- Read a failed run's log in `artifacts/logs/app-tests` before you run it again.

**Builds**

- Build the project you're working on (`dotnet build <project> -c Release`), not `XGoodFit.slnx`.
- Pass `-m:4` when others are working on the machine, and `-nodeReuse:false`, so that no build server stays
  in memory afterwards.
- Test in Release: tests that run an analysis took 25 to 50% more processor time with the maths in Debug.

**Processes and disk**

- Stop only processes you started, by process ID. `taskkill /IM`, `pkill` and `killall` match other agents'
  test runs too. Check that yours have ended before you finish.
- In a new worktree, link an existing `sample-data/RMC-BestFit` and `sample-data/dss-test-data` (a symbolic
  link, or a junction on Windows) rather than downloading the 480 MB again. Tests only read them.
  Take the links away before you remove the worktree, so that nothing follows them.
- Remove your worktree once its branch is merged: its build outputs take gigabytes.

**Agents**

- At most three agents at once should build or test on one machine, fewer if it has under 32 GB of memory.
  Start them a few minutes apart, so that their first full builds don't coincide.
- Match the effort to the task. Several agents at the highest effort can use up a five-hour usage limit
  early, and everything then waits for it to reset.

**CI**

- A push to `main` runs about 200 minutes of jobs. Push finished work, not checkpoints, and put
  documentation in the same push as the code it describes.
