# Шаг 2. Создание API (ASP.NET Core 8 + EF Core + SQLite)

Что сделали по пунктам ТЗ 2–4: модель `ShoppingList`, EF/SQLite, полный CRUD.

## 1. Scaffold проекта

```bash
cd portfolio/apis/dotnet-hello-linode

dotnet new webapi -n ShoppingApi -o ShoppingApi --framework net8.0
dotnet new sln -n ShoppingApi --format sln
dotnet sln ShoppingApi.sln add ShoppingApi/ShoppingApi.csproj

dotnet add ShoppingApi package Microsoft.EntityFrameworkCore.Sqlite --version 8.0.11
dotnet add ShoppingApi package Microsoft.EntityFrameworkCore.Design --version 8.0.11
```

Target: `net8.0`. Swagger уже в шаблоне.

## 2. Структура

```
dotnet-hello-linode/
├── ShoppingApi.sln
├── .gitignore
└── ShoppingApi/
    ├── Controllers/ShoppingListsController.cs   # CRUD
    ├── Models/
    │   ├── ShoppingList.cs                      # сущность
    │   ├── CreateShoppingListRequest.cs         # DTO create
    │   └── UpdateShoppingListRequest.cs         # DTO update
    ├── Data/
    │   ├── AppDbContext.cs
    │   └── Migrations/                          # InitialCreate
    ├── Program.cs
    ├── appsettings.json                         # SQLite: shopping.db
    ├── appsettings.Development.json             # SQLite: shopping.dev.db
    ├── ShoppingApi.http                         # REST-сценарии
    └── Properties/launchSettings.json           # http://localhost:5080
```

## 3. Модель

`ShoppingList`:

| Поле        | Тип            | Назначение        |
| ----------- | -------------- | ----------------- |
| `Id`        | `int`          | PK                |
| `Name`      | `string`       | название списка   |
| `Items`     | `List<string>` | позиции (JSON в SQLite) |
| `CreatedAt` | `DateTime`     | UTC при создании  |
| `UpdatedAt` | `DateTime`     | UTC при изменении |

Create/Update идут через отдельные DTO (`Name` + `Items`), даты выставляет сервер.

## 4. EF Core + SQLite

- Connection string: `Data Source=shopping.db` (в Dev — `shopping.dev.db`).
- `AppDbContext` с `DbSet<ShoppingList>`.
- При старте: `db.Database.Migrate()` — применяет миграции автоматически.
- Миграция:

```bash
dotnet tool install --global dotnet-ef --version 8.0.11   # один раз
export PATH="$PATH:$HOME/.dotnet/tools"

dotnet ef migrations add InitialCreate \
  --project ShoppingApi/ShoppingApi.csproj \
  --output-dir Data/Migrations
```

`*.db` в `.gitignore` — локальная БД в репозиторий не попадает.

## 5. CRUD API

Базовый путь: `/api/shoppinglists`

| Метод    | URL      | Результат                          |
| -------- | -------- | ---------------------------------- |
| `GET`    | `/`      | все списки (по `UpdatedAt` desc)   |
| `GET`    | `/{id}`  | один список или `404`              |
| `POST`   | `/`      | создать → `201` + Location         |
| `PUT`    | `/{id}`  | обновить или `404`                 |
| `DELETE` | `/{id}`  | удалить → `204` или `404`          |

Контроллер: controllers + `CancellationToken` в async-методах (отмена запроса клиента пробрасывается в EF).

## 6. Program.cs (суть)

1. `AddControllers` + Swagger.
2. `AddDbContext` → SQLite.
3. `Migrate()` при старте.
4. Swagger только в Development.
5. `MapControllers()` — без HTTPS redirection (удобнее для локального http и будущего reverse proxy).

## 7. Запуск и проверка

```bash
cd portfolio/apis/dotnet-hello-linode
dotnet run --project ShoppingApi --launch-profile http
```

- Swagger UI: http://localhost:5080/swagger  
- REST Client / `.http`: `ShoppingApi/ShoppingApi.http`  
- curl (пример create):

```bash
curl -s -X POST http://localhost:5080/api/shoppinglists \
  -H 'Content-Type: application/json' \
  -d '{"name":"Weekly groceries","items":["milk","bread","eggs"]}'
```

Если `address already in use` на `5080` — старый процесс ещё слушает порт:

```bash
lsof -nP -iTCP:5080 -sTCP:LISTEN
kill <PID>
```

## 8. Чеклист шага

- [x] ASP.NET Core 8 Web API  
- [x] Модель `ShoppingList` (Name, Items, CreatedAt, UpdatedAt)  
- [x] EF Core + SQLite  
- [x] Миграции + авто-применение при старте  
- [x] Полный CRUD  
- [x] Локальный запуск + проверка curl / `.http`  

Дальше по ТЗ: деплой на Linode (GitHub Actions и ручной SFTP/scp).
