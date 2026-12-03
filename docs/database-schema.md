# Модель данных системы ParkingControl

## ER-диаграмма

![ER-диаграмма ParkingControl](database-schema.svg)

Диаграмма показывает семь связанных таблиц, первичные и внешние ключи,
уникальные ограничения и проверки. Исходный файл: `docs/database-schema.svg`.

## Таблицы и поля

| Таблица | Назначение | Основные поля и типы | PK | FK |
| --- | --- | --- | --- | --- |
| `ParkingZones` | Зоны парковки | `ZoneId INT`, `Name NVARCHAR(50)`, `Capacity INT`, `Description NVARCHAR(200)` | `ZoneId` | — |
| `ParkingSpaces` | Парковочные места | `SpaceId INT`, `ZoneId INT`, `SpaceNumber NVARCHAR(20)`, `IsActive BIT` | `SpaceId` | `ZoneId → ParkingZones` |
| `Tariffs` | Тарифы | `TariffId INT`, `Name NVARCHAR(50)`, `PricePerHour DECIMAL(10,2)` | `TariffId` | — |
| `Clients` | Клиенты | `ClientId INT`, `FullName NVARCHAR(100)`, `Phone NVARCHAR(20)`, `Email NVARCHAR(100)` | `ClientId` | — |
| `Vehicles` | Автомобили клиентов | `VehicleId INT`, `ClientId INT`, `PlateNumber NVARCHAR(15)`, `Model NVARCHAR(50)` | `VehicleId` | `ClientId → Clients` |
| `ParkingSessions` | Сессии стоянки | `SessionId INT`, `VehicleId INT`, `SpaceId INT`, `TariffId INT`, `EntryTime DATETIME2`, `ExitTime DATETIME2`, `TotalCost DECIMAL(10,2)` | `SessionId` | `VehicleId → Vehicles`, `SpaceId → ParkingSpaces`, `TariffId → Tariffs` |
| `Payments` | Начисленные платежи | `PaymentId INT`, `SessionId INT`, `Amount DECIMAL(10,2)`, `PaidAt DATETIME2` | `PaymentId` | `SessionId → ParkingSessions` |

## Ограничения целостности

| Таблица / поле | Ограничение | Причина |
| --- | --- | --- |
| `ParkingZones.Name` | `UNIQUE`, `NOT NULL` | Названия зон не повторяются |
| `ParkingZones.Capacity` | `CHECK (Capacity > 0)` | Вместимость зоны положительна |
| `ParkingSpaces.(ZoneId, SpaceNumber)` | `UNIQUE` | Номер места уникален внутри зоны |
| `ParkingSpaces.IsActive` | `NOT NULL`, по умолчанию `1` | Неактивные места не участвуют в выборе |
| `Tariffs.Name` | `UNIQUE`, `NOT NULL` | Названия тарифов не повторяются |
| `Tariffs.PricePerHour` | `CHECK (PricePerHour > 0)` | Стоимость часа положительна |
| `Clients.FullName`, `Clients.Phone` | `NOT NULL` | Обязательные данные клиента |
| `Clients.Phone` | `UNIQUE` | Защита от повторной регистрации телефона |
| `Vehicles.PlateNumber` | `UNIQUE`, `NOT NULL` | Один госномер принадлежит одному автомобилю |
| `Vehicles.ClientId` | `FOREIGN KEY` | Автомобиль всегда имеет владельца |
| `ParkingSessions.ExitTime` | `CHECK (ExitTime IS NULL OR ExitTime > EntryTime)` | Выезд не может быть раньше въезда |
| `ParkingSessions.TotalCost` | `CHECK (TotalCost IS NULL OR TotalCost >= 0)` | Стоимость неотрицательна |
| `ParkingSessions.SpaceId` | Фильтрованный `UNIQUE` при `ExitTime IS NULL` | На месте только одна активная сессия |
| `ParkingSessions.VehicleId` | Фильтрованный `UNIQUE` при `ExitTime IS NULL` | У автомобиля только одна активная сессия |
| `Payments.SessionId` | `UNIQUE`, `FOREIGN KEY` | По сессии фиксируется один платёж, платёж не существует без сессии |
| `Payments.Amount` | `CHECK (Amount >= 0)` | Начисленная сумма неотрицательна |

## Связи и удаление данных

- `Clients 1 — N Vehicles`: у клиента может быть несколько автомобилей.
- `Vehicles 1 — N ParkingSessions`: автомобиль может иметь много сессий за время работы.
- `ParkingZones 1 — N ParkingSpaces`: зона содержит несколько мест.
- `ParkingSpaces 1 — N ParkingSessions`: место используется в разных сессиях.
- `Tariffs 1 — N ParkingSessions`: тариф применяется к разным сессиям.
- `ParkingSessions 1 — 1 Payments`: при закрытии сессии создаётся одна запись о начисленном платеже.
- Отношений «многие ко многим» в предметной области нет, поэтому таблица связи не требуется.

Удаление клиента запрещено, если у него есть автомобили. Удаление автомобиля
запрещено, если по нему зарегистрированы сессии. Проверки выполняются в
`ClientRepository.HasVehicles` и `VehicleRepository.HasSessions` с понятными
сообщениями, а внешние ключи SQL Server дополнительно защищают ссылочную
целостность. Сессии и справочники зон, мест и тарифов в приложении не удаляются.

## Поддержка транзакционной операции

Открытие и закрытие сессии выполняются в `SessionRepository` в транзакции с
уровнем изоляции `Serializable`. Для проверок используется `WITH (UPDLOCK,
HOLDLOCK)`: это блокирует проверяемые строки до завершения транзакции и не
позволяет двум операторам одновременно занять одно место или открыть две
активные сессии для одного автомобиля. Фильтрованные уникальные индексы
`UX_Sessions_ActiveSpace` и `UX_Sessions_ActiveVehicle` служат дополнительной
защитой на уровне базы данных.

При открытии сессии в одной транзакции проверяются доступность места,
отсутствие активной сессии у места и у автомобиля, после чего выполняется
`INSERT`. При закрытии сессии читается активная запись с блокировкой,
рассчитывается стоимость по тарифу и времени стоянки, затем обновляются
`ExitTime` и `TotalCost` и создаётся запись в `Payments`. Любая ошибка
приводит к `ROLLBACK`.

Отчёт по занятости зон строится по активным сессиям и местам, а начисленные
платежи за период — по таблице `Payments`. Поэтому оплата и закрытие сессии
фиксируются согласованно в одной транзакции.

## Соответствие реализации

Имена таблиц, ключей и ограничений совпадают в `database/schema.sql`,
`docs/database-schema.svg` и этом описании. При изменении схемы все три файла
обновляются одновременно.
