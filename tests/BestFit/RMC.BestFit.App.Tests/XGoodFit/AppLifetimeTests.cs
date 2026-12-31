using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Threading;
using Avalonia.VisualTree;
using FrameworkUI;
using GenericControls;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using OxyPlotControls.Tests;
using RMC.BestFit.UI;
using WpfCompat;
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
        public void QuittingANewProject_AndCancellingSaveAs_KeepsItsChanges() => Run(lifetime =>
        {
            FakeFilePicker picker = FakeFilePicker.Instance;
            var (window, _, project) = BestFitShell.Open(null);
            lifetime.MainWindow = window;
            int ended = 0;
            lifetime.ShutdownRequested += (_, e) =>
            {
                ended += window.IsVisible ? 0 : 1;
                e.Cancel = true; // the test session's dispatcher goes on
            };
            var inputs = project.ElementCollections.OfType<InputDataCollection>().Single();
            inputs.Add(new InputData("Flow", inputs));
            inputs[0].Description = "Typed before quitting";
            void Quit()
            {
                using (WindowAnswers.WhenOpened<SaveElementsDialog>(dialog => BestFitShell.ClickButton(dialog, "Save")))
                using (WindowAnswers.WhenOpened<MessageBoxWindow>(box => BestFitShell.ClickButton(box, "Yes")))
                {
                    window.Close();
                }
            }

            picker.SavePath = null;
            Quit();
            Assert.AreEqual("Save Project As...", picker.LastSaveOptions?.Title);
            Assert.IsTrue(window.IsVisible);
            Assert.AreEqual(0, ended);
            Assert.AreEqual("Typed before quitting", inputs[0].Description);

            // Adding an item saves the explorer's layout, and with it the whole project, into its temporary file.
            inputs.Add(new InputData("Stage", inputs));
            Assert.IsFalse(project.IsDirty);
            string file = picker.SavePath = Path.Combine(BestFitShell.Folder, "Kept.bestfit");
            Quit();
            Assert.IsFalse(window.IsVisible);
            Assert.AreEqual(1, ended);
            CollectionAssert.AreEqual(new[] { "Typed before quitting", "" }, Read(file, saved => saved.ElementCollections.OfType<InputDataCollection>().Single().Select(input => input.Description ?? "").ToArray()));
        });

        [TestMethod]
        public void QuittingANewProject_WhoseSaveAsFails_SaysSo_AndAsksAgain() => Run(lifetime =>
        {
            FakeFilePicker picker = FakeFilePicker.Instance;
            var (window, _, project) = BestFitShell.Open(null);
            lifetime.MainWindow = window;
            lifetime.ShutdownRequested += (_, e) => e.Cancel = true; // the test session's dispatcher goes on
            project.Description = "Typed before quitting";

            string taken = picker.SavePath = Path.Combine(BestFitShell.Folder, "Taken.bestfit");
            Directory.CreateDirectory(taken); // so that it can't be written
            string error = null;
            using (Window.WindowOpenedEvent.AddClassHandler<MessageBoxWindow>((box, _) => Dispatcher.UIThread.Post(() =>
            {
                string text = string.Join("\n", box.GetVisualDescendants().OfType<TextBlock>().Select(t => t.Text));
                bool isError = text.Contains("could not be saved");
                error = isError ? text : error;
                BestFitShell.ClickButton(box, isError ? "OK" : "Yes");
            }, DispatcherPriority.Background)))
            {
                window.Close();
            }
            Assert.IsNotNull(error);
            Assert.IsTrue(window.IsVisible);
            Assert.IsFalse(project.IsDirty, "it was saved into its temporary file");

            string file = picker.SavePath = Path.Combine(BestFitShell.Folder, "Kept.bestfit");
            using (WindowAnswers.WhenOpened<MessageBoxWindow>(box => BestFitShell.ClickButton(box, "Yes")))
            {
                window.Close();
            }
            Assert.IsFalse(window.IsVisible);
            Assert.AreEqual("Typed before quitting", Read(file, saved => saved.Description));
        });

        [TestMethod]
        public void OpeningAnotherProject_WhenSavingFails_KeepsTheEditForRetry() => Run(lifetime =>
        {
            var (window, _, project) = BestFitShell.Open(BestFitShell.Example("manual-entry-example"));
            lifetime.MainWindow = window;
            string file = project.FullFileName, saved = project.Description;
            void Execute(string sql)
            {
                using var connection = new SQLiteConnection("Data Source=" + file);
                connection.Open();
                using var command = new SQLiteCommand(sql, connection);
                command.ExecuteNonQuery();
            }

            project.Description = "Pending edit";
            Execute("CREATE TRIGGER reject_save BEFORE UPDATE ON Project BEGIN SELECT RAISE(ABORT, 'project write refused'); END");
            string error = null;
            try
            {
                using (Window.WindowOpenedEvent.AddClassHandler<MessageBoxWindow>((box, _) => Dispatcher.UIThread.Post(() =>
                {
                    string text = box.FindControl<TextBlock>("MessageText").Text;
                    bool question = text.Contains("unsaved changes");
                    if (!question) error = text;
                    BestFitShell.ClickButton(box, question ? "Yes" : "OK");
                }, DispatcherPriority.Background)))
                {
                    window.OpenRecentProject(Copy("usgs-peak-download-example"));
                }
            }
            finally
            {
                Execute("DROP TRIGGER reject_save");
            }

            StringAssert.Contains(error, "project write refused");
            Assert.AreEqual(file, project.FullFileName);
            Assert.AreEqual(saved, StoredDescription(file));
            Assert.AreEqual("Pending edit", project.Description);
            Assert.IsTrue(project.IsDirty);
            using (WindowAnswers.WhenOpened<MessageBoxWindow>(box => BestFitShell.ClickButton(box, "OK")))
            {
                Assert.IsTrue(window.SaveProject());
            }
            Assert.AreEqual("Pending edit", StoredDescription(file));
        });

        [TestMethod]
        [DataRow("Cancel")]
        [DataRow("No")]
        [DataRow("Yes")]
        public void OpeningAnotherProject_SavesTheOpenOne_OnlyWhenTold(string answer) => Run(lifetime =>
        {
            var (window, _, project) = BestFitShell.Open(BestFitShell.Example("manual-entry-example"));
            lifetime.MainWindow = window;
            string file = project.FullFileName, other = Copy("usgs-peak-download-example"), saved = project.Description;
            project.Description = "Not saved yet";
            using (WindowAnswers.WhenOpened<MessageBoxWindow>(question => BestFitShell.ClickButton(question, answer)))
            {
                window.OpenRecentProject(other);
            }

            Assert.AreEqual(answer == "Cancel" ? file : other, project.FullFileName);
            Assert.AreEqual(answer == "Yes" ? "Not saved yet" : saved, StoredDescription(file));
            Assert.AreEqual(answer == "Cancel", project.IsDirty);
            if (answer == "Cancel")
            {
                Assert.AreEqual("Not saved yet", project.Description);
            }
        });

        [TestMethod]
        public void OpeningAnotherProject_AfterDontSave_KeepsNeitherTheProjectsNorItsItemsChanges() => Run(lifetime =>
        {
            var (window, _, project) = BestFitShell.Open(BestFitShell.Example("manual-entry-example"));
            lifetime.MainWindow = window;
            string file = project.FullFileName;
            FrameworkInterfaces.IElement item = project.ElementCollections.First(collection => collection.Count > 0)[0];
            string savedProject = project.Description, savedItem = item.Description;
            project.Description = "Refused";
            item.Description = "Refused too";
            using (WindowAnswers.WhenOpened<SaveElementsDialog>(dialog => BestFitShell.ClickButton(dialog, "Don't Save")))
            {
                window.OpenRecentProject(Copy("usgs-peak-download-example"));
            }

            Assert.AreEqual(savedProject, StoredDescription(file));
            Assert.AreEqual(savedItem, StoredDescription(file, item.ParentCollection.Name, item.Name));
        });

        /// <summary>When the Name box loses the focus, it puts the project's name back if it's another file's.</summary>
        [TestMethod]
        public void OpeningAnotherProject_FromTheNameBox_LeavesTheOthersName() => Run(lifetime =>
        {
            var (window, node, project) = BestFitShell.Open(BestFitShell.Example("manual-entry-example"));
            lifetime.MainWindow = window;
            string other = Copy("usgs-peak-download-example");
            window.Click(node.NodeHeader);
            BestFitShell.Frame();
            window.Click(BestFitShell.Shown<ProjectPropertiesControl>(window).FindControl<NameTextPropertyControl>("NameTextBox").NameTextBox);
            window.OpenRecentProject(other);
            BestFitShell.Frame();
            window.Click(BestFitShell.Shown<ProjectPropertiesControl>(window).FindControl<Control>("Description"));
            BestFitShell.Frame();

            Assert.AreEqual("usgs-peak-download-example", project.Name);
            Assert.IsFalse(project.IsDirty);
            project.Description = "Saved in its own file";
            window.SaveProject();
            Assert.AreEqual("Saved in its own file", StoredDescription(other));
        });

        [TestMethod]
        public void Quitting_AfterNo_LeavesTheFileAsItWas() => Run(lifetime =>
        {
            var (window, _, project) = BestFitShell.Open(BestFitShell.Example("manual-entry-example"));
            lifetime.MainWindow = window;
            lifetime.ShutdownRequested += (_, e) => e.Cancel = true; // the test session's dispatcher goes on
            string file = project.FullFileName, saved = project.Description;
            project.Description = "Not to be saved";
            using (WindowAnswers.WhenOpened<MessageBoxWindow>(question => BestFitShell.ClickButton(question, "No")))
            {
                window.Close();
            }

            Assert.IsFalse(window.IsVisible);
            Assert.AreEqual(saved, StoredDescription(file));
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
        public void Quitting_WithADialogOpen_IsRefused_AndClosingWithAFileDialogOpenIsNot() => Run(lifetime =>
        {
            if (OperatingSystem.IsWindows()) return; // it has no Quit
            Window window = lifetime.MainWindow = BestFitShell.Open(BestFitShell.Example("manual-entry-example")).Window;
            int closings = 0;
            void Quit(string during)
            {
                Assert.IsFalse(lifetime.TryShutdown(), during);
                Assert.AreEqual(0, closings, during);
            }
            void Refuse(object sender, WindowClosingEventArgs e)
            {
                closings++;
                e.Cancel = true; // so that a failure doesn't end the test session
            }
            window.Closing += Refuse;

            // A dialog cleans up as it closes, so it mustn't be told that it is.
            var dialog = new Window();
            bool stillOpen = false, told = false;
            dialog.Closing += (_, _) => told = true;
            Dispatcher.UIThread.Post(() =>
            {
                Quit("a dialog");
                stillOpen = dialog.IsVisible && !told;
                dialog.Close();
            }, DispatcherPriority.Background);
            dialog.ShowDialog();
            Assert.IsTrue(stillOpen);

            // Linux's file dialogs belong to another process, and leave the window's X enabled.
            var fileDialog = new TaskCompletionSource<string[]>();
            Dispatcher.UIThread.Post(() =>
            {
                Quit("a file dialog");
                window.Closing -= Refuse;
                lifetime.ShutdownRequested += (_, e) => e.Cancel = true; // the test session's dispatcher goes on
                window.Close();
                fileDialog.SetResult([]);
            }, DispatcherPriority.Background);
            Modal.Wait(fileDialog.Task);
            Assert.IsFalse(window.IsVisible);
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
            string blank = BestFitProject.GetInstance().FullFileName;
            var questions = new List<string>();
            using (Window.WindowOpenedEvent.AddClassHandler<MessageBoxWindow>((box, _) => Dispatcher.UIThread.Post(() =>
            {
                questions.Add(box.FindControl<TextBlock>("MessageText")!.Text);
                // macOS also asks the application to open the file its command line names.
                if (questions.Count == 1) RMC_BestFit.App.OpenFiles(window, new FileOpenEventArgs([file], FileOpenSource.Activation));
                BestFitShell.ClickButton(box, "OK");
            }, DispatcherPriority.Background)))
            {
                RMC_BestFit.App.OpenFiles(window, new FileOpenEventArgs([file], FileOpenSource.CommandLine));
            }

            StringAssert.StartsWith(questions.Single(), "You are opening a project created with version 1.0");
            BestFitProject project = BestFitProject.GetInstance();
            Assert.AreEqual(file, project.FullFileName);
            Assert.AreNotEqual(0, project.ElementCollections.Sum(collection => collection.Count));
            File.Delete(blank);
            window.Show(); // so that it's closed after the test
        });

        [TestMethod]
        public void AFileFromFinder_DuringARunOrADialog_LeavesTheProjectOpen() => Run(lifetime =>
        {
            var (window, _, project) = BestFitShell.Open(BestFitShell.Example("manual-entry-example"));
            lifetime.MainWindow = window;
            string open = project.FullFileName;
            var finder = new FileOpenEventArgs([Copy("usgs-peak-download-example")], FileOpenSource.Activation);
            int told = 0;
            void Refused(string during)
            {
                using (WindowAnswers.WhenOpened<MessageBoxWindow>(message =>
                {
                    told++;
                    BestFitShell.ClickButton(message, "OK");
                }))
                {
                    RMC_BestFit.App.OpenFiles(window, finder);
                }
                Assert.AreEqual(open, project.FullFileName, during);
            }

            ShellPublicVariables.SimulationInProgress = true;
            try
            {
                Refused("a run");
            }
            finally
            {
                ShellPublicVariables.SimulationInProgress = false;
            }

            var dialog = new Window();
            Dispatcher.UIThread.Post(() =>
            {
                Refused("a dialog");
                dialog.Close();
            }, DispatcherPriority.Background);
            dialog.ShowDialog();

            // The operating system's file dialog isn't one of the application's windows.
            var fileDialog = new TaskCompletionSource<string[]>();
            Dispatcher.UIThread.Post(() =>
            {
                Refused("a file dialog");
                fileDialog.SetResult([]);
            }, DispatcherPriority.Background);
            Modal.Wait(fileDialog.Task);

            Assert.AreEqual(3, told);
            RMC_BestFit.App.OpenFiles(window, finder);
            Assert.AreEqual(finder.Paths[0], project.FullFileName, "it opens once nothing else goes on");
        });

        /// <summary>Reads a saved project on an instance of its own, as when the application starts again.</summary>
        private static T Read<T>(string file, Func<BestFitProject, T> read)
        {
            var project = (BestFitProject)Activator.CreateInstance(typeof(BestFitProject), nonPublic: true);
            project.FullFileName = file;
            project.Open();
            try
            {
                return read(project);
            }
            finally
            {
                project.Close();
            }
        }

        private static string StoredDescription(string file, string table = "Project", string item = null)
        {
            using var connection = new SQLiteConnection("Data Source=" + file);
            connection.Open();
            using var command = new SQLiteCommand($"SELECT Description FROM [{table}] WHERE Name = $name OR $name IS NULL", connection);
            command.Parameters.AddWithValue("$name", item);
            return (string)command.ExecuteScalar();
        }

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
