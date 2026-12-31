using Avalonia;
using Avalonia.Headless;

namespace XGoodFit.Testing;

/// <summary>
/// Hosts one headless Avalonia session for the test assembly. MSTest has no Avalonia integration, so
/// tests run their Avalonia code on the session's UI thread through <see cref="Run(Action)"/>.
/// </summary>
/// <remarks>
/// All tests share one <see cref="Application"/>, the project's TestApp, as the real app does: ThemeService
/// is a process-wide singleton bound to the application it was initialized in. Avalonia's default isolation
/// would create a new application for every test.
/// </remarks>
[TestClass]
public static class HeadlessSession
{
    private static HeadlessUnitTestSession? _session;

    /// <remarks>
    /// Upstream's tests run in parallel, and Avalonia makes the first thread that creates a dispatcher
    /// its UI thread. So the application starts here, before any test can create Avalonia objects on
    /// its own thread.
    /// </remarks>
    [AssemblyInitialize]
    public static void Start(TestContext context)
    {
        _session = HeadlessUnitTestSession.StartNew(typeof(TestApp), AvaloniaTestIsolationLevel.PerAssembly);
        Run(() => Application.Current);
    }

    /// <remarks>
    /// MSTest 3.6 can run the assembly cleanup more than once, on several threads, when parallel tests
    /// finish together, so only the first call disposes the session (a second Dispose throws).
    /// </remarks>
    [AssemblyCleanup]
    public static void Stop() => Interlocked.Exchange(ref _session, null)?.Dispose();

    /// <summary>Runs an action on the Avalonia UI thread and waits for it.</summary>
    public static void Run(Action action) =>
        _session!.Dispatch(action, CancellationToken.None).GetAwaiter().GetResult();

    /// <summary>Runs a function on the Avalonia UI thread and waits for its result.</summary>
    public static T Run<T>(Func<T> function) =>
        _session!.Dispatch(function, CancellationToken.None).GetAwaiter().GetResult();

    /// <summary>Runs an asynchronous function on the Avalonia UI thread, as the application awaits an analysis, and waits for its result.</summary>
    public static T Await<T>(Func<Task<T>> function) =>
        _session!.Dispatch(function, CancellationToken.None).GetAwaiter().GetResult();
}
