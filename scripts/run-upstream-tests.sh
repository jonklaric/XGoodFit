#!/usr/bin/env bash
# Runs the vendored upstream test suites that cover the portable (OS-independent) layers on the
# current machine, with the exclusions documented below. Used by CI and for local checks on any OS.
# Logs go to artifacts/logs/test-<suite>.log. RMC-BestFit builds against the vendored RMC.Numerics
# source (Directory.Build.rsp).
#
# Usage: scripts/run-upstream-tests.sh [--verification [FILTER]]
#   (default)       the suites CI runs on every push
#   --verification  only upstream's long verification suite, RMC.BestFit.Verification, which the weekly
#                   Reproducibility workflow runs (docs/reproducibility.md); FILTER, a test filter such as
#                   "FullyQualifiedName~RMC.BestFit.Verification.Univariate.", runs part of it
set -uo pipefail

verification=0
verification_filter=""
case "${1:-}" in
  --verification) verification=1; verification_filter="${2:-}" ;;
  "") ;;
  *) sed -n '2,13p' "${BASH_SOURCE[0]}"; exit 2 ;;
esac

root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
cd "$root"
logs="$root/artifacts/logs"
mkdir -p "$logs"
export DOTNET_NOLOGO=1 DOTNET_CLI_TELEMETRY_OPTOUT=1 VSTEST_CONNECTION_TIMEOUT=600
failed=0

is_windows() { [[ "${OS:-}" == "Windows_NT" ]]; }

run() {
  local name="$1"; shift
  local log="$logs/test-$name.log" status=0
  echo "==> $name"
  "$@" > "$log" 2>&1 || status=$?
  grep -E "Passed!|Failed!|^\s+(total|failed|succeeded|skipped):" "$log" | tail -4
  # A suite that discovers no tests exits 0; treat that as a failure, not a pass.
  if grep -q "No test is available" "$log"; then
    echo "    ERROR: no tests ran"
    status=1
  fi
  if [[ $status -ne 0 ]]; then
    echo "    FAILED, see ${log#"$root/"}"
    failed=1
  fi
}

# Builds an upstream test project in Release and runs its test executable directly, so --filter reaches
# the test runner.
run_built() {
  local name="$1" project="$2"; shift 2
  if dotnet build "$project/$name.csproj" -c Release > "$logs/build-$name.log" 2>&1; then
    run "$name" dotnet "$project/bin/Release/net10.0/$name.dll" "$@"
  else
    echo "==> $name: build FAILED, see artifacts/logs/build-$name.log"
    failed=1
  fi
}

# RMC.BestFit.Verification: the model library against published results, R and Python packages
# (the oracle files in upstream/RMC-BestFit/verification/data) and Bulletin 17C's reference data.
# Upstream runs it apart from its unit tests (it doesn't build it in Release; XGoodFit does, as for the
# other suites): its 329 tests took 25 minutes on a 16-thread Windows laptop and 23 on a 12-core Linux
# machine, so the workflow runs it in two parts (the Univariate tests take half the time). Every test
# runs, on every OS.
if [[ $verification -eq 1 ]]; then
  if [[ -n "$verification_filter" ]]; then
    run_built RMC.BestFit.Verification upstream/RMC-BestFit/src/RMC.BestFit.Verification --filter "$verification_filter"
  else
    run_built RMC.BestFit.Verification upstream/RMC-BestFit/src/RMC.BestFit.Verification
  fi
  exit $failed
fi

# RMC.Numerics, the numerical library under the model (vendored at tag v2.3.0). Excluded:
#  - LiveServiceIntegration: downloads from live web services (USGS, BOM, ...), which fail whenever a
#    service is down (seen: USGS HTTP 503). Upstream's own CI excludes them the same way.
#  - OutsideSupport_AllocatesOnlyBoundsEnumeration: asserts an exact count of bytes allocated, which
#    varies with the runtime's background JIT work (seen once on a Linux CI runner: 6408 vs 6400).
#    It measures allocation behaviour, not results.
#  - On arm64 only, five tests that assert bit-for-bit equality with reference values recorded on
#    x64. Their results differ in the last digits (about 1e-13 relative; up to 2.5e-10 where L-BFGS-B
#    estimates its gradient), as floating-point maths does across architectures; the model's
#    tolerance-based tests pass on arm64. The last two are new in 2.3.0, and excluded by their full
#    names because Test_BFGS has a Test_DefaultRunFingerprint too, which passes.
numerics_filter="TestCategory!=LiveServiceIntegration"
numerics_filter+="&Name!=OutsideSupport_AllocatesOnlyBoundsEnumeration"
case "$(uname -m)" in
  arm64|aarch64)
    numerics_filter+="&Name!=Test_NUTS_GradientReuse_AdaptedMetric_ReproducesReferenceDrawsBitwise"
    numerics_filter+="&Name!=Test_NUTS_GradientReuse_FixedMetric_ReproducesReferenceDrawsBitwise"
    numerics_filter+="&Name!=Weibull_ordinary_PreservesBaselineConstraints"
    numerics_filter+="&FullyQualifiedName!=Mathematics.Optimization.Test_LBFGSB.Test_DefaultRunFingerprint"
    numerics_filter+="&FullyQualifiedName!=MachineLearning.Test_GMM.Test_GMM_ReferenceValuesExact"
    ;;
esac
run Test_Numerics dotnet test upstream/Numerics/Test_Numerics/Test_Numerics.csproj -c Release -f net10.0 --filter "$numerics_filter"

# RMC.BestFit model library, run directly so --filter reaches the test runner. Excluded:
#  - Documentation_LocalLinksResolve: checks links into upstream folders that are deliberately
#    not vendored (examples, validation evidence, skill packages).
#  - RunAsync_MultipleAnalyses_Parallel: asserts a 250 ms wall-clock limit, so it fails
#    intermittently on busy machines (seen on Windows and Linux); it measures speed, not results.
#  - XYOrdinatesChange_EstimatedAnalysis_PreservesMcmcResults: races with itself. Setting
#    XYOrdinates starts a fire-and-forget reprocess (AnalysisBase.ReprocessIfEstimated) while the
#    test calls CreateFrequencyAnalysisResultsAsync directly, so it fails intermittently (seen once
#    on a Windows CI runner).
#  - Cancel_DuringParallelLoop_StopsAndReportsCanceled: cancels a run 50 ms after starting it, with
#    work sized for a Debug build. In Release on a fast machine the run can finish first, and the
#    test fails (seen once on a Windows CI runner: Succeeded=True). It measures timing, not results.
#  - Test_JarqueBera: expects half of R's p-value (3.444E-05 / 2), which is what Numerics 2.2.0 returned.
#    Numerics 2.3.0, which XGoodFit uses ahead of RMC-BestFit 2.0.1, returns R's own 3.444e-05. Include it
#    again once RMC-BestFit uses 2.3.0.
#  - USGS_PeakDischarge_Works (its only test in category Integration): downloads from the live USGS
#    service, as Numerics' excluded tests do (seen once on a Linux CI runner: no answer within 10 s).
bestfit="upstream/RMC-BestFit/src/RMC.BestFit.Tests"
bestfit_filter="FullyQualifiedName!=RMC.BestFit.Tests.Documentation.TechnicalReferenceDocumentationTests.Documentation_LocalLinksResolve"
bestfit_filter+="&FullyQualifiedName!=RMC.BestFit.Tests.BatchAnalysis.BatchAnalysisRunnerTests.RunAsync_MultipleAnalyses_Parallel"
bestfit_filter+="&FullyQualifiedName!=RMC.BestFit.Tests.Bivariate.BivariateAnalysisXYOrdinatesReprocessTests.XYOrdinatesChange_EstimatedAnalysis_PreservesMcmcResults"
bestfit_filter+="&FullyQualifiedName!=RMC.BestFit.Tests.Bivariate.CoincidentFrequencyAnalysisTests.Cancel_DuringParallelLoop_StopsAndReportsCanceled"
bestfit_filter+="&FullyQualifiedName!=RMC.BestFit.Tests.DataFrame.ExactDataHypothesisTests.Test_JarqueBera"
bestfit_filter+="&TestCategory!=Integration"
run_built RMC.BestFit.Tests "$bestfit" --filter "$bestfit_filter"

# RMC.BestFit.Api.Tests: upstream's REST API and MCP server over the model library, in process
# (ASP.NET Core's test host; no network): 605 tests in a few seconds. Every test runs.
run_built RMC.BestFit.Api.Tests upstream/RMC-BestFit/src/RMC.BestFit.Api.Tests

run DatabaseManager.Tests dotnet test upstream/WPF-Framework/src/DatabaseManager.Tests/DatabaseManager.Tests.csproj -c Release
run ExpressionParser.Tests dotnet test upstream/WPF-Framework/src/ExpressionParser.Tests/ExpressionParser.Tests.csproj -c Release

# OxyPlot core. The test assembly requires an STA thread ([assembly: Apartment(ApartmentState.STA)]),
# which only Windows provides; elsewhere NUnit silently runs nothing. Three SVG baselines expect
# en-US dates (OxyPlot formats axis labels in the OS culture), so they are skipped on other cultures.
if is_windows; then
  oxyplot=(dotnet test upstream/WPF-Framework/tests/OxyPlot.Tests/OxyPlot.Tests.csproj -c Release)
  culture="$(powershell -NoProfile -Command "(Get-Culture).Name" 2>/dev/null | tr -d '\r')"
  if [[ "$culture" != "en-US" ]]; then
    echo "    (culture $culture: skipping 3 DateTimeAxis SVG baselines that assume en-US dates)"
    oxyplot+=(--filter "Name!=C01_DateTimeAxis&Name!=C02_DateTimeAxis_WithSomeUndefinedPoints&Name!=C03_DateTimeAxis_WithAllUndefinedPoints")
  fi
  run OxyPlot.Tests "${oxyplot[@]}"
else
  echo "==> OxyPlot.Tests skipped: the test assembly requires an STA thread (Windows only)"
fi

exit $failed
