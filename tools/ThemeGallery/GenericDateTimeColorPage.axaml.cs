using Avalonia.Controls;

namespace ThemeGallery;

public partial class GenericDateTimeColorPage : UserControl
{
    public GenericDateTimeColorPage()
    {
        InitializeComponent();
        DataContext = GenericControlsSample.Instance;
    }
}
