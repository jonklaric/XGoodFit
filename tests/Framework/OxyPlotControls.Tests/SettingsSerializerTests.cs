using System.Xml.Linq;
using Avalonia.Media;
using Wpf = OxyPlot.Wpf;

namespace OxyPlotControls.Tests;

/// <summary>
/// The bar series editor's own settings XML keeps WPF's text forms. OxyPlot.Wpf.Tests checks the plot settings
/// that OxyPlotSettingsSerializer passes on.
/// </summary>
[TestClass]
public sealed class SettingsSerializerTests
{
    [TestMethod]
    public void BarSeriesSettings_UseWpfsTextForms_AndReadBack()
    {
        HeadlessSession.Run(() =>
        {
            var bars = new Wpf.BarSeries
            {
                Title = "Peaks",
                FillColor = Color.FromRgb(0x12, 0x34, 0x56),
                StrokeColor = Colors.Black,
                Foreground = new SolidColorBrush(Color.FromRgb(0xAA, 0xBB, 0xCC)),
                FontFamily = new FontFamily("Arial"),
                FontWeight = FontWeight.Bold,
                Padding = new Avalonia.Thickness(1, 2, 3, 4),
            };

            XElement xml = BarSeriesControl.BarSeriesPropertiesToXElement(bars);
            XElement label = xml.Element("Labeling")!;
            Assert.AreEqual("#FFAABBCC", (string?)label.Attribute("TextColor"), "WPF's brush text");
            Assert.AreEqual("Arial", (string?)label.Attribute("Font"), "WPF's font family text");
            Assert.AreEqual("Bold", (string?)label.Attribute("FontWeight"));
            Assert.AreEqual("1,2,3,4", (string?)label.Attribute("Padding"), "WPF's thickness text");
            XElement display = xml.Element("Display")!;
            Assert.AreEqual("#FF123456", (string?)display.Attribute("Fill"), "WPF's colour text");

            var restored = new Wpf.BarSeries();
            BarSeriesControl.XElementToBarSeriesProperties(restored, xml);
            Assert.AreEqual(bars.FillColor, restored.FillColor);
            Assert.AreEqual(FontWeight.Bold, restored.FontWeight);
            Assert.AreEqual(new Avalonia.Thickness(1, 2, 3, 4), restored.Padding);
            Assert.AreEqual(Color.FromRgb(0xAA, 0xBB, 0xCC), ((ISolidColorBrush)restored.Foreground!).Color);

            // As upstream's: the font is read into the OxyPlot series, not the series' FontFamily, which
            // is what's written; so the rest reads back as written, the font doesn't.
            Assert.AreEqual("Arial", restored.InternalSeries.Font);
            XElement again = BarSeriesControl.BarSeriesPropertiesToXElement(restored);
            again.Element("Labeling")!.SetAttributeValue("Font", "Arial");
            Assert.AreEqual(xml.ToString(), again.ToString());
        });
    }
}
