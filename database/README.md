# Развёртывание базы данных

## Параметры

| Параметр | Значение |
| --- | --- |
| Название базы | `ParkingControlDb` |
| SQL Server | Microsoft SQL Server 2025 Standard Developer Edition 17.0.1000.7 |
| Аутентификация | Windows Authentication (`Trusted_Connection=True`) |
| Инструмент выполнения скриптов | SQL Server Management Studio или `sqlcmd` |
| Кодировка скриптов | UTF-8 |

## Порядок выполнения

1. Подключитесь к локальному экземпляру SQL Server с правами создания баз данных.
2. Выполните `database/schema.sql`. Скрипт создаёт базу `ParkingControlDb`, таблицы, ключи, проверки и фильтрованные уникальные индексы.
3. Выполните `database/seed.sql`. Скрипт наполняет справочники и добавляет тестовые сессии.
4. Проверьте результат запросами:

```sql
USE ParkingControlDb;
SELECT COUNT(*) AS Zones   FROM dbo.ParkingZones;
SELECT COUNT(*) AS Spaces  FROM dbo.ParkingSpaces;
SELECT COUNT(*) AS Tariffs FROM dbo.Tariffs;
SELECT COUNT(*) AS Clients FROM dbo.Clients;
SELECT COUNT(*) AS Cars    FROM dbo.Vehicles;
SELECT COUNT(*) AS Sessions FROM dbo.ParkingSessions;
SELECT COUNT(*) AS Payments FROM dbo.Payments;
```

Ожидаемые значения: 3 зоны, 9 мест, 3 тарифа, 3 клиента, 4 автомобиля,
3 сессии и 1 платёж.

5. Настройте приложение по основному [README](../README.md).

Пример выполнения через `sqlcmd`:

```powershell
sqlcmd -S localhost -E -f 65001 -i database/schema.sql
sqlcmd -S localhost -E -f 65001 -i database/seed.sql
```

## Повторный запуск

`database/schema.sql` удаляет таблицы `Payments`, `ParkingSessions`, `Vehicles`,
`Clients`, `ParkingSpaces`, `ParkingZones` и `Tariffs`, если они уже существуют,
и создаёт их заново. Все ранее внесённые данные при этом удаляются. Скрипт предназначен
для чистой пересборки учебной базы; перед повторным запуском сохраните нужные
записи. `database/seed.sql` добавляет тестовые данные и рассчитан на выполнение
сразу после `schema.sql`.

## Тестовые данные

| Набор | Назначение |
| --- | --- |
| Зоны A, B, C | Проверка привязки мест к зонам и группировки отчёта |
| 9 мест | Проверка свободных и занятых мест, открытие сессии |
| Тарифы «Стандарт», «Ночь», «VIP» | Проверка выбора тарифа и расчёта стоимости |
| 3 клиента и 4 автомобиля | Проверка CRUD, поиска, JOIN и запрета удаления связанных записей |
| 3 сессии | Одна закрытая и две активные для поиска, фильтра и отчёта |
| 1 платёж | Начисление 450,00 по закрытой сессии для отчёта по платежам |

Тестовые данные покрывают положительные и отрицательные сценарии из
[testing.md](../docs/testing.md): повторный телефон, повторный госномер,
занятое место, вторую активную сессию автомобиля и откат транзакции.

## Настройка подключения

Приложение читает строку подключения `ParkingDb` из файла
`src/ParkingControl/appsettings.json`. При сборке файл копируется в каталог
приложения. Пример без секретов находится в
`src/ParkingControl/appsettings.example.json`.

Для другого экземпляра SQL Server измените значение `Server` в
`appsettings.json`, например на `Server=.\SQLEXPRESS`. Пароль в файл не
записывается: используется Windows Authentication. Учётная запись Windows
должна иметь доступ к базе `ParkingControlDb`; для развёртывания достаточно
прав `db_owner` на учебной базе.
