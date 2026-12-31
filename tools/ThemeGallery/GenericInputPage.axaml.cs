using Avalonia.Controls;

namespace ThemeGallery;

public partial class GenericInputPage : UserControl
{
    public GenericInputPage()
    {
        InitializeComponent();
        DataContext = GenericControlsSample.Instance;
    }
}
