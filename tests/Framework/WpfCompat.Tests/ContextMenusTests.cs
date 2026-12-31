using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Markup.Xaml.MarkupExtensions;
using Avalonia.Media;
using Avalonia.Threading;
using WpfCompat.Input;

namespace WpfCompat.Tests;

/// <summary>Context menus open and close as WPF's do.</summary>
[TestClass]
public sealed class ContextMenusTests
{
    /// <summary>WPF closes the menu first; closed last, it would take focus back from what its item opened.</summary>
    [TestMethod]
    public void ContextMenu_IsClosedAndHasGivenFocusBack_WhenItsItemsClickRuns()
    {
        HeadlessSession.Run(() =>
        {
            CommandManager.InvalidateRequerySuggested();
            TextBox before = new(), opened = new();
            var item = new MenuItem { Header = "Open" };
            var menu = new ContextMenu { Items = { new MenuItem { Header = "More", Items = { item } } } };
            var window = new Window { Width = 300, Height = 200, Content = new StackPanel { Children = { before, opened } } };
            window.Show();
            before.Focus();
            menu.Open(before);
            ((MenuItem)menu.Items[0]!).IsSubMenuOpen = true;
            Dispatcher.UIThread.RunJobs();
            bool wasOpen = true, hadFocus = false;
            item.Click += (_, _) =>
            {
                (wasOpen, hadFocus) = (menu.IsOpen, before.IsFocused);
                opened.Focus();
            };

            TopLevel popup = TopLevel.GetTopLevel(item)!;
            Point at = item.TranslatePoint(new Point(5, 5), popup)!.Value;
            popup.MouseMove(at);
            popup.MouseDown(at, MouseButton.Left);
            popup.MouseUp(at, MouseButton.Left);

            Assert.AreEqual((false, true), (wasOpen, hadFocus));
            Assert.IsTrue(opened.IsFocused);
            window.Close();
        });
    }

    [TestMethod]
    public void ContextMenu_ClosesTheOneBefore_WhenItOpens()
    {
        HeadlessSession.Run(() =>
        {
            CommandManager.InvalidateRequerySuggested();
            var box = new TextBox();
            var window = new Window { Width = 300, Height = 200, Content = box };
            window.Show();
            ContextMenu first = new() { Items = { new MenuItem() } }, second = new() { Items = { new MenuItem() } };
            first.Open(box);
            second.Open(box);
            Assert.AreEqual((false, true), (first.IsOpen, second.IsOpen));
            second.Close();
            first.Open(box);
            Assert.IsTrue(first.IsOpen);
            window.Close();
        });
    }

    /// <summary>As after a change between the Light and Blue themes, which share a theme variant.</summary>
    [TestMethod]
    public void ContextMenu_TakesAResourceChangedWhileItWasClosed_WhenItOpens()
    {
        HeadlessSession.Run(() =>
        {
            CommandManager.InvalidateRequerySuggested();
            var box = new TextBox();
            var window = new Window { Width = 300, Height = 200, Content = box };
            window.Show();
            IResourceDictionary resources = Application.Current!.Resources;
            resources["Menu"] = Brushes.White;
            ContextMenu menu = new() { Items = { new MenuItem() } };
            menu[!TemplatedControl.BackgroundProperty] = new DynamicResourceExtension("Menu");
            box.ContextMenu = menu;
            menu.Open(box);
            Assert.AreEqual(Brushes.White, menu.Background);
            menu.Close();

            resources["Menu"] = Brushes.Blue;
            menu.Open(box);

            Assert.AreEqual(Brushes.Blue, menu.Background);
            resources.Remove("Menu");
            window.Close();
        });
    }
}
