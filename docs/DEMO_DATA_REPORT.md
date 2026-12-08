# EventHub · Етап 28 · Демонстрационни данни

Демонстрационните профили, събития и места са измислени за представянето на курсовата работа. Събитията използват български заглавия и описания и локални тематични корици с обозначение „Демонстрация“.

## Структура и защита на данните

- `DemoDataContent` съдържа профилите, допълнителните места, програмите на събитията и примерните отзиви. `DemoDataSeeder` използва съществуващите категории и места, когато намери съвпадение, и създава профилите и ролите чрез ASP.NET Core Identity.
- `AddDemoSeedRuns` добавя таблицата `DemoSeedRuns`. Транзакционно заключване в SQL Server сериализира едновременните зареждания. Записът `EventHub.DemoData.v1` се запазва в същата транзакция с демонстрационните данни.
- При повторен старт записът за завършено зареждане пропуска целия набор, включително прочитането на паролата. Редакциите, изтриванията и отмените остават в състоянието, в което са ги оставили потребителите.
- Ако демонстрационен адрес вече е зает при първото зареждане, операцията се прекратява и транзакцията се връща. Съществуващият профил и ролите му се запазват.
- `Program.cs` изисква едновременно среда `Development` и `DemoData:Enabled=true`. По подразбиране настройката е `false`. Паролата се чете от User Secrets на `EventHub.Web`.

## Измерен набор

| Вид | В чистата тестова база | Добавени от DemoDataSeeder |
| --- | ---: | ---: |
| Категории | 10 | 0 при наличните категории от миграциите |
| Места в 7 български града | 12 | 7 |
| Демонстрационни организатори | 4 | 4 |
| Демонстрационни потребители | 12 | 12 |
| Предстоящи одобрени събития | 18 | 18 |
| Предстоящи събития, очакващи одобрение | 4 | 4 |
| Приключили одобрени събития | 6 | 6 |
| Отменени събития | 2 | 2 |
| Резервации | 100 | 100, от които 2 отменени |
| Отзиви | 25 | 25 |
| Любими | 40 | 40 |

Градовете са София, Пловдив, Варна, Бургас, Стара Загора, Русе и Велико Търново. Датите се създават в UTC спрямо първото успешно зареждане. Каталогът има две страници по девет събития.

## Демонстрационни профили

Организаторите имат роли `Organizer` и `User`. Останалите профили имат роля `User`. За административната част използвайте настроения вече локален администратор.

| Име | Имейл | Роли |
| --- | --- | --- |
| Анелия Светлинова | `demo.organizer01@eventhub.example` | Organizer, User |
| Борис Дъбовски | `demo.organizer02@eventhub.example` | Organizer, User |
| Милена Изворова | `demo.organizer03@eventhub.example` | Organizer, User |
| Радослав Ясенов | `demo.organizer04@eventhub.example` | Organizer, User |
| Яна Росенова | `demo.user01@eventhub.example` | User |
| Никола Липов | `demo.user02@eventhub.example` | User |
| Ралица Полянска | `demo.user03@eventhub.example` | User |
| Теодор Брезов | `demo.user04@eventhub.example` | User |
| Елица Сърнева | `demo.user05@eventhub.example` | User |
| Павел Лозанов | `demo.user06@eventhub.example` | User |
| Симона Зорница | `demo.user07@eventhub.example` | User |
| Виктор Каменов | `demo.user08@eventhub.example` | User |
| Дара Игликова | `demo.user09@eventhub.example` | User |
| Мартин Орехов | `demo.user10@eventhub.example` | User |
| Ива Яворова | `demo.user11@eventhub.example` | User |
| Калоян Зеленов | `demo.user12@eventhub.example` | User |

## Активиране в локалната EventHubDb

Изпълнете в PowerShell. Командата за миграция и приложението използват изрично `(localdb)\MSSQLLocalDB`, база `EventHubDb`. Паролата се въвежда скрито и се предава на `dotnet user-secrets` през стандартния вход. Използвайте най-малко 8 символа с главна и малка латинска буква, цифра и специален символ.

```powershell
Set-Location -LiteralPath 'D:\EventHub'
$demoConnection = 'Server=(localdb)\MSSQLLocalDB;Database=EventHubDb;Integrated Security=true;TrustServerCertificate=true'
$previousConnection = $env:ConnectionStrings__DefaultConnection
$previousDemoFlag = $env:DemoData__Enabled
$previousAspNetEnvironment = $env:ASPNETCORE_ENVIRONMENT
$previousDotNetEnvironment = $env:DOTNET_ENVIRONMENT
try {
    $env:ConnectionStrings__DefaultConnection = $demoConnection
    $env:DemoData__Enabled = 'false'
    $env:ASPNETCORE_ENVIRONMENT = 'Development'
    $env:DOTNET_ENVIRONMENT = 'Development'
    dotnet ef database update --project .\EventHub.Web --startup-project .\EventHub.Web --connection $demoConnection
    if ($LASTEXITCODE -ne 0) { throw 'Миграцията на EventHubDb не завърши успешно.' }

    $demoPassword = Read-Host 'Парола за демонстрационните профили' -AsSecureString
    try {
        @{
            'DemoData:Password' = [PSCredential]::new('EventHubDemo', $demoPassword).GetNetworkCredential().Password
        } | ConvertTo-Json -Compress | dotnet user-secrets set --project .\EventHub.Web
        if ($LASTEXITCODE -ne 0) { throw 'Паролата не беше записана в User Secrets.' }
    } finally {
        $demoPassword.Dispose()
    }

    $env:DemoData__Enabled = 'true'
    dotnet run --project .\EventHub.Web --no-launch-profile -- --urls http://localhost:5080
} finally {
    $env:ConnectionStrings__DefaultConnection = $previousConnection
    $env:DemoData__Enabled = $previousDemoFlag
    $env:ASPNETCORE_ENVIRONMENT = $previousAspNetEnvironment
    $env:DOTNET_ENVIRONMENT = $previousDotNetEnvironment
}
```

Отворете `http://localhost:5080`. След като видите данните, можете да спрете процеса с Ctrl+C и да стартирате приложението по обичайния начин. Данните вече са съхранени.

## Последователност за представяне

1. От началната страница отворете каталога и преминете на втората страница. Потърсете „бадминтон“ или „Русе“. За комбиниран филтър изберете „Технологии“ и „София“.
2. Сортирайте по популярност. „Практическа лаборатория по достъпност“ е с 0 от 8 свободни места, а „Керамика на ръка за начинаещи“ е с 1 от 8.
3. Влезте като `demo.user01@eventhub.example` и отворете „Моите резервации“, „Любими“ и „Моите отзиви“.
4. Влезте като `demo.organizer01@eventhub.example`, отворете организаторския панел и покажете одобрено събитие и събитие, чакащо одобрение.
5. С локалния администратор отворете таблото и опашката за одобрение. От управлението на събития отворете приключилия „Форум „Първа работа в ИТ““ с 5 отзива и средна оценка 4,2.

## Проверки и ограничения

- `dotnet restore`, Release компилация с 0 грешки и 0 предупреждения и `dotnet test`. Преминаха **123 теста**, от които 9 нови. Те проверяват броевете, датите и връзките, повторното зареждане след редакции и изтривания, едновременен старт, връщане на транзакцията при зает адрес и валидацията на локалните корици.
- Новата миграция е приложена към отделна LocalDB база. Проверени са пропускането в Production и при изключена настройка в Development, първо зареждане при изрично активиране и повторен старт със същия резултат. Основната EventHubDb не беше използвана при проверките.
- В Chrome се заредиха шестте локални корици на началната страница и прегледът на корицата във формуляра за редактиране. През HTTP са проверени двата каталожни листа, търсене по заглавие и град, комбиниран филтър, сортиране по рейтинг и популярност, 0 и 1 свободни места, отзивите на приключилото събитие, административното табло и четирите чакащи събития.
- Каталогът показва само предстоящи събития, а правилата позволяват отзиви след приключване. Затова сортирането по рейтинг в публичния каталог има равни оценки за този набор. Оценките се виждат в детайлите на приключилите събития.
- Предстоящите дати са относителни към първоначалното зареждане. След като минат, демонстрационните събития следват нормалните статуси на платформата.
- Десетте JPEG корици са оригинални графики, създадени за проекта. Разрешените локални пътища са ограничени до тези корици. Съществуващите HTTP и HTTPS адреси продължават да работят.

## Променени файлове

- `EventHub.Common/Constants/DemoEventImages.cs`
- `EventHub.Data/ApplicationDbContext.cs`, `Models/DemoSeedRun.cs`, `Seeding/DemoDataContent.cs`, `Seeding/DemoDataSeeder.cs`
- `EventHub.Web.ViewModels/Event/EventFormViewModel.cs`
- `EventHub.Web/Program.cs`, `appsettings.json`, `wwwroot/js/site.js` и 10 корици в `wwwroot/images/events/`
- `EventHub.Web/Data/Migrations/20261208062622_AddDemoSeedRuns.cs`, съответният Designer и `ApplicationDbContextModelSnapshot.cs`
- Изгледите `Views/Event/All.cshtml`, `Details.cshtml`, `Mine.cshtml`, `_EventFormPartial.cshtml`, `Views/Home/Index.cshtml`, `Views/Favorite/Mine.cshtml`, `Views/Reservation/Mine.cshtml` и `Areas/Admin/Views/Events/Index.cshtml`
- `EventHub.Tests/Infrastructure/SqlServerTest.cs`, `Integration/DemoDataSeederTests.cs`, `Unit/DemoEventImageTests.cs`
- `docs/DEMO_DATA_REPORT.md`
