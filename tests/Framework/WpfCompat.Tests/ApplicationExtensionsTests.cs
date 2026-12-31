using Avalonia;
using Avalonia.Controls;

namespace WpfCompat.Tests;

[TestClass]
public sealed class ApplicationExtensionsTests
{
    [TestMethod]
    public void MainWindow_WithoutADesktopLifetime_IsTheWindowSetLast()
    {
        HeadlessSession.Run(() =>
        {
            Application application = Application.Current!;
            Assert.IsNull(application.ApplicationLifetime as Avalonia.Controls.ApplicationLifetimes.IClassicDesktopStyleApplicationLifetime);
            var window = new Window();
            try
            {
                application.MainWindow = window;
                Assert.AreSame(window, application.MainWindow);
                application.MainWindow = null;
                Assert.IsNull(application.MainWindow);
            }
            finally
            {
                application.MainWindow = null;
            }
        });
    }
}
