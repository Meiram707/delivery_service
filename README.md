# Служба доставки (Lab14Delivery)

Консольное приложение для учёта посылок: оформление четырёх видов посылок (стандарт, экспресс, хрупкая, международная), передача курьерам с выбором стратегии, уведомления клиентам, LINQ-отчёты, импорт и экспорт файлов, журнал ошибок.

Автор: Ержанов Мейрам, группа 25-16. Мини-проект по дисциплине «ООП на языке C#», 2026. Итоговая версия (ЛР14).

## Запуск

Требуется [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0). Все команды выполняются в корне проекта (там, где лежит `Lab14Delivery.csproj`).

| Команда | Что делает |
| --- | --- |
| `dotnet run` | интерактивное меню; `help` — список команд, `exit` — сохранить и выйти |
| `dotnet run -- data/demo14.txt` | сценарий демонстрации (около 3 минут) |
| `dotnet run -- --test` | самопроверка (48 тестов), код выхода 1 при любой ошибке |
| `dotnet run -- --map` | диаграмма классов (Mermaid) и автоматические замечания |
| `dotnet run -- --linq` / `--errors` | учебные эксперименты ЛР12 и ЛР13 |

Перед запуском сценария `demo14.txt` удалите `data/shipments.db.csv` и папки `logs`, `reports` (если они есть), иначе числа в выводе будут другими: программа сохраняет посылки между запусками.

Сборка проверяется автоматически на каждый push (GitHub Actions, `.github/workflows/build.yml`): `dotnet build`, затем `dotnet run --no-build -- --test`.

## Команды меню

| Команда | Что делает | Пример |
| --- | --- | --- |
| `list [город]` | список посылок | `list Алматы` |
| `find <номер>` | найти посылку | `find TRK-0001` |
| `add <вид> <кому> <город> <кг> <км> [ценность] [страна]` | оформить посылку (виды: Стандарт, Экспресс, Хрупкая, Междунар.) | `add Хрупкая Динара Павлодар 1.5 400 40000` |
| `send <номер> <курьер\|auto>` | передать курьеру; `auto` — по выбранной стратегии | `send TRK-0001 auto` |
| `deliver <номер>` / `cancel <номер>` | отметить доставку / отменить оформленную | `deliver TRK-0001` |
| `couriers` | курьеры и их загрузка | `couriers` |
| `sort <cost\|days\|weight> [desc]` | сортировка | `sort cost desc` |
| `strategy [first\|least\|free]` | стратегия выбора курьера | `strategy least` |
| `history <номер>` / `channels` | события посылки / счётчики уведомлений | `history TRK-0001` |
| `report <city\|status\|couriers\|top [n]>` | LINQ-отчёты | `report city` |
| `page <номер> [размер]` | посылки постранично | `page 2 4` |
| `filter <условие=значение> …` | поиск: `city`, `status`, `kg=от..до`, `days=от..до` | `filter city=Алматы kg=1..9.5` |
| `import <файл> [--strict]` | импорт из CSV или JSON (по расширению); со `--strict` при любой ошибке не добавляется ничего | `import data/import13.csv` |
| `export <city\|status\|json> <файл>` | экспорт отчёта или посылок | `export city reports/city.csv` |
| `crash` / `log [n]` | проверка журнала ошибок / последние записи | `log 2` |

## Устройство

Слои: зависимости идут сверху вниз, ядро (`Domain`) не зависит ни от чего.

```
UI (меню, команды) ─► Services (DeliveryService: правила и события)
                          │  ▲ события Dispatched / Delivered / Cancelled / LoadWarning
                          │  └── Notifications (NotificationCenter, ShipmentHistory)
                          ▼
                       Domain (Shipment и 4 вида, Courier, статусы, интерфейсы)

Storage (IRepository<T>, IShipmentStore: CSV / JSON)   Reports (LINQ)   Errors (исключения, журнал)
```

| Папка | Что в ней |
| --- | --- |
| Domain | посылки (`Shipment` и четыре вида), курьер, статусы, интерфейсы `IEntity`, `IPayable`, `IInsurable` |
| Services | `DeliveryService` (правила и события), стратегии выбора курьера |
| Notifications | `NotificationCenter` и `ShipmentHistory` (наблюдатели), каналы SMS и e-mail, `IClock` |
| Storage | `IRepository<T>` и репозиторий в памяти, хранилища CSV и JSON, импорт CSV, `SafeFile` |
| Reports | LINQ-отчёты, обобщённые методы (`Page`, `CountByKey`, `ChunkBy`), `Range<T>` |
| Errors | иерархия `DeliveryException`, `IErrorLog` и журнал ошибок |
| UI | меню и команды |
| Tools, Tests | карта проекта (отражение), самопроверка, эксперименты |
| data, docs | сценарий демонстрации и тестовые данные, диаграмма классов |

### Применённые приёмы

| Приём | Где | Зачем |
| --- | --- | --- |
| Стратегия | `ICourierSelector`: `FirstFitSelector`, `LeastLoadedSelector`, `DelegateSelector` | менять алгоритм выбора курьера командой `strategy` без правок сервиса |
| Наблюдатель (события) | события `DeliveryService`; подписчики `NotificationCenter`, `ShipmentHistory` | сервис не знает, кто его слушает |
| Репозиторий и Generics | `IRepository<T> where T : IEntity`, `InMemoryRepository<T>` | один код хранения для посылок и курьеров |
| Внедрение зависимостей | `IClock`, `INotificationChannel`, `IShipmentStore`, `IErrorLog` передаются в конструкторы | подмена в тестах, замена хранилища без правок остального кода |
| Полиморфизм вместо проверки типа | `OptionalDeclaredValue`, `OptionalCountry` (R1) | хранилища не используют `is` и `switch` по виду посылки |
| Безопасная запись | `SafeFile`: временный файл и `File.Move` | сбой записи не портит старый файл |
| Отражение | `Tools/ProjectMap.cs` | диаграмма строится по скомпилированному коду и не устаревает |
| Самопроверка и CI | `Tests/`, `--test`, GitHub Actions | рефакторинг под защитой тестов |

## Диаграмма классов

Построена программой по скомпилированной сборке (`dotnet run -- --map`), файл `docs/classes.mmd`.

```mermaid
classDiagram
    class CityStats
    <<record>> CityStats
    class CollectionExtensions
    <<static>> CollectionExtensions
    class ConsoleMenu
    ConsoleMenu --> "1" IErrorLog : Log
    class Courier
    IEntity <|.. Courier
    class CourierLoad
    <<record>> CourierLoad
    CourierLoad --> "1" Courier : Courier
    class CourierLoadEventArgs
    EventArgs <|-- CourierLoadEventArgs
    CourierLoadEventArgs --> "1" Courier : Courier
    class CourierOverloadedException
    DeliveryException <|-- CourierOverloadedException
    class CourierWork
    <<record>> CourierWork
    CourierWork --> "1" Courier : Courier
    class CsvShipmentStore
    IShipmentStore <|.. CsvShipmentStore
    class DataFormatException
    DeliveryException <|-- DataFormatException
    class DelegateSelector
    ICourierSelector <|.. DelegateSelector
    class DeliveryCommands
    <<static>> DeliveryCommands
    class DeliveryEventArgs
    EventArgs <|-- DeliveryEventArgs
    DeliveryEventArgs --> "1" Shipment : Shipment
    DeliveryEventArgs --> "1" Courier : Courier
    class DeliveryException
    Exception <|-- DeliveryException
    class DeliveryService
    DeliveryService --> "1" ICourierSelector : Selector
    DeliveryService --> "*" Shipment : Shipments
    DeliveryService --> "*" Courier : Couriers
    class DemoData
    <<static>> DemoData
    class EmailChannel
    INotificationChannel <|.. EmailChannel
    class EntityNotFoundException
    DeliveryException <|-- EntityNotFoundException
    class ErrorLog
    IErrorLog <|.. ErrorLog
    class ExpressShipment
    Shipment <|-- ExpressShipment
    class ExtraService
    <<record>> ExtraService
    class FileCommands
    <<static>> FileCommands
    class FirstFitSelector
    ICourierSelector <|.. FirstFitSelector
    class FragileShipment
    StandardShipment <|-- FragileShipment
    IInsurable <|.. FragileShipment
    class IClock
    <<interface>> IClock
    class ICourierSelector
    <<interface>> ICourierSelector
    class IEntity
    <<interface>> IEntity
    class IErrorLog
    <<interface>> IErrorLog
    class IInsurable
    <<interface>> IInsurable
    class ImportResult
    <<record>> ImportResult
    ImportResult --> "*" Shipment : Imported
    ImportResult --> "*" DataFormatException : Errors
    class InMemoryRepository~T~
    IRepository~T~ <|.. InMemoryRepository~T~
    class INotificationChannel
    <<interface>> INotificationChannel
    class InternationalShipment
    Shipment <|-- InternationalShipment
    IInsurable <|.. InternationalShipment
    class InvalidOrderLineException
    DeliveryException <|-- InvalidOrderLineException
    class IPayable
    <<interface>> IPayable
    class IRepository~T~
    <<interface>> IRepository~T~
    class IShipmentStore
    <<interface>> IShipmentStore
    class JsonShipmentStore
    IShipmentStore <|.. JsonShipmentStore
    class LeastLoadedSelector
    ICourierSelector <|.. LeastLoadedSelector
    class LoadResult~T~
    <<record>> LoadResult~T~
    class MenuCommand
    <<record>> MenuCommand
    class NoCourierAvailableException
    DeliveryException <|-- NoCourierAvailableException
    class NotFoundException
    DeliveryException <|-- NotFoundException
    class Notification
    <<record>> Notification
    class NotificationCenter
    class Parsers
    <<static>> Parsers
    class Range~T~
    class RecipientStats
    <<record>> RecipientStats
    class ReportCommands
    <<static>> ReportCommands
    class ReverseComparer~T~
    class SafeFile
    <<static>> SafeFile
    class Shipment
    <<abstract>> Shipment
    IPayable <|.. Shipment
    IEntity <|.. Shipment
    Shipment --> "1" ShipmentStatus : Status
    class ShipmentCsv
    <<static>> ShipmentCsv
    class ShipmentDto
    <<record>> ShipmentDto
    class ShipmentHistory
    class ShipmentImportDto
    <<record>> ShipmentImportDto
    class ShipmentJson
    <<static>> ShipmentJson
    class ShipmentReports
    <<static>> ShipmentReports
    class ShipmentSorting
    <<static>> ShipmentSorting
    class ShipmentStatus
    <<enumeration>> ShipmentStatus
    class SmsChannel
    INotificationChannel <|.. SmsChannel
    class StandardShipment
    Shipment <|-- StandardShipment
    class StatusChangedEventArgs
    EventArgs <|-- StatusChangedEventArgs
    StatusChangedEventArgs --> "1" ShipmentStatus : OldStatus
    StatusChangedEventArgs --> "1" ShipmentStatus : NewStatus
    class SystemClock
    IClock <|.. SystemClock
    class ValidationException
    DeliveryException <|-- ValidationException
%% публичный set: DeliveryService.Selector — правило изменения обходится
```

Замечание `--map` о публичном `set` у `DeliveryService.Selector` оставлено намеренно: стратегия выбора курьера меняется на лету командой `strategy`; внутри сеттер отклоняет `null`.

## Что из курса где

| Тема | Где в проекте |
| --- | --- |
| Классы, объекты, конструкторы с проверкой | `Domain/Shipment.cs`, `Domain/Courier.cs` |
| Инкапсуляция, статические члены | `private set` у `Shipment`, `IReadOnlyList` у `DeliveryService`, `Shipment.MaxWeightKg` |
| Наследование, override, base | `Domain/FragileShipment.cs` (`base.CalculateCost()`) |
| Полиморфизм, абстрактные классы | `Shipment.CalculateCost()`, `TypeName`, `OptionalDeclaredValue` |
| Интерфейсы, делегаты, события | `INotificationChannel`, `ICourierSelector`, `DelegateSelector`, события `DeliveryService` |
| Коллекции, Generics, LINQ | `Storage/InMemoryRepository.cs`, `Reports/*` |
| Исключения | `Errors/*`, лестница `catch` в `UI/ConsoleMenu.cs` |
| Файлы | `Storage/SafeFile.cs`, `Storage/ShipmentCsv.cs` (`TextReader`, `using`) |
| Отражение и рефакторинг | `Tools/ProjectMap.cs`, рефакторинги R1–R5 (см. отчёт ЛР14) |

Подробная таблица «тема → приём → файл и тип» — в отчёте ЛР14, шаг 6.

