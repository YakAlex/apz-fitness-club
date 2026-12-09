# FitnessClub

Наскрізний проєкт з дисципліни «Архітектура програмного забезпечення»: ASP.NET Core Web API фітнес-клубу, побудований за принципами Clean Architecture та Domain-Driven Design.

Виконав: Якименко Олександр Олегович, група ТЦР-31.

## Предметна область

Фітнес-клуб продає абонементи та проводить групові заняття. Учасник реєструється, оформлює абонемент і записується на заняття за розкладом.

## Bounded contexts

| Контекст | Відповідальність | Модель |
|---|---|---|
| **Membership** | учасники клубу та їхні абонементи | `Member` (корінь агрегату), `Subscription`, `PersonName`, `Email`, ієрархія типів `MembershipPlan` |
| **Training** | розклад групових занять і записи на них | `GroupClass` (корінь агрегату), `Booking`, `ClassTitle` |
| **Notifications** | сповіщення учасників у відповідь на події інших контекстів | `Notification` |

Training не знає моделі `Member`: у записі на заняття зберігається лише `MemberId`. Контексти взаємодіють через контракти:

- `IMembershipStatus` (Application/Membership) — публічний контракт Membership: «чи має учасник дійсний абонемент на дату»;
- `IMembershipGateway` (Application/Training) — потреба Training, сформульована його термінами: «чи може учасник відвідати заняття»;
- `MembershipGateway` (Infrastructure/Integration) — адаптер, що з'єднує ці контракти.

## Події (Event-Driven Design)

Після успішного збереження сервіси публікують подію через `IEventBus`. Ініціатор не знає, хто на неї реагує: обробники (`IEventHandler<T>`) реєструються в контейнері, а `InProcessEventBus` знаходить і викликає їх.

| Подія | Producer | Consumers |
|---|---|---|
| `MemberRegistered` | `MemberService.Register` | `WelcomeNotificationHandler`, `EventLogHandler` |
| `SubscriptionPurchased` | `MemberService.BuySubscription` | `SubscriptionNotificationHandler`, `EventLogHandler` |
| `ClassBooked` | `ClassService.Book` | `BookingConfirmationHandler`, `EventLogHandler` |
| `BookingCancelled` | `ClassService.CancelBooking` | `BookingCancelledHandler`, `EventLogHandler` |

Обробники сповіщень належать окремому контексту **Notifications** (сповіщення учасника, `GET /api/members/{id}/notifications`). `EventLogHandler<T>` — узагальнений обробник, що записує кожну подію в журнал застосунку.

## Бізнес-правила

**Membership**
- ім'я учасника — 2–100 символів, пошта коректна й унікальна;
- абонемент: Monthly / Quarterly / Annual (1 / 3 / 12 місяців), не можна оформити заднім числом;
- термін дії визначає сам тип абонемента (клас-нащадок `MembershipPlan`); перелік доступних типів — `IMembershipPlanCatalog`;
- абонементи одного учасника не перетинаються в часі.

**Training**
- заняття планується лише на майбутнє, тривалість 30–180 хв, місткість 1–50, тренер обов'язковий;
- записатися може учасник із дійсним абонементом на дату заняття (правило між контекстами);
- повторний запис, запис на заповнене або вже розпочате заняття заборонені;
- скасувати запис можна не пізніше ніж за 2 години до початку.

## Шари

| Проєкт | Відповідальність | Залежить від |
|---|---|---|
| `FitnessClub.Domain` | агрегати, Value Objects, бізнес-правила | — |
| `FitnessClub.Application` | сценарії та їхні інтерфейси (`IMemberService`, `IClassService`), контракти збереження, команди й DTO, профілі AutoMapper, `AddApplication()` | Domain |
| `FitnessClub.Infrastructure` | EF Core + SQLite, репозиторії та `EfUnitOfWork`, адаптер між контекстами, шина подій, `AddInfrastructure()` | Application |
| `FitnessClub.WebApi` | контролери, обробники винятків, початкові дані, точка складання | Application, Infrastructure |

## Принципи SOLID

| Принцип | Де застосовано |
|---|---|
| SRP | `MemberService` — лише сценарії; статус абонемента для інших контекстів — `MembershipStatusService`; перетворення в DTO — профілі AutoMapper (`MembershipProfile`, `TrainingProfile`); початкові дані — `DemoDataSeeder`; реєстрація залежностей — `AddApplication()` / `AddInfrastructure()` |
| OCP | новий тип абонемента — новий клас-нащадок `MembershipPlan` і реєстрація в `AddApplication()`; новий тип помилки — новий нащадок `ErrorResponseHandler<T>` |
| LSP | `MembershipPlan.EndDateFor` гарантує контракт (кінець не раніше початку) для всіх нащадків; обробники помилок взаємозамінні як `IExceptionHandler` |
| ISP | `NotificationService` надає вузькі контракти: `INotificationSender` для обробників подій, `INotificationReader` для контролера |
| DIP | контролери залежать від `IMemberService`, `IClassService`, `INotificationReader`; обробники — від `INotificationSender`; `MemberService` — від `IMembershipPlanCatalog` |

## Доступ до даних: Repository і Unit of Work

Прикладний шар працює лише з абстракціями з `Application/Common/Persistence` і контекстів:

| Абстракція (Application) | Реалізація (Infrastructure) | Призначення |
|---|---|---|
| `IRepository<T>` | `EfRepository<T>` | `GetById`, `List`, `Add` для агрегату |
| `IMemberRepository` | `MemberRepository` | учасники з абонементами, `IsEmailTaken` |
| `IGroupClassRepository` | `GroupClassRepository` | заняття із записами |
| `INotificationRepository` | `NotificationRepository` | сповіщення, `ListForMember` |
| `IUnitOfWork` | `EfUnitOfWork` | атомарна фіксація змін операції; конфлікти EF/SQLite → `ConflictException` (409) |

Репозиторії самі нічого не записують: сценарій виконує доменну дію, а потім викликає `IUnitOfWork.SaveChanges`.

## DTO і мапінг (AutoMapper)

Контролери приймають команди й повертають DTO з `FitnessClub.Application`; доменні сутності за межі прикладного шару не виходять. Для кожної операції — свій DTO з потрібними їй полями:

| Операція | Вхід | Вихід |
|---|---|---|
| список учасників | — | `MemberListItemDto[]` (без пошти та історії абонементів) |
| учасник, реєстрація, абонемент | `RegisterMemberCommand`, `BuySubscriptionCommand` | `MemberDetailsDto` з колекцією `SubscriptionDto` |
| розклад | — | `ClassListItemDto[]` |
| заняття, планування, скасування запису | `ScheduleClassCommand` | `ClassDetailsDto` з колекцією `BookingDto` |
| запис на заняття | `BookClassCommand` | `BookingConfirmationDto` |
| сповіщення | — | `NotificationDto[]` |

Правила перетворення описано в профілях (`AutoMapper` 17):

- `ValueObjectsProfile` — `PersonName`, `Email`, `ClassTitle` → `string` для всіх DTO;
- `MembershipProfile` — колекція абонементів у хронологічному порядку; `HasActiveSubscription` і `ActiveUntil` обчислюють резолвери з `TimeProvider`;
- `TrainingProfile` — обчислюване поле `EndsAt`; `BookingConfirmationDto` заповнюється сплющенням (`ClassTitle` ← `Class.Title`);
- `NotificationsProfile` — поля збігаються за іменами.

Зворотного мапінгу DTO → сутність немає: агрегати створюються лише конструкторами й методами Domain, щоб діяли бізнес-правила. Конфігурацію мапінгу перевіряє `AssertConfigurationIsValid()` під час запуску.

AutoMapper 17 розповсюджується за ліцензією RPL-1.5 або комерційною; без ліцензійного ключа його дозволено використовувати для розробки й навчання. Версія 14 (остання під MIT) має відомі вразливості, тому не використовується.

## Валідація вхідних даних (FluentValidation)

Кожна команда прикладного шару має валідатор (`AbstractValidator<T>`) поруч із нею в `FitnessClub.Application`. Валідатори реєструє `AddValidatorsFromAssembly()` в `AddApplication()`, а глобальний фільтр `ValidationFilter` у WebApi перевіряє команду до виклику сценарію. Якщо є помилки, сценарій не виконується, а клієнт отримує 400:

```json
{ "title": "Помилка валідації вхідних даних", "status": 400,
  "errors": { "email": ["Некоректний формат електронної пошти."], "fullName": ["Вкажіть ім'я учасника."] } }
```

| Валідатор | Синтаксичні правила | Семантичні правила |
|---|---|---|
| `RegisterMemberCommandValidator` | ім'я 2–100 символів, формат пошти, до 100 символів | — |
| `BuySubscriptionCommandValidator` | тип вказано | тип є в `IMembershipPlanCatalog`; дата початку не в минулому |
| `ScheduleClassCommandValidator` | назва, тренер, тривалість 30–180 хв, місткість 1–50 | заняття в майбутньому; у години роботи клубу 07:00–22:00 (початок + тривалість) |
| `BookClassCommandValidator` | `MemberId` вказано | — |

Інваріанти агрегатів, як і раніше, перевіряє Domain. Перевірки, що потребують БД (унікальність пошти, наявність абонемента на дату заняття), виконують сценарії.

## Кешування (Memcached)

Найчастіше читаються розклад (`GET /api/classes`) і картка заняття (`GET /api/classes/{id}`), а змінюються вони лише під час планування заняття, запису і скасування. Тому саме ці читання кешуються в Memcached (клієнт EnyimMemcachedCore).

- `ICacheStore` (Application) — абстракція кешу; `MemcachedCacheStore` (Infrastructure) — реалізація на Memcached, значення зберігаються як JSON.
- `CachedClassService` обгортає `ClassService`: читає з кешу, а якщо запису немає — з БД і кладе результат у кеш. Бізнес-логіка лишилась у `ClassService`.

| Ключ | Дані | TTL | Коли видаляється |
|---|---|---|---|
| `classes:schedule` | розклад | 5 хв | нове заняття, запис, скасування |
| `class:{id}` | картка заняття | 60 с | запис і скасування на це заняття |

Якщо Memcached недоступний, дані читаються з БД, а кеш 30 с не опитується, щоб запити не чекали тайм-аут з'єднання.

## Впровадження залежностей

Усі залежності передаються через конструктор, контейнер налаштовують `AddApplication()` і `AddInfrastructure()`. Під час запуску контейнер перевіряє граф (`ValidateOnBuild`, `ValidateScopes`).

| Життєвий цикл | Компоненти | Чому |
|---|---|---|
| Singleton | `TimeProvider`, типи абонементів і `IMembershipPlanCatalog`, `IEventBus`, `EventLogHandler<T>`, обробники винятків | без стану або незмінні, спільні для всього застосунку |
| Scoped | `FitnessDbContext`, репозиторії, `IUnitOfWork`, `MembershipGateway`, сценарії (`IMemberService`, `IClassService`, `IMembershipStatus`), `NotificationService`, обробники сповіщень, `DemoDataSeeder` | працюють з одним `DbContext` у межах запиту |
| Transient | `IMapper`, резолвери AutoMapper (конфігурація мапінгу — Singleton) | легкі, без стану, створюються під кожне звернення |

`InProcessEventBus` (Singleton) не утримує Scoped-обробники: для кожної події він відкриває власну область DI.

## Запуск

Потрібен .NET 10 SDK. Для кешу — Memcached на `127.0.0.1:11211` (наприклад, у WSL: `sudo apt install memcached`); без нього застосунок працює, але без кешу.

```powershell
dotnet run --project src/FitnessClub.WebApi --launch-profile FitnessClub
```

Swagger UI: http://localhost:5090/swagger. Сценарії через HTTP (у другому терміналі): `./demo.ps1`.

БД `fitness.db` створюється автоматично (`EnsureCreated`); після зміни моделі даних її треба видалити.

Перевірки доменних правил, принципів SOLID, мапінгу, валідації, кешування та збереження:

```powershell
dotnet run --project tests/FitnessClub.Checks
```

## Маршрути

| Метод і адреса | Призначення |
|---|---|
| `GET /api/members`, `GET /api/members/{id}` | учасники |
| `POST /api/members` | реєстрація `{"fullName":"...","email":"..."}` |
| `POST /api/members/{id}/subscriptions` | абонемент `{"plan":"Monthly","startDate":"2026-12-08"}` |
| `GET /api/classes`, `GET /api/classes/{id}` | розклад занять |
| `POST /api/classes` | нове заняття `{"title":"...","coach":"...","startsAt":"...","durationMinutes":60,"capacity":10}` |
| `POST /api/classes/{id}/bookings` | запис `{"memberId":"..."}` |
| `DELETE /api/classes/{id}/bookings/{memberId}` | скасування запису |
| `GET /api/members/{id}/notifications` | сповіщення учасника |

Помилки: 400 — порушення бізнес-правила, 404 — об'єкт не знайдено, 409 — конфлікт (дубль пошти, одночасна зміна).
