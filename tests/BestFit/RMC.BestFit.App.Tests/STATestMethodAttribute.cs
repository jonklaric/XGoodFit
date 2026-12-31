using System.Threading;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace RMC.BestFit.App.Tests
{
    /// <summary>
    /// Runs a test on the Avalonia UI thread, where upstream ran it on an STA thread for WPF.
    /// </summary>
    /// <remarks>
    /// XGoodFit addition: upstream's test files use it unchanged in place of MSTest's, and an async test's continuations
    /// run on the thread pool. RMC.BestFit.UI.Tests' STATestMethodAttribute explains both.
    /// </remarks>
    [System.AttributeUsage(System.AttributeTargets.Method, AllowMultiple = false)]
    public sealed class STATestMethodAttribute : TestMethodAttribute
    {
        /// <summary>Creates the attribute.</summary>
        public STATestMethodAttribute()
        {
        }

        /// <summary>Creates the attribute with a display name.</summary>
        /// <param name="displayName">The test's display name.</param>
        public STATestMethodAttribute(string displayName)
            : base(displayName)
        {
        }

        /// <inheritdoc/>
        public override TestResult[] Execute(ITestMethod testMethod) =>
            HeadlessSession.Run(() =>
            {
                SynchronizationContext context = SynchronizationContext.Current;
                SynchronizationContext.SetSynchronizationContext(null);
                try
                {
                    return base.Execute(testMethod);
                }
                finally
                {
                    SynchronizationContext.SetSynchronizationContext(context);
                }
            });
    }
}
