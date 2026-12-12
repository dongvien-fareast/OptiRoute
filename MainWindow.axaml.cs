using System.Collections.ObjectModel;
using Avalonia.Controls;
using Avalonia.Interactivity;

namespace OptiRoute;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        SearchPanel.AttachMapView(MyMapView);
    }

}