# Транзакционни имейли на EventHub чрез Resend

## Архитектура

EventHub използва ASP.NET Core Identity за генериране и проверка на токените. `ResendEmailSender` е регистриран чрез DI като типизиран `HttpClient` и като `IEmailSender<ApplicationUser>`. Изпращането използва HTTPS POST към `https://api.resend.com/emails`, с таймаут от 8 секунди, без HTTP пренасочване или автоматични повторни опити. Съобщенията имат отделни HTML и plain-text версии на български за възстановяване на парола, потвърждение и промяна на имейл. Цветовете следват [визуалната система на EventHub](DESIGN.md).

Успешна заявка означава HTTP 2xx с идентификатор от Resend. Това показва, че доставчикът е приел съобщението за обработка. Доставката се проверява отделно в Resend или в получаващата поща. При анонимните формуляри страницата връща еднакъв отговор за регистриран и нерегистриран адрес. Обаждането до доставчика се изпълнява от ограничена фонова опашка, извън HTTP отговора. При изключена или непълна конфигурация страницата показва, че изпращането е недостъпно. Потвърждението на имейл остава незадължително за вход. Възстановяването на парола изисква потвърден имейл.

Заявките за изпращане имат лимит от 8 POST заявки за 5 минути на IP адрес в една инстанция. За същия тип имейл към същия адрес има двуминутен интервал. Всяка заявка към Resend съдържа ключ за идемпотентност, получен от отпечатък на съобщението. Адресите с домейн `eventhub.example` и негови поддомейни се пропускат. Обработката не записва получател, ключ, токен, връзка или съдържание на отговора в логовете на изпращача. Адресът на приложението се взема от доверена настройка и не зависи от Host на заявката.

Използвани са вградените .NET 8 HttpClient, System.Text.Json, ASP.NET Core Identity и rate limiting. Приложени са указанията от Resend email-best-practices за transactional emails, sending reliability и deliverability. Работата с API и конфигурацията е сверена с официалната документация. Не е необходим Resend CLI или допълнителен NuGet пакет. [Resend за .NET](https://resend.com/docs/send-with-dotnet) · [Send Email API](https://resend.com/docs/api-reference/emails/send-email) · [Идемпотентност](https://resend.com/docs/dashboard/emails/idempotency-keys)

## Подател и конфигурация

1. Добавете домейн, който управлявате, в Resend → Domains. Добавете DNS записите за SPF и DKIM, показани от Resend, и изчакайте статус Verified. За редовна употреба настройте DMARC и използвайте подател от потвърдения домейн. Изключете проследяването на отваряния и кликвания за имейли с токени. [Потвърдени домейни](https://resend.com/docs/dashboard/domains/introduction)
2. В Resend създайте ключ само с разрешение за изпращане, ограничен до потвърдения домейн, когато настройката е налична. Без собствен потвърден домейн тестовият подател `onboarding@resend.dev` може да се използва само за ограничен тест към адреса на собствения Resend акаунт. Той не позволява проверка към произволен получател. [Resend за .NET](https://resend.com/docs/send-with-dotnet)
3. Попълнете разрешения подател и действителния HTTPS адрес на EventHub. `Email:PublicBaseUrl` е HTTPS origin без път, query параметри или fragment. За тест на същия компютър може да отговаря на локалния HTTPS адрес. За тест от друг компютър или телефон използвайте HTTPS адрес, който е достъпен от там.

| Настройка | Стойност по подразбиране или източник |
|---|---|
| Email:Enabled | false |
| Email:Provider | Resend |
| Email:FromAddress | Разрешен подател |
| Email:FromName | EventHub |
| Email:PublicBaseUrl | Доверен HTTPS адрес |
| Resend:ApiKey | User Secrets в Development или променлива на средата Resend__ApiKey |

### PowerShell и User Secrets

Командите използват съществуващия идентификатор за User Secrets. Ключът се въвежда скрито и се подава като JSON през стандартния вход на .NET CLI. За примерните адреси попълнете своите стойности.

~~~powershell
Set-Location 'D:\EventHub'
$eventHubProject = '.\EventHub.Web\EventHub.Web.csproj'
$eventHubSecret = Read-Host 'Въведете API ключа на Resend' -AsSecureString
$eventHubSecretBstr = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($eventHubSecret)
try {
    @{
        'Resend:ApiKey' = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($eventHubSecretBstr)
    } | ConvertTo-Json -Compress | dotnet user-secrets set --project $eventHubProject
    if ($LASTEXITCODE -ne 0) { throw 'Записът на API ключа е неуспешен.' }
} finally {
    [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($eventHubSecretBstr)
    $eventHubSecret.Dispose()
}
dotnet user-secrets set 'Email:Provider' 'Resend' --project $eventHubProject
dotnet user-secrets set 'Email:FromAddress' 'accounts@your-verified-domain.example' --project $eventHubProject
dotnet user-secrets set 'Email:FromName' 'EventHub' --project $eventHubProject
dotnet user-secrets set 'Email:PublicBaseUrl' 'https://localhost:7140' --project $eventHubProject
dotnet user-secrets set 'Email:Enabled' 'true' --project $eventHubProject

$env:ASPNETCORE_ENVIRONMENT = 'Development'
dotnet run --project $eventHubProject --no-launch-profile --urls 'https://localhost:7140'
~~~

За хоствана среда задайте `Resend__ApiKey` в хранилището за тайни на хостинга и публикувания origin в `Email__PublicBaseUrl`. User Secrets съхранява локален файл извън хранилището и е предназначен за разработка. За изключване на локалната интеграция задайте `Email:Enabled` на `false` чрез User Secrets и рестартирайте приложението.

## Реална проверка

1. Използвайте отделна база и само изрично предоставен тестов имейл, до който имате достъп.
2. Регистрирайте профил с този адрес и отворете получения линк за потвърждение. Ако е необходимо, използвайте „Изпрати отново потвърждение на имейл“.
3. Излезте, отворете „Забравена парола?“ и подайте заявка за същия потвърден адрес. Отворете получения линк, задайте нова парола и влезте с нея. Опитайте повторно същия линк и очаквайте съобщение за невалиден или изтекъл линк.
4. За промяна на имейл използвайте отделен разрешен тестов адрес, потвърдете промяната от пощата и проверете кой имейл е записан в профила.
5. Сравнете приемането на заявката със статуса на съобщението в Resend и с получаването в пощенската кутия.

## Променени файлове

- `EventHub.Web/Program.cs`, `EventHub.Web/appsettings.json`
- `EventHub.Web/Infrastructure/Email/` — EmailSettings, IdentityEmailTemplate, ResendEmailSender, EmailSubmissionLimit и IdentityEmailQueue
- `EventHub.Web/Areas/Identity/Pages/Account/` — Register, ForgotPassword, ForgotPasswordConfirmation, ResetPassword, ConfirmEmail, ConfirmEmailChange, ExternalLogin, ResendEmailConfirmation, Login и Manage/Email
- `EventHub.Tests/Unit/ResendEmailSenderTests.cs`, `EventHub.Tests/Integration/IdentityEmailTests.cs`, `EventHub.Tests/Infrastructure/ErrorTestApplication.cs`
- `docs/EMAIL_SETUP_REPORT.md`

## Проверки и ограничения

| Проверка | Резултат |
|---|---|
| dotnet restore | Успешна |
| Release компилация | 0 предупреждения и 0 грешки |
| Автоматизирани тестове | 155 успешни, 0 неуспешни и 0 пропуснати (138 съществуващи и 17 нови) |
| EventHub.Services | По редове 93,30% (1615 от 1731) и по разклонения 86,36% (285 от 330) |
| git diff --check | Код 0 |

Mock HTTP обработчик провери заявките към Resend, HTML кодирането, plain-text версията, приетия идентификатор, отхвърлен отговор, таймаут, мрежова грешка, блокираните demo адреси, непълна конфигурация и липсата на тайни в логовете. Интеграционните тестове използваха отделни временни LocalDB бази и истинските Identity токени и Razor формуляри. Проверени са валиден, невалиден, повторно използван и изтекъл линк за смяна на парола, повторно изпращане на потвърждение и промяна на имейл. Автоматизираните тестове не използват квота на Resend.

Няма предоставен разрешен тестов адрес, затова реална доставка и статус в Resend Dashboard не са проверени. Опашката и ограниченията са в паметта на текущата инстанция. При спиране опашката не се възстановява. Проверка за доставка или bounce през webhook не е част от тази интеграция.
