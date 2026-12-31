#!/usr/bin/env bash
# Runs RMC.BestFit.App.Tests (the application's views, headlessly) in several processes, a few at a time:
# XGoodFit's own test classes (tests/BestFit/RMC.BestFit.App.Tests/XGoodFit/*Tests.cs and *Captures.cs)
# in batches of four, and every other test together. Each process loads the runtime, Avalonia and the
# application afresh, about 17 s of CPU time, so a process for each class spent a third of its time
# starting. But one process for everything grows to several GB with a run's views and example projects.
# Tests in category External (live web services) are left out, as dotnet test leaves them out. Used by CI;
# dotnet test skips the project when -p:XGoodFitAppTestsInScript=true is passed. Build first. Logs go to
# artifacts/logs/app-tests/.
#
# Two kinds of end-to-end class run only when asked for, with their group's name or the class's: the
# example tour (Tour: XGoodFit/ExampleTour*Tests.cs, every element of every example project through the
# main window; a process each, as they open the largest projects) and the walkthroughs (Walkthroughs:
# XGoodFit/Walkthrough*Tests.cs, each example's walkthrough followed step by step; in batches). CI runs both
# in a job of their own.
#
# Usage: scripts/run-app-tests.sh [configuration [group...]], where a group is one of those classes (which
# then runs in a process of its own), Others, Tour or Walkthroughs; by default, every group but Tour and
# Walkthroughs.
# Environment: XGF_TEST_JOBS, how many processes run at once (default: one fewer than the processors, at
#              most four, and one for each 3 GB of memory available). 1 runs them one after another.
#              XGF_TEST_CAPTURES=1, to run the captures too: the tests in category Capture, which render the
#              views in every theme to artifacts/screenshots, for people to compare, and check little else. A
#              class that's named always runs its captures.
set -uo pipefail

root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
cd "$root"
project="tests/BestFit/RMC.BestFit.App.Tests"
logs="$root/artifacts/logs/app-tests"
mkdir -p "$logs"
export DOTNET_NOLOGO=1 DOTNET_CLI_TELEMETRY_OPTOUT=1
# These processes live for seconds to minutes, too short for the runtime to earn back what it spends on
# instrumenting code for profile-guided optimization: without it they take about 15 % less CPU time.
export DOTNET_TieredPGO=0

# Runs one process and prints its result in one piece, as others run beside it:
#   run-app-tests.sh --process <executable> <name> <attempts> <class>... (or --others and the classes to leave out)
# More than one attempt is for a known upstream race (see below); every other process fails on its first failure.
run_process() {
  local exe="$1" name="$2" attempts="$3" filter="" class; shift 3
  if [[ "$1" == --others ]]; then
    shift
    for class in "$@"; do filter+="&FullyQualifiedName!~.$class."; done
    filter="TestCategory!=External$filter"
  else
    for class in "$@"; do filter+="|FullyQualifiedName~.$class."; done
    filter="(${filter#|})&TestCategory!=External"
    [[ "$XGF_TEST_CAPTURES" == 1 ]] || filter+="&TestCategory!=Capture"
  fi
  local log="$logs/$name.log" report="$logs/$name.report" status attempt=1 start=$SECONDS
  : > "$report"
  while true; do
    status=0
    "$exe" --filter "$filter" > "$log" 2>&1 || status=$?
    # Exit code 8: no test matched (a class whose tests are all External).
    [[ $status -eq 8 ]] && status=0
    [[ $status -eq 0 || $attempt -ge $attempts ]] && break
    {
      echo "==> $name: attempt $attempt failed, retrying (known upstream race):"
      grep -E -A2 "^failed " "$log" | head -12
    } >> "$report"
    cp "$log" "$logs/$name.attempt$attempt.log"
    attempt=$((attempt + 1))
  done
  {
    echo "==> $name ($((SECONDS - start)) s):$(grep -E "^\s+(total|failed|succeeded|skipped):" "$log" | tr -s ' ' | tr '\n' ' ')"
    [[ $# -gt 1 && "$name" != Others ]] && echo "    $*"
    [[ $status -eq 0 && $attempt -gt 1 ]] && echo "    Passed only on a retry: $name"
    if [[ $status -ne 0 ]]; then
      # Each failed test with the first lines of its message and stack.
      grep -E -A6 "^failed " "$log" | head -60
      echo "    FAILED (exit $status), see ${log#"$root/"}"
    fi
  } >> "$report"
  cat "$report"
  rm -f "$report"
  [[ $status -eq 0 ]]
}
if [[ "${1:-}" == --process ]]; then
  shift
  run_process "$@"
  exit
fi

config="${1:-Release}"
selected=" ${*:2} "
exe="$root/$project/bin/$config/net10.0/RMC.BestFit.App.Tests"
[[ -f "$exe.exe" ]] && exe="$exe.exe"
if [[ ! -f "$exe" ]]; then
  echo "ERROR: $exe not found; build the tests first (dotnet build XGoodFit.slnx -c $config)."
  exit 1
fi

# Whether to run the captures: see above.
[[ "$selected" == "  " ]] || XGF_TEST_CAPTURES=1
export XGF_TEST_CAPTURES="${XGF_TEST_CAPTURES:-0}"

# How many processes to run at once: see XGF_TEST_JOBS above.
default_jobs() {
  local cores memory jobs
  cores="$(getconf _NPROCESSORS_ONLN 2>/dev/null || echo "${NUMBER_OF_PROCESSORS:-2}")"
  if [[ -r /proc/meminfo ]]; then
    # Linux, and Git Bash (which has no MemAvailable).
    memory="$(awk '/^MemTotal:/ { m = $2 } /^MemAvailable:/ { m = $2 } END { print int(m / 1048576 + 0.5) }' /proc/meminfo)"
  else
    memory="$(($(sysctl -n hw.memsize 2>/dev/null || echo 0) / 1073741824))"
  fi
  jobs=$((cores - 1))
  [[ $jobs -gt $((memory / 3)) ]] && jobs=$((memory / 3))
  [[ $jobs -gt 4 ]] && jobs=4
  [[ $jobs -lt 1 ]] && jobs=1
  echo "$jobs"
}
jobs="${XGF_TEST_JOBS:-$(default_jobs)}"

# Upstream classes that need a process of their own:
#  - PointEstimatorControlContractTests: its Bivariate row hits an upstream race. Switching the point
#    estimator starts the reprocess on a worker, which enumerates the marginals' exact series, while the
#    element's validation sorts those series in place on the UI thread (BivariateDistribution's
#    GetEligibleExactData); the reprocess then throws and clears IsEstimated. After the other classes
#    ran in the same process it failed in about a third of runs on two cores; on its own it passed 22 of
#    22 here (with the thread pool capped at three workers, it still failed once in 10), but on Windows
#    CI's runner it failed in its own process too (2 of 2). Until the race is fixed it gets three
#    attempts, and the summary names it when it passed only on a retry. It runs last, with nothing beside it.
#    See IssuesToRaise/RMC-BestFit-bivariate-point-estimator-race-clears-isestimated.md.
alone="PointEstimatorControlContractTests"

# XGoodFit's test classes. A file is a class of the same name.
classes=()
without=()
tour=()
walkthroughs=()
for file in "$project"/XGoodFit/*Tests.cs "$project"/XGoodFit/*Captures.cs; do
  [[ -f "$file" ]] || continue
  class="$(basename "$file" .cs)"
  grep -q "\[TestClass\]" "$file" && grep -Eq "class $class([^A-Za-z0-9_]|$)" "$file" || continue
  case "$class" in
    # A class of captures only: nothing of it runs without them.
    *Captures) [[ "$XGF_TEST_CAPTURES" == 1 ]] && classes+=("$class") || without+=("$class") ;;
    ExampleTour*) tour+=("$class") ;;
    Walkthrough*) walkthroughs+=("$class") ;;
    *) classes+=("$class") ;;
  esac
done

# The processes to run, one a line: a name, the attempts it gets, and its classes.
plan=()

# Plans classes in batches of up to four, dealt out in turn: an area's classes sort together and are heavy
# together, so each goes to another batch.
plan_batches() {
  local name="$1" i batches; shift
  batches=$((($# + 3) / 4))
  local lines=()
  for ((i = 0; i < batches; i++)); do lines[i]="$name-$((i + 1)) 1"; done
  i=0
  for class in "$@"; do
    lines[i % batches]+=" $class"
    i=$((i + 1))
  done
  plan+=("${lines[@]}")
}

is_selected() { [[ "$selected" == *" $1 "* ]]; }

# Everything but XGoodFit's classes: upstream's tests (support classes and ported copies). The longest, so first.
if [[ "$selected" == "  " ]] || is_selected Others; then
  others="Others 1 --others $alone"
  # (bash 3.2 calls an empty array unset, hence without's odd form.)
  for class in "${classes[@]}" ${without[@]+"${without[@]}"} "${tour[@]}" "${walkthroughs[@]}"; do others+=" XGoodFit.$class"; done
  plan+=("$others")
fi
if is_selected Tour; then for class in "${tour[@]}"; do plan+=("$class 1 XGoodFit.$class"); done; fi
if is_selected Walkthroughs; then plan_batches Walkthroughs "${walkthroughs[@]/#/XGoodFit.}"; fi
if [[ "$selected" == "  " ]]; then plan_batches Views "${classes[@]/#/XGoodFit.}"; fi
for class in "${classes[@]}" "${tour[@]}" "${walkthroughs[@]}"; do
  if is_selected "$class"; then plan+=("$class 1 XGoodFit.$class"); fi
done

failed=0
if [[ ${#plan[@]} -gt 0 ]]; then
  echo "${#plan[@]} processes, $jobs at a time"
  # xargs rather than wait -n, which macOS's bash 3.2 doesn't have.
  printf '%s\n' "${plan[@]}" | XGF_EXE="$exe" xargs -P "$jobs" -L 1 bash -c 'exec bash "$0" --process "$XGF_EXE" "$@"' "$root/scripts/run-app-tests.sh" || failed=1
fi
if [[ "$selected" == "  " ]] || is_selected "$alone"; then
  plan+=("$alone")
  run_process "$exe" "$alone" 3 "$alone" || failed=1
fi

if [[ ${#plan[@]} -eq 0 ]]; then
  echo "ERROR: no test class or group is named$selected"
  exit 1
fi
if [[ $failed -ne 0 ]]; then
  echo "App tests FAILED"
  exit 1
fi
echo "App tests passed (${#plan[@]} processes)."
