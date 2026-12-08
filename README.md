# EventHub

![.NET 8](https://img.shields.io/badge/.NET-8-512BD4) ![ASP.NET Core MVC](https://img.shields.io/badge/ASP.NET_Core-MVC-512BD4) ![SQL Server LocalDB](https://img.shields.io/badge/SQL_Server-LocalDB-555555)

Курсова работа по **ASP.NET Advanced** в **SoftUni**.

EventHub събира на едно място публикуването на събития, записването на участници и отзивите. Посетителите намират събития по тема и град, организаторите управляват програмата и местата си, а администраторите преглеждат съдържанието преди публикуване.

[Стартиране](#инсталация-и-стартиране) · [Снимки](#снимки-от-приложението) · [Архитектура](#архитектура) · [Тестове](#автоматизирани-тестове) · [Документация](#допълнителна-документация)

## Функционалности

| Роля | Възможности |
|---|---|
| Гост | Начална страница, каталог, търсене, филтриране по град и категория, сортиране, странициране, детайли за публични събития, регистрация и вход. |
| Потребител | Резервация, отмяна и история на резервациите, любими събития, създаване, редактиране и изтриване на собствени отзиви, управление на профил и парола, двуфакторна защита. Възстановяването на парола по имейл изисква потвърден адрес и конфигуриран доставчик. |
| Организатор | Създаване, редактиране и отмяна на собствени събития, управление на капацитета и преглед на състоянието и заетите места. |
| Администратор | Табло със статистики, одобряване и отмяна на събития, преглед на потребители, добавяне и премахване на организаторска роля, модериране на отзиви, управление на категории и места. |

## Инсталация и стартиране

За локална работа под Windows са нужни Git, **.NET 8 SDK** и **SQL Server Express LocalDB** с инстанция MSSQLLocalDB. При работа през **Visual Studio 2022** изберете работния пакет „ASP.NET and web development“ и проверете дали LocalDB е инсталиран като компонент. Командите са за PowerShell, а пътищата са относителни към клонираното решение. [Git](https://git-scm.com/download/win) · [.NET 8](https://dotnet.microsoft.com/en-us/download/dotnet/8.0) · [Инсталиране на LocalDB](https://learn.microsoft.com/en-us/sql/database-engine/configure-windows/sql-server-express-localdb)

### Клониране и миграции

~~~powershell
git clone https://github.com/fysinka/EventHub.git
Set-Location EventHub
dotnet --list-sdks
sqllocaldb info MSSQLLocalDB
dotnet restore

# Изпълнете само ако dotnet-ef още не е инсталиран.
dotnet tool install --global dotnet-ef --version 8.0.23
dotnet ef --version

$project = '.\EventHub.Web\EventHub.Web.csproj'
$connection = 'Server=(localdb)\MSSQLLocalDB;Database=EventHubCourse;Integrated Security=true;TrustServerCertificate=true'
dotnet user-secrets set 'ConnectionStrings:DefaultConnection' $connection --project $project

dotnet build EventHub.sln -c Release
dotnet ef database update --project EventHub.Web --startup-project EventHub.Web --configuration Release --no-build --connection $connection
~~~

Ако използвате друга инстанция или име на база, заменете $connection. Миграциите създават схемата и началните категории и места. При първото стартиране приложението добавя ролите User, Organizer и Administrator. Чистото стартиране е проверено с EF Core CLI 8.0.23, пет приложени миграции и отделна LocalDB. Приложението стартира през HTTPS с локален администратор и изключени демонстрационни данни и Resend. Демонстрационният набор беше зареден при отделен старт след изрично активиране. [Проверка на чиста инсталация](docs/FINAL_REQUIREMENTS_AUDIT.md#чиста-инсталация)

### Локален администратор

В Development приложението създава администратор, когато са зададени и двете настройки. Изберете отделен имейл за този профил. Ако адресът вече принадлежи на обикновен потребител, създаването се отказва. Паролата се въвежда скрито и се записва в User Secrets извън хранилището.

~~~powershell
$project = '.\EventHub.Web\EventHub.Web.csproj'
dotnet user-secrets set 'AdminAccount:Email' 'admin@eventhub.example' --project $project
$adminPassword = Read-Host 'Парола за локалния администратор' -AsSecureString
@{
    'AdminAccount:Password' = [PSCredential]::new('EventHubAdmin', $adminPassword).GetNetworkCredential().Password
} | ConvertTo-Json -Compress | dotnet user-secrets set --project $project
$adminPassword.Dispose()
~~~

Паролата трябва да съдържа поне 8 символа, главна и малка латинска буква, цифра и специален символ.

### Стартиране

~~~powershell
dotnet dev-certs https --trust
dotnet run --project $project --launch-profile https
~~~

Отворете [https://localhost:7180](https://localhost:7180). Във Visual Studio отворете EventHub.sln, задайте EventHub.Web като стартов проект и изберете профила https. Влезте с локалния администратор и отворете „Администрация“. Приложението може да се стартира без Resend API ключ, тъй като изпращането е изключено по подразбиране.

### Демонстрационни данни

Демонстрационният набор включва **10 категории, 12 места в 7 града, 4 организатори, 12 потребители, 30 събития, 100 резервации, 25 отзива, 40 любими събития и 10 локални тематични корици**. Събитията включват предстоящи, чакащи одобрение, приключили и отменени записи.

Спрете приложението и изпълнете командите в папката на решението.

~~~powershell
$project = '.\EventHub.Web\EventHub.Web.csproj'
$demoPassword = Read-Host 'Парола за демонстрационните профили' -AsSecureString
@{
    'DemoData:Password' = [PSCredential]::new('EventHubDemo', $demoPassword).GetNetworkCredential().Password
} | ConvertTo-Json -Compress | dotnet user-secrets set --project $project
$demoPassword.Dispose()

dotnet user-secrets set 'DemoData:Enabled' 'true' --project $project
dotnet run --project $project --launch-profile https
~~~

Влезте като **demo.user01@eventhub.example** или **demo.organizer01@eventhub.example** с избраната при зареждането парола. DemoDataSeeder се изпълнява само в Development при изрично включване. Записът в DemoSeedRuns и транзакционното заключване предотвратяват повторно зареждане на същия набор в същата база. След първото зареждане можете да зададете DemoData:Enabled на false. [Демонстрационни профили и данни](docs/DEMO_DATA_REPORT.md)

## Снимки от приложението

Кадрите са от окончателния интерфейс с демонстрационни данни.

![Начална страница на EventHub с търсачка, категории и предстоящи събития](docs/design-screenshots/after/home-1440.png)

![Детайли за събитие с корица, информация и панел за резервация](docs/design-screenshots/after/event-1440.png)

![Административно табло с навигация, чакащи събития и статистика](docs/design-screenshots/after/dashboard-1440.png)

| Екран | Снимки |
|---|---|
| Публична част | [Каталог](docs/design-screenshots/after/catalog-1440.png) · [Начална страница на телефон](docs/design-screenshots/after/home-375.png) |
| Профил | [Вход](docs/readme-screenshots/login-1440.png) · [Моите резервации](docs/design-screenshots/after/reservations-1440.png) |
| Организатор | [Моите събития](docs/design-screenshots/after/organizer-1440.png) · [Създаване на събитие](docs/design-screenshots/after/create-1440.png) |
| Администрация | [Управление на потребители](docs/design-screenshots/after/users-1440.png) |
| Обработване на грешки | [Персонализирана страница за HTTP 404](docs/design-screenshots/after/missing-1440.png) |

Интерфейсът е адаптивен и локализиран на български. Публичният каталог акцентира върху търсенето и кориците на събитията. Организаторските и административните екрани показват статуси, компактни списъци и таблици. Формулярите имат видими етикети и съобщения при грешка, а навигацията поддържа клавиатурен фокус. Последният одит провери **23 изгледа в Chrome и Edge при 320, 375 и 1440 px**. [Визуална система](docs/DESIGN.md) · [Браузърна проверка](docs/FINAL_REQUIREMENTS_AUDIT.md#браузърни-проверки)

## Технологии

| Област | Реализация |
|---|---|
| Backend | .NET 8, C# 12 по подразбиране за net8.0, ASP.NET Core MVC, Razor Views и Razor Pages. |
| Frontend | HTML, CSS, JavaScript, Bootstrap 5.1.0, jQuery 3.6.0, jQuery Validation 1.19.5 и Unobtrusive Validation 4.0.0. |
| Database | Microsoft SQL Server / LocalDB. Проектите декларират EF Core SQL Server 8.0.13 в EventHub.Data и 8.0.23 в EventHub.Web. |
| Security и имейл | ASP.NET Core Identity, Identity UI 8.0.23, ASP.NET Core Data Protection и User Secrets. Resend REST API през типизиран HttpClient. |
| Testing | xUnit v3 3.2.2, VSTest адаптер 3.1.5, Microsoft.NET.Test.Sdk 17.14.1, ASP.NET Core MVC Testing 8.0.23 и Coverlet Collector 6.0.4. |

## Архитектура

MVC контролерите валидират заявките, извикват бизнес услуги и подават ViewModels към Razor изгледите. Услугите прилагат правилата за събития, резервации, отзиви и администрация. EF Core изпълнява заявките към SQL Server, а Identity управлява профилите, ролите и токените. Program.cs регистрира контекста и услугите чрез Dependency Injection.

```mermaid
flowchart LR
    Web["EventHub.Web"] --> Common["EventHub.Common"]
    Web --> Data["EventHub.Data"]
    Web --> Services["EventHub.Services"]
    Web --> ViewModels["EventHub.Web.ViewModels"]
    Services --> Common
    Services --> Data
    Services --> ViewModels
    Data --> Common
    ViewModels --> Common
    Tests["EventHub.Tests"] --> Services
    Tests --> Web
```

Стрелките показват директните ProjectReference зависимости от .csproj файловете.

~~~text
EventHub.sln
├── EventHub.Web/             MVC, Razor, Identity и Admin Areas, миграции,
│                            статични ресурси и имейл инфраструктура
├── EventHub.Data/            EF Core контекст, Entity модели и seed операции
├── EventHub.Common/          Споделени константи и валидиращи ограничения
├── EventHub.Services/        Интерфейси и реализации на бизнес услугите
├── EventHub.Web.ViewModels/  Модели за изгледи, форми, заявки и резултати
├── EventHub.Tests/           Unit, SQL интеграционни и HTTP тестове
└── docs/                    Отчети, конфигурация и екранни снимки
~~~

Интеграционните тестове подготвят временна база за всеки тестов сценарий. HTTP тестовете използват тестов ASP.NET Core хост, а имейл интеграцията се проверява със заместител на HTTP транспорта.

## База данни

Диаграмата показва основните таблици и ключове. Типовете са SQL типове без дължини. Допълнителните стандартни таблици на Identity са извън диаграмата. DemoSeedRuns маркира заредения демонстрационен набор.

```mermaid
erDiagram
    AspNetUsers ||--o{ AspNetUserRoles : "има роли"
    AspNetRoles ||--o{ AspNetUserRoles : "е присвоена"
    AspNetUsers ||--o{ Events : "организира"
    Categories ||--o{ Events : "класифицира"
    Venues ||--o{ Events : "приема"
    AspNetUsers ||--o{ Reservations : "резервира"
    Events ||--o{ Reservations : "има резервации"
    AspNetUsers ||--o{ Reviews : "пише"
    Events ||--o{ Reviews : "има отзиви"
    AspNetUsers ||--o{ FavoriteEvents : "запазва"
    Events ||--o{ FavoriteEvents : "е запазено"

    AspNetUsers {
        nvarchar Id PK
        nvarchar NormalizedUserName UK
        nvarchar Email
        bit EmailConfirmed
    }
    AspNetRoles {
        nvarchar Id PK
        nvarchar NormalizedName UK
    }
    AspNetUserRoles {
        nvarchar UserId PK, FK
        nvarchar RoleId PK, FK
    }
    Events {
        int Id PK
        nvarchar OrganizerId FK
        int CategoryId FK
        int VenueId FK
        datetime2 StartDate
        datetime2 EndDate
        int Capacity
        bit IsApproved
        bit IsCancelled
    }
    Categories {
        int Id PK
        nvarchar Name UK
    }
    Venues {
        int Id PK
        nvarchar Name
        nvarchar City
        nvarchar Address
    }
    Reservations {
        int Id PK
        nvarchar UserId FK
        int EventId FK
        bit IsCancelled
        datetime2 CancelledOn
    }
    Reviews {
        int Id PK
        nvarchar UserId FK
        int EventId FK
        int Rating
    }
    FavoriteEvents {
        nvarchar UserId PK, FK
        int EventId PK, FK
        datetime2 AddedOn
    }
    DemoSeedRuns {
        nvarchar Id PK
        datetime2 AppliedOnUtc
    }
```

AspNetUserRoles и FavoriteEvents реализират връзки много към много чрез съставни първични ключове. При Reservations двойката UserId и EventId е уникална само за активни резервации. При Reviews същата двойка е уникална за всички записи. Имената на категориите са уникални. Базата налага капацитет от 1 до 10 000, крайна дата след началната, оценка от 1 до 5 и съгласуваност между IsCancelled и CancelledOn. Външните ключове пазят свързаните записи. [Контекст и ограничения](EventHub.Data/ApplicationDbContext.cs) · [Миграции](EventHub.Web/Data/Migrations)

### Бизнес правила

- Новите и редактираните събития чакат административно одобрение. Организаторът управлява собствените си предстоящи събития. При активни резервации датите и мястото не могат да се сменят, а капацитетът не може да падне под броя на заетите места.
- Резервация се записва за предстоящо, одобрено и неотменено събитие. Организаторът не може да резервира собственото си събитие. Проверките за дублирана резервация и свободен капацитет са в транзакция със Serializable изолация.
- Отмяната на допустимо събитие отменя и активните му резервации в същата транзакция. При отмяна на резервация записът се запазва в историята.
- Отзив може да публикува участник с активна резервация за приключило, одобрено и неотменено събитие, което не организира сам. Допуска се един отзив на потребител за събитие.
- Административните операции изискват роля Administrator. Промяна на организаторска роля запазва основната роля User и обновява защитния печат на профила.

```mermaid
flowchart TD
    Start["Потребителят заявява резервация"] --> Tx["Започва Serializable транзакция"]
    Tx --> Eligible{"Допустимо събитие и потребител?"}
    Eligible -->|Не| Refused["Отказ без нов запис"]
    Eligible -->|Да| Duplicate{"Има ли активна резервация?"}
    Duplicate -->|Да| Refused
    Duplicate -->|Не| Free{"Има ли свободно място?"}
    Free -->|Не| Refused
    Free -->|Да| Save["Запис на резервация"]
    Save --> Commit["Потвърждаване на транзакцията"]
```

## Автоматизирани тестове

При последното пълно измерване **231 теста преминаха**, с 0 неуспешни и 0 пропуснати. Покритието е за всички услуги в EventHub.Services.

| Изпълнение | Успешни | Покритие по редове | Покритие по разклонения |
|---|---:|---:|---:|
| Само unit | 111 | 19,43% | 44,31% |
| Само integration | 120 | 93,33% | 85,33% |
| Всички | **231** | **94,14%** | **89,22%** |

Unit тестовете упражняват отделени бизнес правила и проверки без SQL Server. Интеграционните тестове използват свои временни LocalDB бази, за да проверят EF заявките, SQL ограниченията, транзакциите и конкурентните резервации. Общото измерване надхвърля прага от 65% в заданието. Заданието не уточнява дали интеграционните тестове участват в този праг, а самостоятелното unit покритие по редове е 19,43%.

~~~powershell
dotnet build EventHub.sln -c Release
dotnet test EventHub.sln -c Release
dotnet test EventHub.sln -c Release --no-build --filter 'FullyQualifiedName~.Unit.'
dotnet test EventHub.sln -c Release --no-build --filter 'FullyQualifiedName~.Integration.'
~~~

За отделни Cobertura отчети изпълнете командите последователно.

~~~powershell
$results = Join-Path (Get-Location) 'EventHub.Tests\TestResults\unit-coverage'
dotnet test EventHub.sln -c Release --no-build --filter 'FullyQualifiedName~.Unit.' --collect:'XPlat Code Coverage' --results-directory "$results/unit" --logger 'trx;LogFileName=unit.trx'
dotnet test EventHub.sln -c Release --no-build --filter 'FullyQualifiedName~.Integration.' --collect:'XPlat Code Coverage' --results-directory "$results/integration" --logger 'trx;LogFileName=integration.trx'
dotnet test EventHub.sln -c Release --collect:"XPlat Code Coverage" --results-directory "$results/all" --logger 'trx;LogFileName=all.trx'
~~~

[Тестови сценарии](docs/TEST_REPORT.md) · [Покритие по услуги и методика](docs/UNIT_TEST_COVERAGE_REPORT.md)

## Сигурност и обработване на грешки

- ASP.NET Core Identity управлява влизането, паролите, заключването, двуфакторната защита и кодовете за възстановяване. Входът се заключва за пет минути след пет неуспешни опита. Връзките за потвърждение и възстановяване използват Identity токени.
- Авторизацията по роли, проверките за собственост и проверките на състоянието ограничават достъпа до ресурси. POST формите използват anti-forgery токени. Клиентската и сървърната валидация се допълват от SQL ограничения.
- Локалните настройки за администратор и demo пароли се пазят в User Secrets. Възстановяването на парола дава неутрален отговор, а имейл заявките имат ограничения по IP и получател. Връзките използват конфигуриран HTTPS адрес.
- Персонализираните страници обработват HTTP 400, 403, 404 и 500. В Production отговорът при HTTP 500 пази идентификатор на заявката за диагностика. [Тестове за HTTP обработката](docs/ERROR_HANDLING_REPORT.md)

### Имейли чрез Resend

Интеграцията изпраща връзки за възстановяване на парола, потвърждение и промяна на имейл, включително повторно изпращане на потвърждение. Съобщенията имат HTML и plain-text версия на български. Изпращането по подразбиране е изключено, а адресите в eventhub.example са блокирани.

Потоците с Identity токени са проверени със симулиран Resend доставчик. Реална доставка остава непотвърдена и изисква API ключ, разрешен подател, доверен HTTPS адрес и тестов получател. [Конфигуриране на Resend чрез User Secrets](docs/EMAIL_SETUP_REPORT.md)

## Известни ограничения

- Външни доставчици за вход не са конфигурирани. Реалната доставка на имейли изисква отделна настройка и проверка.
- Интеграционните тестове изискват SQL Server LocalDB. Покритието само от unit тестове е по-ниско от общото.
- Публичният каталог показва предстоящи събития. Отзивите се публикуват след приключване и рейтингите в каталога могат да са равни.
- Firefox, Safari и физически мобилни устройства остават извън потвърдения браузърен обхват.

## Допълнителна документация

| Документ | Съдържание |
|---|---|
| [Технически одит](docs/FINAL_AUDIT_REPORT.md) | История на техническите проверки и корекции. |
| [Одит по изискванията](docs/FINAL_REQUIREMENTS_AUDIT.md) | Критериите на SoftUni, чиста инсталация и браузърни проверки. |
| [Тестов отчет](docs/TEST_REPORT.md) | Тестова структура и регресионни сценарии. |
| [Unit покритие](docs/UNIT_TEST_COVERAGE_REPORT.md) | Отделни измервания и разбивка по услуги. |
| [Демонстрационни данни](docs/DEMO_DATA_REPORT.md) | Състав на набора, профили и зареждане. |
| [HTTP грешки](docs/ERROR_HANDLING_REPORT.md) | Middleware, статуси и тестове на персонализираните страници. |
| [Визуална система](docs/DESIGN.md) | Типография, цветове, компоненти и достъпност. |
| [Финален дизайн](docs/FINAL_DESIGN_REPORT.md) | Промени в интерфейса и екранни снимки. |
| [Българска локализация](docs/LOCALIZATION_REPORT.md) | Интерфейс, валидация и Identity страници. |
| [Resend конфигурация](docs/EMAIL_SETUP_REPORT.md) | Имейл настройки, тайни и проверка на доставката. |

## Авторство

**Vasilena** — автор, посочен в Git историята. [Профил в GitHub](https://github.com/fysinka)
