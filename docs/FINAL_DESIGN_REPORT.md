# Финален отчет за дизайна на EventHub

## Какво се промени

На първоначалната снимка при 375 px началният екран завършваше с показател под рекламна секция. Първото събитие беше извън екрана. В новия изглед на същата ширина се виждат корицата, заглавието и датата му. Категориите водят до филтрирания каталог, а търсенето отвежда директно към резултатите.

| Област | Наблюдение преди промяната | Реализация |
|---|---|---|
| Начало и каталог | Голяма заглавна секция, дублирани дати, много отделни бутони | Компактно търсене, общ изглед за събитие, една връзка за целия запис и реална наличност. Запазени са филтрите, сортирането и страниците. |
| Детайли | Заглавие върху изображението, голяма дистанция до резервацията на телефон | Заглавие и статус над корицата. Връзка на мобилен екран премества фокуса към местата и резервацията. |
| Лични страници и организатор | Декоративни заглавни блокове, повторено действие за създаване | Компактни заглавия, по-малка корица в работния списък, едно основно действие в заглавната секция. |
| Администрация | Лилави заглавни секции, емоджита и отделна голяма карта за всеки потребител | Групирани показатели, локални SVG икони, таблица с роля, достъп, активност и реалните действия за съответния потребител. |
| Identity | Рекламна колона конкурираше формуляра, а профилната икона губеше контраст върху светъл фон | Една колона за вход и регистрация, компактни форми за възстановяване, контрастна икона в управлението на профила. |
| Грешки | Отделен декоративен ореол и сянка | По-спокойна повърхност със същия код, идентификатор при 500 и навигация. |

## Дизайнерски източници

Използвани са локалните указания на Taste за design-taste-frontend, frontend-ui-engineering и minimalist-ui. При Impeccable приложихме анализ на реални екрани, съкращаване на повторения, организация на съдържанието и адаптация. Изпълнимият модул за автоматичен контекст на Impeccable не беше инсталиран. Оценката се базира на локалните указания, Razor кода и реални снимки от Chrome.

От локалните анализи на Awesome DESIGN.md са приложени приоритетът на изображението в каталога (Airbnb), ясната активна секция в работната навигация (Linear) и съпоставимите числа в административните данни (Stripe). За търсене по категория и място е разгледан и публичният [каталог на Eventbrite](https://www.eventbrite.com/d/online/all-events/).

## Проверки

| Проверка | Реален резултат |
|---|---|
| dotnet restore | Успешно |
| dotnet build EventHub.sln -c Release | 0 предупреждения, 0 грешки |
| dotnet test EventHub.sln -c Release с XPlat Code Coverage | 138 успешни, 0 неуспешни, 0 пропуснати |
| Покритие на EventHub.Services | 1615 от 1731 реда (93,30%) и 285 от 330 разклонения (86,36%). Същите стойности като предходното измерване. |
| git diff --check | Код 0 |
| Chrome | 23 изгледа при 320, 375, 390, 768, 1024, 1280, 1440 и 1920 px, общо 184 наблюдения. При измерването не е установено хоризонтално преливане на документа или видимо заредено изображение с грешка. |
| JavaScript | Няма регистрирани необработени изключения или console.error в наблюдаваните страници и сценарии. |
| Функционални сценарии | Мобилно меню, клавиатурен фокус, търсене от началната страница, филтриране по град, сортиране, втора страница, видимост на паролата и валидация при вход. |
| Реални потребителски действия | Вход с тестови роли, фокус върху резервацията от мобилен екран, добавяне и премахване на любимо събитие, успешна резервация и появата ѝ в личния списък. Защитен адрес води анонимния посетител към вход, а влезлият обикновен потребител вижда 403. |

Браузърните проверки използваха отделни новосъздадени LocalDB бази с демонстрационния набор, синтетични пароли и локален адрес. Основната EventHubDb не е използвана. Заснемането е с включено предпочитание за намалено движение. За 400, 403, 404 и 500 е изпълнен съществуващият интеграционен пакет за грешки.

## Снимки

Снимките са действителни кадри на приложението със съществуващите демонстрационни корици. Папките съдържат 30 снимки преди и 46 след промяната. Връзките по-долу сравняват един и същ тип страница и ширина.

| Страница | Преди | След |
|---|---|---|
| Начало · 1440 px | [Преди](design-screenshots/before/home-1440.png) | [След](design-screenshots/after/home-1440.png) |
| Начало · 375 px | [Преди](design-screenshots/before/home-375.png) | [След](design-screenshots/after/home-375.png) |
| Каталог · 1440 px | [Преди](design-screenshots/before/catalog-1440.png) | [След](design-screenshots/after/catalog-1440.png) |
| Каталог · 375 px | [Преди](design-screenshots/before/catalog-375.png) | [След](design-screenshots/after/catalog-375.png) |
| Детайли · 1440 px | [Преди](design-screenshots/before/event-1440.png) | [След](design-screenshots/after/event-1440.png) |
| Детайли · 375 px | [Преди](design-screenshots/before/event-375.png) | [След](design-screenshots/after/event-375.png) |
| Профил · 1440 px | [Преди](design-screenshots/before/profile-1440.png) | [След](design-screenshots/after/profile-1440.png) |
| Профил · 375 px | [Преди](design-screenshots/before/profile-375.png) | [След](design-screenshots/after/profile-375.png) |
| Организатор · 1440 px | [Преди](design-screenshots/before/organizer-1440.png) | [След](design-screenshots/after/organizer-1440.png) |
| Организатор · 375 px | [Преди](design-screenshots/before/organizer-375.png) | [След](design-screenshots/after/organizer-375.png) |
| Табло · 1440 px | [Преди](design-screenshots/before/dashboard-1440.png) | [След](design-screenshots/after/dashboard-1440.png) |
| Табло · 375 px | [Преди](design-screenshots/before/dashboard-375.png) | [След](design-screenshots/after/dashboard-375.png) |
| Потребители · 1440 px | [Преди](design-screenshots/before/users-1440.png) | [След](design-screenshots/after/users-1440.png) |
| Потребители · 375 px | [Преди](design-screenshots/before/users-375.png) | [След](design-screenshots/after/users-375.png) |
| Вход · 1440 px | [Преди](design-screenshots/before/login-1440.png) | [След](design-screenshots/after/login-1440.png) |
| Вход · 375 px | [Преди](design-screenshots/before/login-375.png) | [След](design-screenshots/after/login-375.png) |
| Регистрация · 1440 px | [Преди](design-screenshots/before/register-1440.png) | [След](design-screenshots/after/register-1440.png) |
| Регистрация · 375 px | [Преди](design-screenshots/before/register-375.png) | [След](design-screenshots/after/register-375.png) |

## Обхват и ограничения

Матрицата включва и празен каталог, 404, лични резервации, любими и отзиви, създаване на събитие, забравена и промяна на парола, лични данни, двуфакторна защита, управление на събития, отзиви, категории и места. Използван е настолен Chrome с емулирани ширини. Физически устройства, други браузъри и екранен четец не са проверявани. Визуалната проверка на грешките включва 404. Статусите се проверяват отделно от автоматизираните тестове.

Вторичните екрани, предоставяни от вградения ASP.NET Core Identity UI (например активиране на приложение за двуфакторна защита), могат да съдържат английски текст. Проверени са локалните Razor страници. За подменюта, зависещи от доставен имейл, външен доставчик или регистриран автентикатор, не е симулирана успешна доставка или завършена регистрация.

## Променени файлове

Пътищата по-долу са относителни към решението.

- EventHub.Web/Areas/Admin/Views/Categories/Create.cshtml
- EventHub.Web/Areas/Admin/Views/Categories/Edit.cshtml
- EventHub.Web/Areas/Admin/Views/Categories/Index.cshtml
- EventHub.Web/Areas/Admin/Views/Dashboard/Index.cshtml
- EventHub.Web/Areas/Admin/Views/Events/Index.cshtml
- EventHub.Web/Areas/Admin/Views/Reviews/Details.cshtml
- EventHub.Web/Areas/Admin/Views/Reviews/Index.cshtml
- EventHub.Web/Areas/Admin/Views/Shared/_AdminLayout.cshtml
- EventHub.Web/Areas/Admin/Views/Users/Index.cshtml
- EventHub.Web/Areas/Admin/Views/Venues/_VenueFormPartial.cshtml
- EventHub.Web/Areas/Admin/Views/Venues/Create.cshtml
- EventHub.Web/Areas/Admin/Views/Venues/Edit.cshtml
- EventHub.Web/Areas/Admin/Views/Venues/Index.cshtml
- EventHub.Web/Areas/Identity/Pages/Account/ForgotPassword.cshtml
- EventHub.Web/Areas/Identity/Pages/Account/ForgotPasswordConfirmation.cshtml
- EventHub.Web/Areas/Identity/Pages/Account/Login.cshtml
- EventHub.Web/Areas/Identity/Pages/Account/Register.cshtml
- EventHub.Web/Areas/Identity/Pages/Account/ResetPassword.cshtml
- EventHub.Web/Areas/Identity/Pages/Account/ResetPasswordConfirmation.cshtml
- EventHub.Web/Areas/Identity/Pages/Account/Manage/_Layout.cshtml
- EventHub.Web/Areas/Identity/Pages/Account/Manage/_ManageNav.cshtml
- EventHub.Web/Areas/Identity/Pages/Account/Manage/Index.cshtml
- EventHub.Web/Views/Event/_EventFormPartial.cshtml
- EventHub.Web/Views/Event/All.cshtml
- EventHub.Web/Views/Event/Create.cshtml
- EventHub.Web/Views/Event/Details.cshtml
- EventHub.Web/Views/Event/Edit.cshtml
- EventHub.Web/Views/Event/Mine.cshtml
- EventHub.Web/Views/Favorite/Mine.cshtml
- EventHub.Web/Views/Home/Index.cshtml
- EventHub.Web/Views/Reservation/Mine.cshtml
- EventHub.Web/Views/Review/Mine.cshtml
- EventHub.Web/Views/Shared/_ActivityNavPartial.cshtml
- EventHub.Web/Views/Shared/_EventListing.cshtml
- EventHub.Web/Views/Shared/_Layout.cshtml
- EventHub.Web/wwwroot/css/admin.css
- EventHub.Web/wwwroot/css/identity.css
- EventHub.Web/wwwroot/css/site.css
- EventHub.Web/wwwroot/images/interface.svg
- EventHub.Web/wwwroot/js/site.js
- docs/DESIGN.md
- docs/FINAL_DESIGN_REPORT.md
- docs/design-screenshots/before/ и docs/design-screenshots/after/ (PNG)
