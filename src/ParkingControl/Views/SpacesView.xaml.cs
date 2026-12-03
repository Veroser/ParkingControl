using System.Windows;
using System.Windows.Controls;
using ParkingControl.Services;

namespace ParkingControl.Views;

public partial class SpacesView : UserControl
{
    private readonly ParkingService _service = new();

    public SpacesView()
    {
        InitializeComponent();
        Load();
    }

    private void Load()
    {
        try
        {
            var list = _service.GetFreeSpaces();
            Grid.ItemsSource = list;
            EmptyMessage.Visibility = list.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Ошибка");
        }
    }

    private void Refresh_Click(object sender, RoutedEventArgs e) => Load();
}
