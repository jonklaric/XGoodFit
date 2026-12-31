using AvalonDock.Layout;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Dock.Avalonia.Controls;
using FrameworkInterfaces;
using FrameworkUI.MessageWindow;
using FrameworkUI.ProjectExplorer;
using GenericControls;

namespace FrameworkUI.Tests;

/// <summary>
/// The main window: the shell's panes in their dock layout, documents and the Window menu, the layout
/// saved to and loaded from a project, closing with the unsaved-element prompts, options and themes.
/// </summary>
[TestClass]
public sealed class MainWindowTests
{
    private static List<LayoutAnchorable> Anchorables(MainWindow window) =>
        window.MainDock.Layout.Descendents().OfType<LayoutAnchorable>().ToList();

    private static LayoutAnchorable Anchorable(MainWindow window, string contentId) =>
        Anchorables(window).Single(a => a.ContentId == contentId);

    private static List<LayoutDocument> Documents(MainWindow window) =>
        window.MainDock.Layout.Descendents().OfType<LayoutDocument>().ToList();

    // The Window menu's entries for the open documents, "1 name", "2 name"..., which it lists as it opens.
    private static string[] WindowMenuEntries(MainWindow window)
    {
        window.WindowMenuItem.IsSubMenuOpen = true;
        TestInput.Frame();
        string[] entries = window.WindowMenuItem.Items.OfType<MenuItem>().Select(m => m.Header as string)
            .Where(h => h is { Length: > 0 } && char.IsDigit(h[0])).Select(h => h!).ToArray();
        window.WindowMenuItem.IsSubMenuOpen = false;
        TestInput.Frame();
        return entries;
    }

    [TestMethod]
    public void MainWindow_ShowsTheProjectInItsPanes()
    {
        HeadlessSession.Run(() =>
        {
            ThemeManager.SetTheme(ThemeColor.Light);
            Shell.UseTemporaryFolder();
            var project = ExplorerTests.SampleProject();
            var (window, controller) = Shell.Open(project);
            try
            {
                var anchorables = Anchorables(window);
                CollectionAssert.AreEqual(
                    new[] { ShellPublicVariables.ProjectExplorerContentID, ShellPublicVariables.MessageWindowContentID, ShellPublicVariables.PropertiesWindowContentID },
                    anchorables.Select(a => a.ContentId).ToArray());
                Assert.IsInstanceOfType(anchorables[0].Content, typeof(ProjectExplorerTreeView));
                Assert.IsInstanceOfType(anchorables[1].Content, typeof(MessageWindowControl));
                Assert.IsInstanceOfType(anchorables[2].Content, typeof(ProjectPropertiesControl));

                var tree = (ProjectExplorerTreeView)anchorables[0].Content!;
                Assert.AreSame(controller, tree.ProjectNode);
                Assert.IsTrue(tree.GetVisualDescendants().OfType<NodeHeader>().Count() >= 6, "the explorer shows the project's nodes");
                Assert.AreEqual($"{ShellPublicVariables.SoftwareName} {ShellPublicVariables.SoftwareVersion}  -  {project.FullFileName}", window.Title, "the title names the application's version and the project's file");
                CollectionAssert.Contains(window.ProjectMenu.Items.OfType<MenuItem>().Select(m => m.Header).ToArray(), "New Test Element...",
                    "the Project menu has the application's items");

                // As upstream, the project properties' value columns take the Software Version
                // control's value width (each binds its PropertyWidth to SoftwareVersion's
                // ActualPropertyWidth), so they line up.
                var properties = (ProjectPropertiesControl)anchorables[2].Content!;
                var controls = properties.GetVisualDescendants().OfType<UserControl>().Where(c => c.Name is "NameTextBox" or "Description" or "CreationDate" or "LastModified" or "FileDirectory").ToList();
                var version = properties.GetVisualDescendants().OfType<TextPropertyControl>().Single(c => c.Name == "SoftwareVersion");
                Assert.AreEqual(5, controls.Count);
                Assert.IsTrue(version.ActualPropertyWidth > 0, "the software version's value has a width");
                foreach (UserControl control in controls)
                {
                    GridLength width = control switch
                    {
                        NameTextPropertyControl c => c.PropertyWidth,
                        ResizeableTextPropertyControl c => c.PropertyWidth,
                        TextPropertyControl c => c.PropertyWidth,
                        _ => throw new InvalidOperationException(control.Name),
                    };
                    Assert.AreEqual(version.ActualPropertyWidth, width.Value, 0.5, $"{control.Name} lines up with the software version");
                }

                // The File Directory shows the path's start on one line. Wrapped, as upstream's control does by
                // default, Avalonia's line breaking left a Windows path's first line at "C:" alone (WPF breaks
                // before backslashes).
                var directory = properties.GetVisualDescendants().OfType<TextPropertyControl>().Single(c => c.Name == "FileDirectory");
                var presenter = directory.GetVisualDescendants().OfType<Avalonia.Controls.Presenters.TextPresenter>().Single();
                Assert.AreEqual(project.FileDirectory, presenter.Text);
                Assert.AreEqual(1, presenter.TextLayout.TextLines.Count, "the path isn't wrapped");
                var wrapped = new Avalonia.Media.TextFormatting.TextLayout(@"C:\Users\Someone\AppData\Local\Temp\project",
                    new Typeface("Segoe UI"), 12, Brushes.Black, textWrapping: TextWrapping.WrapWithOverflow, maxWidth: 145);
                Assert.AreEqual(2, wrapped.TextLines[0].FirstTextSourceIndex + wrapped.TextLines[0].Length,
                    "Avalonia still breaks a wrapped Windows path after its drive (if not, wrapping could come back)");
            }
            finally
            {
                Shell.Close(window);
            }
        });
    }

    [TestMethod]
    public void ClosingADocument_LetsItsViewGo()
    {
        HeadlessSession.Run(() =>
        {
            ThemeManager.SetTheme(ThemeColor.Light);
            Shell.UseTemporaryFolder();
            var project = ExplorerTests.SampleProject();
            var (window, controller) = Shell.Open(project);
            try
            {
                // Dock.Avalonia.AvalonDock kept a closed document's view among the docking manager's logical
                // children, so it stayed in memory for the window's life (MainWindow.ReleaseClosedContent).
                var dock = window.FindControl<AvalonDock.DockingManager>("MainDock")!;
                WeakReference view = OpenAndCloseADocument(window, controller, project, dock);
                controller.ClosedDocuments.Clear();
                for (int i = 0; i < 5 && view.IsAlive; i++)
                {
                    System.Threading.Thread.Sleep(150);
                    Avalonia.Headless.AvaloniaHeadlessPlatform.ForceRenderTimerTick();
                    Dispatcher.UIThread.RunJobs();
                    GC.Collect();
                    GC.WaitForPendingFinalizers();
                }
                Assert.IsFalse(view.IsAlive, "the closed document's view is let go");
            }
            finally
            {
                Shell.Close(window);
            }
        });
    }

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    private static WeakReference OpenAndCloseADocument(MainWindow window, TestController controller, TestProject project, AvalonDock.DockingManager dock)
    {
        var series = project.Collection("Time Series Data");
        window.DoubleClick(ElementNode.FindElementNode(series[0], controller)!.NodeHeader);
        LayoutDocument document = Documents(window).Single();
        var view = (TestDocument)document.Content!;
        CollectionAssert.Contains(DockLogicalChildren(dock), view, "an open document's view is the dock's logical child");
        document.Close();
        Dispatcher.UIThread.RunJobs();
        CollectionAssert.DoesNotContain(DockLogicalChildren(dock), view, "a closed document's view isn't");
        return new WeakReference(view);
    }

    private static List<object> DockLogicalChildren(AvalonDock.DockingManager dock)
    {
        var children = new List<object>();
        System.Collections.IEnumerator enumerator = dock.LogicalChildrenPublic;
        while (enumerator.MoveNext())
            children.Add(enumerator.Current);
        return children;
    }

    [TestMethod]
    public void DoubleClick_OpensTheElementsDocument_ListedInTheWindowMenu()
    {
        HeadlessSession.Run(() =>
        {
            ThemeManager.SetTheme(ThemeColor.Light);
            Shell.UseTemporaryFolder();
            var project = ExplorerTests.SampleProject();
            var (window, controller) = Shell.Open(project);
            try
            {
                var series = project.Collection("Time Series Data");
                window.DoubleClick(ElementNode.FindElementNode(series[0], controller)!.NodeHeader);
                window.DoubleClick(ElementNode.FindElementNode(series[1], controller)!.NodeHeader);

                var documents = Documents(window);
                CollectionAssert.AreEqual(new[] { "Daily Discharge", "Daily Stage" }, documents.Select(d => d.Title).ToArray());
                Assert.AreSame(series[1], ((TestDocument)documents[1].Content!).Element, "each document is its element's");
                Assert.IsTrue(documents[1].IsSelected, "the last opened is selected");
                var properties = Anchorable(window, ShellPublicVariables.PropertiesWindowContentID).Content as TestProperties;
                Assert.AreSame(series[1], properties?.Element, "and the properties window shows its properties");
                CollectionAssert.AreEqual(new[] { "1 Daily Discharge", "2 Daily Stage" }, WindowMenuEntries(window), "the Window menu lists them");

                // Opening an element whose document is open selects that document rather than opening another.
                window.DoubleClick(ElementNode.FindElementNode(series[0], controller)!.NodeHeader);
                Assert.AreEqual(2, Documents(window).Count);
                Assert.IsTrue(documents[0].IsSelected, "the open document is selected");

                // Closing a document gives it back to the application and takes it off the Window menu.
                var closing = (TestDocument)documents[1].Content!;
                documents[1].Close();
                Dispatcher.UIThread.RunJobs();
                CollectionAssert.Contains(controller.ClosedDocuments, closing);
                CollectionAssert.AreEqual(new[] { "1 Daily Discharge" }, WindowMenuEntries(window));
            }
            finally
            {
                Shell.Close(window);
            }
        });
    }

    /// <summary>
    /// XGoodFit addition: while an analysis runs, its Estimate button disables the open documents
    /// (DisableOpenWindows) and enables them when it finishes. As in WPF's AvalonDock, the selected document stays
    /// selected and shown, disabled, and is shown enabled afterwards: Dock's adapter moves the selection off
    /// disabled content, which left the document pane empty during the run and after it.
    /// </summary>
    [TestMethod]
    public void DisablingTheOpenWindows_ForARun_KeepsTheSelectedDocumentShown()
    {
        HeadlessSession.Run(() =>
        {
            ThemeManager.SetTheme(ThemeColor.Light);
            Shell.UseTemporaryFolder();
            var project = ExplorerTests.SampleProject();
            var (window, controller) = Shell.Open(project);
            try
            {
                var series = project.Collection("Time Series Data");
                window.DoubleClick(ElementNode.FindElementNode(series[1], controller)!.NodeHeader);
                window.DoubleClick(ElementNode.FindElementNode(series[0], controller)!.NodeHeader);
                var documents = Documents(window);
                Assert.AreEqual("Daily Discharge", documents.Single(d => d.IsSelected).Title, "the last opened is selected");
                var selected = documents.Single(d => d.IsSelected);
                var content = (Control)selected.Content!;

                ShellPublicVariables.SimulationInProgress = true;
                window.DisableOpenWindows();
                TestInput.Frame();
                Assert.IsTrue(selected.IsSelected, "the selected document stays selected while the analysis runs");
                Assert.IsFalse(selected.IsEnabled, "and disabled");
                Assert.IsFalse(content.IsEnabled);
                Assert.IsNotNull(TopLevel.GetTopLevel(content), "and shown");
                Assert.IsTrue(documents.All(d => !d.IsEnabled), "every document is disabled");

                ShellPublicVariables.SimulationInProgress = false;
                window.EnableOpenWindows();
                TestInput.Frame();
                Assert.IsTrue(selected.IsSelected, "the document is selected once the analysis ends");
                Assert.IsTrue(selected.IsEnabled && content.IsEnabled, "and enabled");
                Assert.IsNotNull(TopLevel.GetTopLevel(content), "and shown");
                Assert.IsTrue(selected.IsActive, "and active");
            }
            finally
            {
                ShellPublicVariables.SimulationInProgress = false;
                Shell.Close(window);
            }
        });
    }

    [TestMethod]
    public void WindowsDialog_ListsTheOpenDocuments_AndClosesTheSelectedOnes()
    {
        HeadlessSession.Run(() =>
        {
            ThemeManager.SetTheme(ThemeColor.Light);
            Shell.UseTemporaryFolder();
            var project = ExplorerTests.SampleProject();
            var (window, controller) = Shell.Open(project);
            try
            {
                var series = project.Collection("Time Series Data");
                window.DoubleClick(ElementNode.FindElementNode(series[0], controller)!.NodeHeader);
                window.DoubleClick(ElementNode.FindElementNode(series[1], controller)!.NodeHeader);

                string[]? listed = null;
                using (Dialogs.WhenOpened<OpenWindowsDialog>(dialog =>
                {
                    listed = dialog.Windows.Collection.Select(w => w.Name).ToArray();
                    dialog.MyDataGrid.SelectedItem = dialog.Windows.Collection[0];
                    TestInput.Frame();
                    Dialogs.Click(dialog, "Close Window(s)");
                    dialog.Close();
                }))
                {
                    var windowsItem = window.WindowMenuItem.Items.OfType<MenuItem>().Single(m => (string?)m.Header == "Windows...");
                    windowsItem.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
                }
                CollectionAssert.AreEqual(new[] { "Daily Discharge", "Daily Stage" }, listed, "Window > Windows... lists the open documents");
                CollectionAssert.AreEqual(new[] { "Daily Stage" }, Documents(window).Select(d => d.Title).ToArray(), "and Close Window(s) closes the selected one");
            }
            finally
            {
                Shell.Close(window);
            }
        });
    }

    [TestMethod]
    public void Closing_AsksAboutUnsavedElements_CancelKeepsTheWindowAndSaveSavesThem()
    {
        HeadlessSession.Run(() =>
        {
            ThemeManager.SetTheme(ThemeColor.Light);
            Shell.UseTemporaryFolder();
            var project = ExplorerTests.SampleProject();
            var (window, _) = Shell.Open(project);
            try
            {
                var element = (TestElement)project.Collection("Time Series Data")[1];
                element.IsDirty = true;

                string[]? listed = null;
                using (Dialogs.WhenOpened<SaveElementsDialog>(dialog =>
                {
                    listed = dialog.ElementItems.Select(i => i.Element.Name).ToArray();
                    Dialogs.Click(dialog, "Cancel");
                }))
                {
                    window.Close();
                }
                CollectionAssert.AreEqual(new[] { "Daily Stage" }, listed, "the dialog lists the unsaved elements");
                Assert.IsTrue(window.IsVisible, "Cancel keeps the window open");
                Assert.AreEqual(0, element.Saves);

                using (Dialogs.WhenOpened<SaveElementsDialog>(dialog => Dialogs.Click(dialog, "Save")))
                {
                    window.Close();
                }
                Assert.IsFalse(window.IsVisible, "Save closes the window");
                Assert.AreEqual(1, element.Saves, "having saved the element");
                CollectionAssert.Contains(project.Calls, "Save", "and the project");
            }
            finally
            {
                Shell.Close(window);
            }
        });
    }

    [TestMethod]
    public void Closing_WithoutSaving_RevertsTheElements()
    {
        HeadlessSession.Run(() =>
        {
            ThemeManager.SetTheme(ThemeColor.Light);
            Shell.UseTemporaryFolder();
            var project = ExplorerTests.SampleProject();
            var (window, _) = Shell.Open(project);
            try
            {
                var element = (TestElement)project.Collection("Fitting Analysis")[0];
                element.IsDirty = true;
                using (Dialogs.WhenOpened<SaveElementsDialog>(dialog => Dialogs.Click(dialog, "Don't Save")))
                {
                    window.Close();
                }
                Assert.IsFalse(window.IsVisible);
                Assert.AreEqual(0, element.Saves, "Don't Save doesn't save");
                Assert.AreEqual(1, element.Opens, "but reloads the element's saved state");
            }
            finally
            {
                Shell.Close(window);
            }
        });
    }

    [TestMethod]
    public void Closing_AsksAboutAnUnsavedProject()
    {
        HeadlessSession.Run(() =>
        {
            ThemeManager.SetTheme(ThemeColor.Light);
            Shell.UseTemporaryFolder();
            var project = ExplorerTests.SampleProject();
            var (window, _) = Shell.Open(project);
            try
            {
                project.IsDirty = true;
                string? message = null;
                using (Dialogs.WhenOpened<MessageBoxWindow>(box =>
                {
                    message = Dialogs.Text(box);
                    Dialogs.Click(box, "Yes");
                }))
                {
                    window.Close();
                }
                StringAssert.Contains(message, "The project has unsaved changes. Would you like to save before closing?");
                Assert.IsFalse(window.IsVisible);
                CollectionAssert.Contains(project.Calls, "Save", "Yes saves the project");
            }
            finally
            {
                Shell.Close(window);
            }
        });
    }

    [TestMethod]
    public void Layout_IsSavedToTheProject_AndRestoredWithItsDocuments()
    {
        HeadlessSession.Run(() =>
        {
            ThemeManager.SetTheme(ThemeColor.Light);
            Shell.UseTemporaryFolder();
            var project = ExplorerTests.SampleProject();
            var series = project.Collection("Time Series Data");
            var (window, controller) = Shell.Open(project);
            window.DoubleClick(ElementNode.FindElementNode(series[1], controller)!.NodeHeader);
            window.Close();
            Dispatcher.UIThread.RunJobs();
            StringAssert.Contains(project.AvalonDockLayout, "<LayoutDocument Title=\"Daily Stage\"", "closing saves the layout to the project");
            Assert.IsTrue(File.Exists(ShellPublicVariables.DefaultAvalonDockLayoutFilePath), "and as the default layout");

            // Opening the project again restores its document.
            (window, controller) = Shell.Open(project);
            try
            {
                var document = Documents(window).Single();
                Assert.AreEqual("Daily Stage", document.Title);
                Assert.AreSame(series[1], ((TestDocument)document.Content!).Element);
                CollectionAssert.AreEqual(new[] { "1 Daily Stage" }, WindowMenuEntries(window));
            }
            finally
            {
                Shell.Close(window);
            }
        });
    }

    [TestMethod]
    public void StoredLayout_OfABestFitProject_IsRestored()
    {
        HeadlessSession.Run(() =>
        {
            ThemeManager.SetTheme(ThemeColor.Light);
            Shell.UseTemporaryFolder();
            // As a session of upstream's application left it: the layout in the project, and a default layout.
            var project = new TestProject(Path.Combine(Path.GetTempPath(), "usgs-download-example.test"),
                ("Time Series Data", ["USGS - 01134500 - Daily Discharge", "USGS - 07010000 - Daily Stage"]))
            {
                AvalonDockLayout = ShellTests.StoredLayout,
            };
            Directory.CreateDirectory(ShellPublicVariables.AvalonDockLayoutFolderPath);
            File.WriteAllText(ShellPublicVariables.DefaultAvalonDockLayoutFilePath, ShellTests.StoredLayout);

            var (window, _) = Shell.Open(project);
            try
            {
                var documents = Documents(window);
                CollectionAssert.AreEqual(new[] { "USGS - 01134500 - Daily Discharge", "USGS - 07010000 - Daily Stage" },
                    documents.Select(d => d.Title).ToArray(), "the documents the layout lists are opened");
                CollectionAssert.AreEqual(project.Collection("Time Series Data").ToArray(),
                    documents.Select(d => ((TestDocument)d.Content!).Element).ToArray());
                Assert.IsTrue(documents[0].IsSelected, "with the one it selected selected");

                var explorerGroup = window.MainDock.Layout.Descendents().OfType<LayoutAnchorablePaneGroup>().First();
                Assert.AreEqual(340d, explorerGroup.DockWidth.Value, "and the panes at its sizes");
                Assert.IsInstanceOfType(Anchorable(window, ShellPublicVariables.ProjectExplorerContentID).Content, typeof(ProjectExplorerTreeView),
                    "the shell's panes keep their content");
            }
            finally
            {
                Shell.Close(window);
            }
        });
    }

    [TestMethod]
    public void WindowMenu_ActivatesARestoredDocument()
    {
        HeadlessSession.Run(() =>
        {
            ThemeManager.SetTheme(ThemeColor.Light);
            Shell.UseTemporaryFolder();
            var project = ExplorerTests.SampleProject();
            var series = project.Collection("Time Series Data");
            var (window, controller) = Shell.Open(project);
            window.DoubleClick(ElementNode.FindElementNode(series[0], controller)!.NodeHeader);
            window.DoubleClick(ElementNode.FindElementNode(series[1], controller)!.NodeHeader);
            window.Close();
            Dispatcher.UIThread.RunJobs();
            (window, controller) = Shell.Open(project);
            try
            {
                var other = Documents(window).Single(d => !d.IsSelected);
                window.WindowMenuItem.IsSubMenuOpen = true;
                TestInput.Frame();
                window.WindowMenuItem.Items.OfType<MenuItem>().Single(m => m.Header is string h && h.EndsWith(" " + other.Title, StringComparison.Ordinal))
                    .RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
                window.WindowMenuItem.IsSubMenuOpen = false;
                TestInput.Frame();

                Assert.IsTrue(other.IsSelected, "the Window menu shows the document");
                Assert.IsTrue(other.IsActive, "and makes it the active one, which Undo acts on");
                IElement element = ((TestDocument)other.Content!).Element;
                Assert.AreSame(element, (Anchorable(window, ShellPublicVariables.PropertiesWindowContentID).Content as TestProperties)?.Element, "with its properties");
                Assert.IsTrue(ElementNode.FindElementNode(element, controller)!.IsSelected, "and its node selected");
            }
            finally
            {
                Shell.Close(window);
            }
        });
    }

    [TestMethod]
    public void AProjectInAFolderNamedAsTheTemporaryOne_IsSavedInPlace()
    {
        HeadlessSession.Run(() =>
        {
            ThemeManager.SetTheme(ThemeColor.Light);
            Shell.UseTemporaryFolder();
            var project = ExplorerTests.SampleProject();
            var (window, _) = Shell.Open(project);
            try
            {
                // As /home/me/tmp/x.test, where the temporary folder is /tmp/.
                string temporary = Path.GetTempPath();
                string file = Path.Join(Shell.Folder, temporary[Path.GetPathRoot(temporary)!.Length..], "x.test");
                window.OpenProject(file);
                StringAssert.EndsWith(window.Title, file, "the title shows the project's path");

                project.IsDirty = true;
                project.Calls.Clear();
                window.SaveProject();
                CollectionAssert.AreEqual(new[] { "Save" }, project.Calls, "saving doesn't ask for a file");
            }
            finally
            {
                project.IsDirty = false; // closing would ask to save it
                Shell.Close(window);
            }
        });
    }

    [TestMethod]
    public void OpenRecentProject_RefusesAProjectAnotherCopyHasOpen()
    {
        // On Windows the other copy's window title tells, which needs another process.
        if (OperatingSystem.IsWindows()) return;
        HeadlessSession.Run(() =>
        {
            ThemeManager.SetTheme(ThemeColor.Light);
            Shell.UseTemporaryFolder();
            var shared = ExplorerTests.SampleProject();
            var (first, _) = Shell.Open(shared);
            string file = shared.FullFileName;
            var project = new TestProject("other.test");
            var (second, _) = Shell.Open(project);
            try
            {
                StringAssert.Contains(Open(second), "xgf-explorer is already open in another instance");
                Assert.AreNotEqual(file, project.FullFileName, "the second window keeps its project");

                // As when the user cancels a legacy project's migration.
                shared.FullFileName = Path.Combine(Path.GetTempPath(), "blank.test");
                Assert.IsNull(Open(second), "once the other has gone back to a temporary project, it opens");
                Assert.AreEqual(file, project.FullFileName);

                second.Close();
                Assert.IsNull(Open(first), "and once the other has closed");
                Assert.AreEqual(file, shared.FullFileName);
            }
            finally
            {
                second.Close();
                Shell.Close(first);
            }

            // The message it answers, if there is one.
            string? Open(MainWindow window)
            {
                string? message = null;
                using (Dialogs.WhenOpened<MessageBoxWindow>(box => { message = Dialogs.Text(box); box.Close(); }))
                {
                    window.OpenRecentProject(file);
                }
                return message;
            }
        });
    }

    [TestMethod]
    public void ToolTabs_ReactToTheMouse_InAPaneOfTwoTools()
    {
        HeadlessSession.Run(() =>
        {
            ThemeManager.SetTheme(ThemeColor.Light);
            Shell.UseTemporaryFolder();
            var (window, _) = Shell.Open(ExplorerTests.SampleProject());
            try
            {
                // Dock Properties into the Message Window's pane.
                var properties = Anchorable(window, ShellPublicVariables.PropertiesWindowContentID);
                var message = Anchorable(window, ShellPublicVariables.MessageWindowContentID);
                ((LayoutAnchorablePane)properties.Parent!).Children.Remove(properties);
                ((LayoutAnchorablePane)message.Parent!).Children.Add(properties);
                TestInput.Frame();
                var other = window.GetVisualDescendants().OfType<ToolTabStripItem>().Single(t => t.IsEffectivelyVisible && !t.IsSelected);
                LayoutAnchorable otherTool = message.IsSelected ? properties : message;

                window.MouseMove(window.CenterOf(other));
                Assert.IsTrue(other.IsPointerOver, "the tab under the pointer is hovered");
                window.Click(other);
                Assert.IsTrue(other.IsSelected && otherTool.IsSelected, "a click on the other tab selects it");
            }
            finally
            {
                Shell.Close(window);
            }
        });
    }

    [TestMethod]
    public void ThemeSwitch_ReachesTheShellAndItsFloatingWindows()
    {
        HeadlessSession.Run(() =>
        {
            ThemeManager.SetTheme(ThemeColor.Light);
            Shell.UseTemporaryFolder();
            var (window, _) = Shell.Open(ExplorerTests.SampleProject());
            try
            {
                Anchorable(window, ShellPublicVariables.PropertiesWindowContentID).Float();
                Dispatcher.UIThread.RunJobs();
                Window floating = window.MainDock.FloatingWindows.OfType<Window>().Single();
                var tree = (ProjectExplorerTreeView)Anchorable(window, ShellPublicVariables.ProjectExplorerContentID).Content!;

                foreach (ThemeColor theme in new[] { ThemeColor.Dark, ThemeColor.Blue, ThemeColor.Light })
                {
                    ThemeManager.SetTheme(theme);
                    Dispatcher.UIThread.RunJobs();
                    Assert.AreEqual(DockThemeTests.Background(theme), DockThemeTests.BrushColour(window.MainDock, "Vs2013Dock.Background"), $"{theme}: the dock");
                    Assert.AreEqual(DockThemeTests.Background(theme), DockThemeTests.BrushColour(floating, "Vs2013Dock.Background"), $"{theme}: its floating window");
                    var treeBackground = (ISolidColorBrush)Application.Current!.FindResource("TreeView.Static.Background")!;
                    Assert.AreEqual(treeBackground.Color, ((ISolidColorBrush)tree.Background!).Color, $"{theme}: the explorer");
                }
            }
            finally
            {
                ThemeManager.SetTheme(ThemeColor.Light);
                Shell.Close(window);
            }
        });
    }

    [TestMethod]
    public void Options_ApplySavesTheUserSettings_AndSwitchesTheTheme()
    {
        HeadlessSession.Run(() =>
        {
            ThemeManager.SetTheme(ThemeColor.Light);
            Shell.UseTemporaryFolder();
            var (window, _) = Shell.Open(ExplorerTests.SampleProject());
            try
            {
                using (Dialogs.WhenOpened<OptionsDialog>(dialog =>
                {
                    Assert.AreEqual("Light", dialog.GeneralOptions.ColorThemeComboBox.SelectedItem, "the dialog shows the settings");
                    dialog.GeneralOptions.ColorThemeComboBox.SelectedItem = "Dark";
                    dialog.GeneralOptions.LayoutCheckBox.IsChecked = false;
                    Dialogs.Click(dialog, "Apply");
                    Dialogs.Click(dialog, "Cancel");
                }))
                {
                    window.OptionsMenuItem.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
                }
                Assert.AreEqual(ThemeColor.Dark, ThemeManager.CurrentThemeColor, "Apply switches the theme");

                // The settings are in the user settings file.
                UserSettings.RestoreDefaults();
                UserSettings.Load(ShellPublicVariables.UserSettingsFilePath);
                Assert.AreEqual("Dark", UserSettings.ColorTheme);
                Assert.IsFalse(UserSettings.SaveWindowLayout);
            }
            finally
            {
                ThemeManager.SetTheme(ThemeColor.Light);
                Shell.Close(window);
            }
        });
    }
}
