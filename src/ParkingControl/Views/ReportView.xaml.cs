using System.Windows;
using System.Windows.Controls;
using ParkingControl.Services;

namespace ParkingControl.Views;

public partial class ReportView : UserControl
{
    private readonly ParkingService _service = new();

    public ReportView()
    {
        InitializeComponent();
        FromDate.SelectedDate = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        ToDate.SelectedDate = DateTime.Today;
        Load();
    }

    private void Load()
    {
        try
        {
            if (FromDate.SelectedDate is not DateTime from)
                throw new InvalidOperationException("Укажите начало периода.");
            if (ToDate.SelectedDate is not DateTime to)
                throw new InvalidOperationException("Укажите окончание периода.");
            var list = _service.GetReport(from, to);
            Grid.ItemsSource = list;
            EmptyMessage.Visibility = list.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Ошибка");
        }
    }

    private void Build_Click(object sender, RoutedEventArgs e) => Load();
}
