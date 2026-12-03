using System.Windows;
using System.Windows.Controls;
using ParkingControl.Models;
using ParkingControl.Services;

namespace ParkingControl.Views;

public partial class ClientsView : UserControl
{
    private readonly ParkingService _service = new();

    public ClientsView()
    {
        InitializeComponent();
        Load();
    }

    private void Load()
    {
        try
        {
            var list = _service.SearchClients(SearchBox.Text);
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
        if (Grid.SelectedItem is Client client)
        {
            FullNameBox.Text = client.FullName;
            PhoneBox.Text = client.Phone;
            EmailBox.Text = client.Email;
        }
    }

    private void Add_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var client = new Client
            {
                FullName = FullNameBox.Text,
                Phone = PhoneBox.Text,
                Email = EmailBox.Text
            };
            _service.SaveClient(client);
            Load();
            ClearFields();
            MessageBox.Show("Клиент добавлен.", "Успех");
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
            if (Grid.SelectedItem is not Client client)
                throw new InvalidOperationException("Выберите клиента.");
            client.FullName = FullNameBox.Text;
            client.Phone = PhoneBox.Text;
            client.Email = EmailBox.Text;
            _service.SaveClient(client);
            Load();
            MessageBox.Show("Клиент обновлён.", "Успех");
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
            if (Grid.SelectedItem is not Client client)
                throw new InvalidOperationException("Выберите клиента.");
            var confirm = MessageBox.Show(
                $"Удалить клиента {client.FullName}?",
                "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (confirm != MessageBoxResult.Yes)
                return;
            _service.DeleteClient(client.ClientId);
            Load();
            ClearFields();
            MessageBox.Show("Клиент удалён.", "Успех");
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
        FullNameBox.Clear();
        PhoneBox.Clear();
        EmailBox.Clear();
    }
}
