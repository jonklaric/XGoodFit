using Avalonia.Controls;
using Avalonia.Markup.Xaml.Styling;

namespace FrameworkUI.Tests;

/// <summary>FrameworkUI's icon dictionary, which the application's resources merge.</summary>
[TestClass]
public sealed class IconDictionaryTests
{
    [TestMethod]
    [DataRow("TCUIcon")]
    [DataRow("AboutIcon")]
    [DataRow("CopyIcon")]
    public void MenuIcons_AreANewElementForEachLookup(string key)
    {
        HeadlessSession.Run(() =>
        {
            // IconDictionary.axaml says what a single shared element kept alive.
            var source = new Uri("avares://FrameworkUI/Icons/IconDictionary.axaml");
            var icons = new ResourceInclude(source) { Source = source };
            Assert.IsTrue(icons.TryGetResource(key, null, out object? first));
            Assert.IsTrue(icons.TryGetResource(key, null, out object? second));
            Assert.IsInstanceOfType<Viewbox>(first);
            Assert.AreNotSame(first, second);
        });
    }
}
