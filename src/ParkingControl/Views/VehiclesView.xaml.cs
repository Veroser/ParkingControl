using System.Windows;
using System.Windows.Controls;
using ParkingControl.Models;
using ParkingControl.Services;

namespace ParkingControl.Views;

public partial class VehiclesView : UserControl
{
    private readonly ParkingService _service = new();

    public VehiclesView()
    {
        InitializeComponent();
        LoadClients();
        Load();
    }

    private void LoadClients()
    {
        try
        {
            ClientCombo.ItemsSource = _service.SearchClients(null);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Ошибка");
        }
    }

    private void Load()
    {
        try
        {
            var list = _service.SearchVehicles(SearchBox.Text);
            Grid.ItemsSource = list;
            EmptyMessage.Visibility = list.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Ошибка");
        }
    }

    private void Search_Click(object sender, RoutedEventArgs e) => Load();

    private void Grid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (Grid.SelectedItem is Vehicle vehicle)
        {
            ClientCombo.SelectedValue = vehicle.ClientId;
            PlateBox.Text = vehicle.PlateNumber;
            ModelBox.Text = vehicle.Model;
        }
    }

    private void Add_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (ClientCombo.SelectedValue is not int clientId)
                throw new InvalidOperationException("Выберите клиента.");
            var vehicle = new Vehicle
            {
                ClientId = clientId,
                PlateNumber = PlateBox.Text,
                Model = ModelBox.Text
            };
            _service.SaveVehicle(vehicle);
            Load();
            ClearFields();
            MessageBox.Show("Автомобиль добавлен.", "Успех");
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Ошибка");
        }
    }

    private void Update_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (Grid.SelectedItem is not Vehicle vehicle)
                throw new InvalidOperationException("Выберите автомобиль.");
            if (ClientCombo.SelectedValue is not int clientId)
                throw new InvalidOperationException("Выберите клиента.");
            vehicle.ClientId = clientId;
            vehicle.PlateNumber = PlateBox.Text;
            vehicle.Model = ModelBox.Text;
            _service.SaveVehicle(vehicle);
            Load();
            MessageBox.Show("Автомобиль обновлён.", "Успех");
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Ошибка");
        }
    }

    private void Delete_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (Grid.SelectedItem is not Vehicle vehicle)
                throw new InvalidOperationException("Выберите автомобиль.");
            var confirm = MessageBox.Show(
                $"Удалить автомобиль {vehicle.PlateNumber}?",
                "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (confirm != MessageBoxResult.Yes)
                return;
            _service.DeleteVehicle(vehicle.VehicleId);
            Load();
            ClearFields();
            MessageBox.Show("Автомобиль удалён.", "Успех");
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Ошибка");
        }
    }

    private void Clear_Click(object sender, RoutedEventArgs e) => ClearFields();

    private void ClearFields()
    {
        Grid.SelectedItem = null;
        ClientCombo.SelectedIndex = -1;
        PlateBox.Clear();
        ModelBox.Clear();
    }
}
