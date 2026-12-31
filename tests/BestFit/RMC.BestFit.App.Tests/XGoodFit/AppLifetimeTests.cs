using System;
using System.Data.SQLite;
using System.IO;
using System.Linq;
using System.Reflection;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Threading;
using FrameworkUI;
using GenericControls;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using RMC.BestFit.UI;
using XGoodFit.Platform;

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

        [TestMethod]
        public void QuittingAgain_WhileTheSaveQuestionIsOpen_LeavesItOpen() => Run(lifetime =>
        {
            var (window, _, project) = BestFitShell.Open(BestFitShell.Example("manual-entry-example"));
            lifetime.MainWindow = window;
            project.Description = "Not saved";
            int questions = 0;
            bool quitAgain = true, stillOpen = false;
            using (Window.WindowOpenedEvent.AddClassHandler<MessageBoxWindow>((question, _) => Dispatcher.UIThread.Post(() =>
            {
                if (++questions == 1)
                {
                    quitAgain = lifetime.TryShutdown();
                    window.Close();
                    stillOpen = question.IsVisible;
                }
                BestFitShell.ClickButton(question, "Cancel");
            }, DispatcherPriority.Background)))
            {
                Assert.IsFalse(lifetime.TryShutdown(), "Cancel keeps the application running");
            }

            Assert.IsFalse(quitAgain);
            Assert.IsTrue(stillOpen);
            Assert.AreEqual(1, questions);
            Assert.IsTrue(window.IsVisible);
            Assert.IsTrue(project.IsDirty);
        });

        [TestMethod]
        public void AVersion1Project_OpenedAtStartup_AsksAndOpens() => Run(lifetime =>
        {
            string file = Copy("manual-entry-example");
            using (var connection = new SQLiteConnection("Data Source=" + file))
            {
                connection.Open();
                using var command = new SQLiteCommand("UPDATE Project SET SoftwareVersion = '1.0'", connection);
                command.ExecuteNonQuery();
            }
            MainWindow window = RMC_BestFit.App.CreateMainWindow();
            lifetime.MainWindow = window;
            string question = null;
            using (Window.WindowOpenedEvent.AddClassHandler<MessageBoxWindow>((box, _) => Dispatcher.UIThread.Post(() =>
            {
                question = box.FindControl<TextBlock>("MessageText")!.Text;
                BestFitShell.ClickButton(box, "OK");
            }, DispatcherPriority.Background)))
            {
                RMC_BestFit.App.OpenFiles(window, new FileOpenEventArgs([file], FileOpenSource.CommandLine));
            }

            StringAssert.StartsWith(question, "You are opening a project created with version 1.0");
            BestFitProject project = BestFitProject.GetInstance();
            Assert.AreEqual(file, project.FullFileName);
            Assert.AreNotEqual(0, project.ElementCollections.Sum(collection => collection.Count));
        });

        private static string Copy(string example)
        {
            string copy = Path.Combine(BestFitShell.Folder, example + ".bestfit");
            File.Copy(BestFitShell.Example(example), copy);
            return copy;
        }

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
