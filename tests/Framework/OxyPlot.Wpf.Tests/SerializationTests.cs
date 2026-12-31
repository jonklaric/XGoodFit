using System.Xml.Linq;
using Avalonia.Media;
using OxyPlot.Wpf.Serialization;

namespace OxyPlot.Wpf.Tests;

/// <summary>
/// The plot settings saved in .bestfit files: the port writes WPF's text forms (type names, colours,
/// font weights, thicknesses, visibilities), so files stay readable by both apps, and reading then
/// writing settings gives the same XML.
/// </summary>
[TestClass]
public sealed class SerializationTests
{
    private static XElement Serialize(Plot plot) => PlotSerializer.ToXElement(plot);

    [TestMethod]
    public void FromXElement_ReadsWpfColourAndBrushForms()
    {
        HeadlessSession.Run(() =>
        {
            var plot = new Plot();
            var xml = Serialize(plot);
            var chart = xml.Element("General")!.Element("Chart")!;
            chart.SetAttributeValue("Background", "#FF102030");
            chart.SetAttributeValue("Padding", "4,5,6,7");
            xml.Element("General")!.Element("Title")!.SetAttributeValue("TitleColor", "Red");
            xml.Element("General")!.Element("Title")!.SetAttributeValue("TitleFontWeight", "Black");

            PlotSerializer.FromXElement(plot, xml);
            Assert.AreEqual(Color.FromRgb(0x10, 0x20, 0x30), ((ISolidColorBrush)plot.Background!).Color);
            Assert.AreEqual(new Avalonia.Thickness(4, 5, 6, 7), plot.Padding);
            Assert.AreEqual(Colors.Red, plot.TitleColor);
            Assert.AreEqual(FontWeight.Black, plot.TitleFontWeight);
        });
    }

    [TestMethod]
    public void FromXElement_ReadsTheOlderAttributeNames()
    {
        HeadlessSession.Run(() =>
        {
            var xml = XElement.Parse(
                """
                <OxyplotProperties>
                  <General>
                    <Title Title="Older" Color="#FF112233" Size="20" Weight="SemiBold" Padding="9" />
                    <Plot BorderColor="#FF445566" BorderThickness="2" />
                  </General>
                  <Legend>
                    <Area LegendVisible="false" BackgroundColor="#80FFFFFF" BorderThickness="3" />
                    <Position Placement="Outside" Position="BottomCenter" Orientation="Horizontal" />
                    <Items Color="#FF0000FF" SymbolLength="20" ItemAlignment="Right" />
                  </Legend>
                </OxyplotProperties>
                """);

            var plot = new Plot();
            PlotSerializer.FromXElement(plot, xml);

            Assert.AreEqual("Older", plot.Title);
            Assert.AreEqual(Color.FromRgb(0x11, 0x22, 0x33), plot.TitleColor);
            Assert.AreEqual(20, plot.TitleFontSize);
            Assert.AreEqual(FontWeight.SemiBold, plot.TitleFontWeight);
            Assert.AreEqual(9, plot.TitlePadding);
            Assert.AreEqual(Color.FromRgb(0x44, 0x55, 0x66), plot.PlotAreaBorderColor);
            Assert.AreEqual(new Avalonia.Thickness(2), plot.PlotAreaBorderThickness);
            Assert.IsFalse(plot.IsLegendVisible);
            Assert.AreEqual(Color.FromArgb(0x80, 0xFF, 0xFF, 0xFF), plot.LegendBackground);
            Assert.AreEqual(3, plot.LegendBorderThickness);
            Assert.AreEqual(OxyPlot.Legends.LegendPlacement.Outside, plot.LegendPlacement);
            Assert.AreEqual(OxyPlot.Legends.LegendPosition.BottomCenter, plot.LegendPosition);
            Assert.AreEqual(OxyPlot.Legends.LegendOrientation.Horizontal, plot.LegendOrientation);
            Assert.AreEqual(Colors.Blue, plot.LegendTextColor);
            Assert.AreEqual(20, plot.LegendSymbolLength);
            Assert.AreEqual(Avalonia.Layout.HorizontalAlignment.Right, plot.LegendItemAlignment);
        });
    }

    /// <summary>
    /// The plot settings the WPF fork wrote for the tests' plots (Fixtures/README.md says how they were
    /// made). The port must write exactly the same XML, and read it back unchanged.
    /// </summary>
    [TestMethod]
    [DataRow("FrequencyPlot")]
    [DataRow("EveryElement")]
    public void ToXElement_MatchesTheXmlTheWpfForkWrote(string name)
    {
        HeadlessSession.Run(() =>
        {
            var path = Path.Combine(AppContext.BaseDirectory, "Fixtures", name + ".wpf.xml");
            var wpf = File.ReadAllText(path).ReplaceLineEndings("\n").TrimEnd();
            var plot = name == "FrequencyPlot" ? TestPlots.FrequencyPlot() : TestPlots.EveryElement();

            var port = Serialize(plot).ToString().ReplaceLineEndings("\n");
            Assert.AreEqual(wpf, port, "the port writes the WPF fork's XML");

            var restored = new Plot();
            PlotSerializer.FromXElement(restored, XElement.Parse(wpf));
            Assert.AreEqual(wpf, Serialize(restored).ToString().ReplaceLineEndings("\n"), "and reads it back unchanged");
        });
    }
}
