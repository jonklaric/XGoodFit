using Avalonia.Controls;

namespace ThemeGallery;

public partial class GenericPropertyEditorsPage : UserControl
{
    public GenericPropertyEditorsPage()
    {
        InitializeComponent();
        DataContext = GenericControlsSample.Instance;
    }
}
