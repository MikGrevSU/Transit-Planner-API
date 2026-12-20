# Transit Planner API

**Билет № 13 · Планирование поездок на общественном транспорте Алматы**

Прямой автобус иногда приходится ждать дольше, чем займёт вся поездка с пересадкой. Цель проекта — помочь пассажиру выбрать маршрут с самым ранним прибытием. Для поиска нужны две остановки и время. Сервис сравнивает прямые поездки и варианты с одной пересадкой, учитывает ожидание и показывает, как приехать раньше. Сайт, Swagger и сторонние приложения используют один REST API.

> Для проверки используется учебная сеть Алматы. Расписание вымышленное и не предназначено для реальных поездок.

[Чек-лист преподавателя](docs/CHECKLIST.md) · [Сценарий демонстрации](docs/DEMO_GUIDE.md) · [Архитектура](docs/ARCHITECTURE.md) · [План разработки](docs/ROADMAP.md)

## Быстрый запуск для проверяющего

**Для запуска проекта требуется .NET SDK 10. Одного .NET Runtime недостаточно.** Скрипт `demo.bat` собирает проект из исходного кода.

На **Windows 10/11** установите [**PostgreSQL 17 для Windows**](https://www.postgresql.org/download/windows/) с компонентами **PostgreSQL Server** и **Command Line Tools**. При первом запуске нужен доступ к NuGet. Docker, Node.js, Visual Studio и пароль от существующего сервера PostgreSQL для демо не требуются.

**1. Откройте Windows PowerShell и проверьте установленные SDK.**

```powershell
dotnet --list-sdks
```

Если в списке есть версия `10.0.x`, переходите к шагу 5. Если её нет или PowerShell не распознаёт команду `dotnet`, выполните шаги 2–4.

**2. Установите .NET SDK 10.**

```powershell
winget install Microsoft.DotNet.SDK.10
```

Если `winget` недоступен, [скачайте установщик .NET SDK 10 для Windows](https://dotnet.microsoft.com/download/dotnet/10.0) и запустите его.

**3. После установки закройте PowerShell и откройте его заново.**

**4. Повторите проверку.** В списке должна появиться версия `10.0.x`.

```powershell
dotnet --list-sdks
```

**5. Скачайте и запустите проект.** Выполните команды в PowerShell от обычного пользователя.

```powershell
git clone https://github.com/MikGrevSU/Transit-Planner-API.git
cd Transit-Planner-API
.\demo.bat
```

Без Git можно [скачать ZIP](https://github.com/MikGrevSU/Transit-Planner-API/archive/refs/heads/main.zip), распаковать его и запустить `demo.bat` из папки с `TransitPlanner.sln`. Если Windows блокирует скачанные сценарии, используйте клонирование через Git или ручной запуск ниже.

Дождитесь строки `Now listening on: http://localhost:5080` и откройте **[главную страницу](http://localhost:5080/)**. Оставьте окно терминала открытым. Для остановки нажмите **Ctrl+C**.

| Что открыть | Для чего |
|---|---|
| [Планирование](http://localhost:5080/) | Поиск поездки и ближайшие автобусы |
| [Маршруты](http://localhost:5080/routes.html) | Остановки по порядку и расписание |
| [Swagger UI](http://localhost:5080/swagger) · [OpenAPI JSON](http://localhost:5080/swagger/v1/swagger.json) | Проверка всех 25 HTTP-операций |
| [Разработчикам](http://localhost:5080/developers.html) | Примеры запросов и живой JSON-ответ |
| [Управление](http://localhost:5080/admin.html) | Создание, изменение и удаление записей в режиме `-Admin` |

**Что делает `demo.bat`.** Восстанавливает локальный инструмент `dotnet-ef` и пакеты, собирает решение, запускает отдельный экземпляр PostgreSQL на `127.0.0.1:55433`, применяет миграцию `InitialCreate` и заполняет пустую базу. Данные хранятся в `%LOCALAPPDATA%\TransitPlannerDemo`. Случайный пароль базы защищён средствами профиля Windows. Основная служба PostgreSQL и пользовательские базы не изменяются. Повторный запуск сохраняет изменения и пропускает заполнение непустой базы.

## Проверка за три минуты

### 1. Сравнить прямой автобус и пересадку

На главной выберите **Площадь Республики → Достык** из подсказок, введите **09:01** и нажмите **«Найти маршрут»**. Откройте «Подробнее» у первого варианта. Затем включите «Без пересадок» и повторите поиск.

| Вариант | Посадка | Прибытие | Ожидание | Движение | Всего |
|---|---|---|---:|---:|---:|
| № 32 → № 12 через Центральный стадион | 09:02 | **09:32** | 9 мин | 22 мин | **31 мин** |
| № 45 без пересадки | 09:30 | 09:38 | 29 мин | 8 мин | 37 мин |

Пересадка экономит шесть минут. Прямой автобус идёт быстрее, но ждать его приходится 29 минут.

![Сравнение вариантов и раскрытая пересадка](docs/screenshots/04-transfer.png)

### 2. Проверить REST API

Откройте [Swagger](http://localhost:5080/swagger), выберите **Journeys → GET /api/journeys/plan → Try it out**, укажите `fromStopId=5`, `toStopId=13`, `time=09:01` и нажмите **Execute**. Для GET ключ не нужен.

Те же проверки можно выполнить, открыв ссылки после запуска приложения.

| Запрос | Ожидаемый результат в исходной демобазе |
|---|---|
| [Остановки по названию «Абая»](http://localhost:5080/api/stops?search=Абая) | 200, остановка с id 12 |
| [Площадь Республики → Достык](http://localhost:5080/api/journeys/plan?fromStopId=5&toStopId=13&time=09:01) | 200, первый вариант рекомендован, 31 минута |
| [Орбита → Достык без пересадок](http://localhost:5080/api/journeys/plan?fromStopId=8&toStopId=13&time=09:00&allowTransfers=false) | 200, № 12, прибытие в 09:32 |
| [Орбита → Аэропорт](http://localhost:5080/api/journeys/plan?fromStopId=8&toStopId=15&time=09:00) | 200, пути нет, `journeys` пуст |
| [Одинаковые остановки](http://localhost:5080/api/journeys/plan?fromStopId=8&toStopId=8&time=09:00) | 400 с объяснением ошибки |
| [Неизвестная остановка](http://localhost:5080/api/stops/999999) | 404 |

### 3. Запустить модульные тесты

Откройте второе окно PowerShell в папке решения.

```powershell
.\test.bat
```

Эквивалентная команда с установленным SDK 10 — `dotnet test TransitPlanner.sln`. В проекте **39 тестовых случаев xUnit**. После восстановления пакетов они работают без БД, интернета и запущенного сайта. Часы и тестовые данные задаются в тестах.

### 4. Проверить CRUD с собственным ключом

По умолчанию в деморежиме запись закрыта. Для проверки изменений остановите обычный запуск и выполните

```powershell
.\demo.bat -Admin
```

1. Введите придуманный вами ключ из латинских букв и цифр длиной от 12 символов. Ввод скрыт. Ключ действует для этого запуска сервера.
2. В [Управлении](http://localhost:5080/admin.html) введите тот же ключ. В Swagger используйте **Authorize** без префикса Bearer.
3. В разделе «Остановки» добавьте «Проверка 13», найдите её по названию, измените и удалите. Координаты необязательны. Используйте только свою временную запись.
4. Для проверки HTTP-кодов выполните в Swagger POST `/api/stops` с телом `{"name":"Проверка 13"}`. Ожидается 201 и заголовок `Location`. Подставьте полученный `id` в GET, PUT и DELETE `/api/stops/{id}`. PUT принимает полную запись. После удаления ожидаются 204 и затем 404 при повторном GET.

Сервер проверяет `X-API-Key` при каждом изменении. `POST /api/admin/verify` проверяет ключ без записи в БД и возвращает 204. Панель хранит ключ в памяти страницы до выхода. Не помещайте ключ в URL, Git или публичный JavaScript.

## Если запуск не удался

| Симптом | Что проверить |
|---|---|
| `dotnet` не найден или `NETSDK1045` | Выполните `dotnet --list-sdks`. Нужна строка 10.0.x. После установки откройте новое окно PowerShell. |
| Не найден `initdb.exe` или `pg_ctl.exe` | Установите PostgreSQL 17 с Command Line Tools. Для нестандартного пути добавьте его `bin` в `PATH` текущего окна. |
| Занят порт 5080 | Запустите `.\demo.bat -Port 5081` и откройте [localhost:5081](http://localhost:5081/). В остальных ссылках тоже замените порт. |
| Не стартует демобаза | Проверьте порт 55433 и журнал `%LOCALAPPDATA%\TransitPlannerDemo\postgres.log`. Не удаляйте каталог с данными. |
| Ошибка восстановления пакетов | Проверьте интернет и доступ к NuGet. Из корня выполните `dotnet tool restore` и `dotnet restore`. |
| 401 при изменении | Запустите `.\demo.bat -Admin`. Проверьте ключ текущего запуска. |
| 409 при удалении остановки | Остановка используется на маршруте. Сначала удалите связанные позиции, если это ваши тестовые данные. |

## Возможности и устройство проекта

**Пассажир** выбирает остановки, меняет их местами, сравнивает варианты с учётом ожидания, раскрывает промежуточные остановки и смотрит расписание. **Администратор** управляет четырьмя связанными ресурсами. **Сторонний разработчик** может воспользоваться теми же данными и расчётами по HTTP.

- **C# и ASP.NET Core на .NET 10** дают типизированные модели времени, маршрутизацию, валидацию, внедрение зависимостей и асинхронный доступ к данным. Один процесс обслуживает сайт и API.
- **PostgreSQL, EF Core и Npgsql** обеспечивают реляционные связи, ограничения целостности, транзакции и повторяемое создание схемы миграциями.
- **HTML, CSS и JavaScript** загружаются из `wwwroot`. Клиент обращается к API через Fetch. Поиск и расчёты выполняет сервер.
- **xUnit** проверяет бизнес-логику на фиксированных данных. **Swagger UI** позволяет вручную проверять HTTP-контракт.

### Как проходит запрос

```text
Сайт / Swagger / сторонний клиент
           ↓ HTTP + JSON
Controllers → Services → Repositories → AppDbContext → PostgreSQL
                  ↓
          JourneyCalculator
```

В `TransitPlanner.API/Controllers` принимаются HTTP-запросы. Сервисы проверяют правила и возвращают DTO. Репозитории выполняют запросы EF Core. Зависимости передаются через конструкторы, `CancellationToken` проходит от контроллера до запросов БД. Общую обработку ошибок выполняет `ErrorMiddleware`. [Подробное описание архитектуры](docs/ARCHITECTURE.md).

### Данные

| Таблица | Основные поля | Связи и ограничения |
|---|---|---|
| `Stops` | Id, Name, Latitude, Longitude | Координаты необязательны. Используемую остановку удалить нельзя. |
| `TransportRoutes` | Id, Number, Name, Direction, IsActive | Номер и направление вместе уникальны. Обратный путь — отдельное направление. |
| `RouteStops` | Id, RouteId, StopId, StopOrder, MinutesFromStart | Внешние ключи на маршрут и остановку. Позиция уникальна внутри направления. |
| `Schedules` | Id, RouteId, DepartureTime | Внешний ключ на маршрут. Время отправления с первой остановки уникально внутри направления. |

У направления много позиций и отправлений. При его удалении связанные позиции и расписание удаляются каскадно. В исходном наборе 17 остановок, 5 номеров автобусов, 10 направлений, 52 позиции и 320 ежедневных отправлений.

### Алгоритм и ограничения

`JourneyCalculator` проверяет последовательность остановок и ближайший подходящий рейс. Время посадки равно времени выезда с первой остановки плюс `MinutesFromStart`. При пересадке на той же остановке требуется минимум три минуты. Они уже включены в ожидание.

Возвращаются варианты с прибытием в пределах следующих 24 часов. Приоритеты — более раннее прибытие, меньше пересадок, меньше ожидания. Расписание одинаково каждый день. Время Алматы задаётся постоянным смещением UTC+05:00. Поддерживается максимум одна пересадка. Пробки, GPS, переходы пешком и праздники не учитываются. [Алгоритм с примерами](docs/ALGORITHM.md).

### Справочник API

Для коллекций доступны GET и POST, для записей по id — GET, PUT и DELETE.

| Ресурс | Коллекция | Запись |
|---|---|---|
| Остановки | `/api/stops?search=Абая` | `/api/stops/{id}` |
| Направления | `/api/routes` | `/api/routes/{id}` |
| Позиции маршрута | `/api/routes/{routeId}/stops` | `/api/routes/{routeId}/stops/{id}` |
| Отправления | `/api/schedules?routeId=1` | `/api/schedules/{id}` |

Параметры `search` и `routeId` в таблице — необязательные фильтры GET. Идентификатор позиции маршрута отличается от `stopId` физической остановки.

| Публичный GET | Назначение |
|---|---|
| `/api/journeys/plan` | Обязательны разные `fromStopId` и `toStopId`. По умолчанию `allowTransfers=true`. |
| `/api/stops/{id}/departures` | Ближайшие отправления с остановки |
| `/api/stops/{id}/routes` | Направления через эту остановку |
| `/api/routes/{id}/schedule` | Ежедневное расписание с первой остановки |

Первые два метода принимают `time` в формате `HH:mm` на сегодня по Алматы и `limit` от 1 до 20. По умолчанию используются текущий момент и пять результатов. Дата и время поездки передаются в ISO 8601 со смещением, длительности — в минутах. `totalMinutes` включает ожидание, `isRecommended` отмечает лучший вариант. Формат ошибок — `application/problem+json`. При временной недоступности БД возвращается 503, при внутренней ошибке — 500.

Пример запроса из PowerShell при работающем сервере

```powershell
$api = 'http://localhost:5080/api'
$plan = Invoke-RestMethod "$api/journeys/plan?fromStopId=5&toStopId=13&time=09:01"
$plan.journeys | Select-Object isRecommended, arrivalTime, totalMinutes, transfers
```

Дополнительные примеры — [Python](examples/python_example.py), [JavaScript](examples/javascript_example.js) и [девять запросов для HTTP-клиента IDE](examples/requests.http).

<details>
<summary><strong>Ручной запуск со своей PostgreSQL и User Secrets</strong></summary>

Эта настройка нужна, если вы хотите использовать собственный экземпляр PostgreSQL вместо деморежима. Выполняйте команды в корне решения. На настроенной машине достаточно `start.bat` или `dotnet run --project TransitPlanner.API`. Не используйте чужую базу с тем же именем.

**1. Проверьте окружение и восстановите пакеты.**

```powershell
$env:Path = "$env:ProgramFiles\PostgreSQL\17\bin;$env:Path"
dotnet --version
psql --version
dotnet tool restore
dotnet restore TransitPlanner.sln
dotnet build TransitPlanner.sln --no-restore
```

**2. Создайте роль и базу на запущенном сервере.** Команды рассчитаны на отдельную новую базу. Если роль и база проекта уже существуют, пропустите этот шаг.

```powershell
createuser -h localhost -U postgres --login --pwprompt transit_app
createdb -h localhost -U postgres -O transit_app -E UTF8 transit_planner_db
```

**3. Введите пароль роли и ключ в скрытых полях PowerShell.** Команда записывает два параметра в профиль пользователя вне репозитория. User Secrets предназначены для разработки. Не перезаписывайте существующую конфигурацию, если она уже подходит.

```powershell
$env:ASPNETCORE_ENVIRONMENT = 'Development'
$OutputEncoding = [Text.UTF8Encoding]::new($false)
$dbPassword = Read-Host 'Пароль transit_app' -AsSecureString
$adminKey = Read-Host 'Ключ администратора' -AsSecureString
$cs = New-Object System.Data.Common.DbConnectionStringBuilder
$cs.set_ConnectionString('Host=localhost;Port=5432;Database=transit_planner_db;Username=transit_app')
$cs['Password'] = [PSCredential]::new('transit_app', $dbPassword).GetNetworkCredential().Password
@{
    'ConnectionStrings:DefaultConnection' = $cs.get_ConnectionString()
    'AdminApiKey' = [PSCredential]::new('admin', $adminKey).GetNetworkCredential().Password
} | ConvertTo-Json -Compress | dotnet user-secrets set --project TransitPlanner.API
```

Можно использовать переменные окружения `ConnectionStrings__DefaultConnection` и `AdminApiKey`. Для браузерных изменений с другого источника укажите доверенный origin в `Cors__TrustedOrigins__0`. Передавайте ключ вне локальной машины только через HTTPS.

**4. Примените схему, загрузите демоданные и запустите сайт.**

```powershell
dotnet ef database update --project TransitPlanner.API
dotnet ef migrations list --project TransitPlanner.API
dotnet run --project TransitPlanner.API -- --seed
dotnet run --project TransitPlanner.API
```

Команда `--seed` пропускает базу, если уже есть остановки или направления. Обычный запуск сервера не заполняет таблицы.

</details>

## Интерфейс и материалы защиты

[Главная страница](docs/screenshots/01-home.png) · [Каталог](docs/screenshots/05-routes.png) · [Расписание](docs/screenshots/06-schedule.png) · [Управление](docs/screenshots/07-admin.png) · [Разработчикам](docs/screenshots/09-developers.png) · [Телефон](docs/screenshots/10-mobile.png)

| Материал | Содержание |
|---|---|
| [Чек-лист](docs/CHECKLIST.md) | 31 подпункт с подтверждениями и способами проверки |
| [Сценарий демонстрации](docs/DEMO_GUIDE.md) | Показ за 3–4 минуты |
| [Примеры поездок](docs/DEMO_SCENARIOS.md) | 10 сценариев с конкретными остановками и временем |
| [Подготовка к вопросам](docs/DEFENSE_GUIDE.md) | 25 тем с привязкой к реализации |
| [Материалы презентации](docs/PRESENTATION_INFO.md) | План доклада и схемы архитектуры и БД |

## Участники

- **Гревцев Михаил** — проектирование БД, Backend, REST API, тестирование, пользовательский интерфейс.
- **Ермашов Дамир** — подготовка презентации, архитектурных схем и материалов защиты.
