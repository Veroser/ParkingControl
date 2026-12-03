# Исходный код приложения

В каталоге находится решение `ParkingControl.sln` и WPF-проект
`ParkingControl/ParkingControl.csproj` на платформе `net8.0-windows`.

## Структура

```text
src/
├── ParkingControl.sln
└── ParkingControl/
    ├── App.xaml
    ├── App.xaml.cs
    ├── ParkingControl.csproj
    ├── appsettings.json
    ├── appsettings.example.json
    ├── Data/
    │   ├── DbConnectionFactory.cs
    │   ├── ClientRepository.cs
    │   ├── VehicleRepository.cs
    │   ├── SpaceRepository.cs
    │   ├── TariffRepository.cs
    │   ├── SessionRepository.cs
    │   └── ReportRepository.cs
    ├── Models/
    │   ├── Client.cs
    │   ├── Vehicle.cs
    │   ├── ParkingZone.cs
    │   ├── ParkingSpace.cs
    │   ├── Tariff.cs
    │   ├── ParkingSession.cs
    │   └── ReportRow.cs
    ├── Services/
    │   ├── ParkingService.cs
    │   └── ValidationService.cs
    └── Views/
        ├── MainWindow.xaml
        ├── ClientsView.xaml
        ├── VehiclesView.xaml
        ├── SpacesView.xaml
        ├── SessionsView.xaml
        └── ReportView.xaml
```

## Разделение ответственности

- `Views` отвечают за интерфейс, обработку нажатий и сообщения пользователю.
- `Services` проверяют входные данные, реализуют бизнес-правила и вызывают репозитории.
- `Data` содержит ADO.NET-запросы, параметры SQL и транзакции открытия и закрытия сессии.
- `Models` описывают сущности предметной области и строку отчёта.

SQL-запросы не размещаются в обработчиках кнопок. Пользовательские значения
передаются через параметры `SqlParameter`. Подключения создаются через
`DbConnectionFactory` и освобождаются конструкцией `using`.

## Сборка и запуск

```powershell
dotnet restore src/ParkingControl.sln
dotnet build src/ParkingControl.sln -c Debug
dotnet run --project src/ParkingControl/ParkingControl.csproj
```

Перед первым запуском выполните `database/schema.sql` и `database/seed.sql` и
проверьте строку подключения в `appsettings.json`. Подробная инструкция
находится в основном [README](../README.md).
