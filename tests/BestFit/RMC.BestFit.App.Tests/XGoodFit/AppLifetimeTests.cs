using System;
using System.Reflection;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using FrameworkUI;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace RMC.BestFit.App.Tests.XGoodFit
{
    /// <summary>
    /// XGoodFit addition: starting, closing and quitting under Avalonia's desktop lifetime, which the headless
    /// session doesn't have, and the files the operating system asks the application to open.
    /// </summary>
    [TestClass]
    [DoNotParallelize]
    public sealed class AppLifetimeTests
    {
        [TestMethod]
        public void ClosingTheMainWindow_WithAProjectOpen_EndsTheApplication() => Run(lifetime =>
        {
            Window window = lifetime.MainWindow = BestFitShell.Open(BestFitShell.Example("manual-entry-example")).Window;
            int ended = 0;
            lifetime.ShutdownRequested += (_, e) =>
            {
                ended++;
                e.Cancel = true; // the test session's dispatcher goes on
            };

            window.Close();

            Assert.IsFalse(window.IsVisible);
            Assert.AreEqual(1, ended);
        });

        /// <summary>
        /// Runs a test with a desktop lifetime that follows the windows, as the application's does. An application
        /// takes one only before its setup, so it's set through the fields.
        /// </summary>
        private static void Run(Action<ClassicDesktopStyleApplicationLifetime> test) => HeadlessSession.Run(() =>
        {
            const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
            FieldInfo field = typeof(Application).GetField("_applicationLifetime", Private)!;
            object previous = field.GetValue(Application.Current);
            var lifetime = new ClassicDesktopStyleApplicationLifetime { ShutdownMode = ShutdownMode.OnMainWindowClose };
            typeof(ClassicDesktopStyleApplicationLifetime).GetMethod("BeforeInit", Private)!.Invoke(lifetime, null);
            field.SetValue(Application.Current, lifetime);
            BestFitShell.Start();
            try
            {
                test(lifetime);
            }
            finally
            {
                lifetime.Dispose();
                field.SetValue(Application.Current, previous);
                BestFitShell.Close((MainWindow)lifetime.MainWindow);
            }
        });
    }
}
