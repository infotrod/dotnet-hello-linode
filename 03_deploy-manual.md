# Шаг 3. Ручной деплой на Linode (rsync / scp)

Скопировать опубликованный билд на сервер, поднять как systemd-сервис за nginx.

Сервер: `infotrod-linode` → `root@YOUR_LINODE_IP`  
Путь на сервере: `/var/www/shopping-api`  
Публичный URL: http://YOUR_LINODE_IP/api/shoppinglists

## Что уже должно быть на Linode

Из `01_сервер.md`:

- Ubuntu 24.04
- `aspnetcore-runtime-8.0` (`dotnet --list-runtimes`)
- nginx
- папка `/var/www/shopping-api`
- SSH: `ssh infotrod-linode`

## 1. Publish локально

На Mac:

```bash
cd portfolio/apis/dotnet-hello-linode

dotnet publish ShoppingApi/ShoppingApi.csproj -c Release -o ./publish
```

Получится framework-dependent билд (нужен runtime на сервере — он уже есть).  
Папка `publish/` в `.gitignore`.

## 2. Скопировать на сервер

Предпочтительно `rsync` (умеет `--delete` и докачку):

```bash
rsync -avz --delete ./publish/ infotrod-linode:/var/www/shopping-api/
```

Альтернатива `scp`:

```bash
scp -r ./publish/* infotrod-linode:/var/www/shopping-api/
```

После копирования — права для SQLite (сервис пишет `shopping.db` в эту папку):

```bash
ssh infotrod-linode 'chown -R www-data:www-data /var/www/shopping-api'
```

## 3. systemd-сервис (один раз)

На сервере файл `/etc/systemd/system/shopping-api.service`:

```ini
[Unit]
Description=ShoppingApi ASP.NET Core
After=network.target

[Service]
WorkingDirectory=/var/www/shopping-api
ExecStart=/usr/bin/dotnet /var/www/shopping-api/ShoppingApi.dll
Restart=always
RestartSec=5
KillSignal=SIGINT
SyslogIdentifier=shopping-api
User=www-data
Group=www-data
Environment=ASPNETCORE_ENVIRONMENT=Production
Environment=ASPNETCORE_URLS=http://127.0.0.1:5000
Environment=DOTNET_PRINT_TELEMETRY_MESSAGE=false

[Install]
WantedBy=multi-user.target
```

Включить и запустить:

```bash
sudo systemctl daemon-reload
sudo systemctl enable --now shopping-api
sudo systemctl status shopping-api
```

Kestrel слушает только `127.0.0.1:5000` (снаружи не торчит).

## 4. nginx reverse proxy (один раз)

`/etc/nginx/sites-available/shopping-api`:

```nginx
server {
    listen 80 default_server;
    listen [::]:80 default_server;
    server_name _;

    location / {
        proxy_pass         http://127.0.0.1:5000;
        proxy_http_version 1.1;
        proxy_set_header   Host $host;
        proxy_set_header   X-Real-IP $remote_addr;
        proxy_set_header   X-Forwarded-For $proxy_add_x_forwarded_for;
        proxy_set_header   X-Forwarded-Proto $scheme;
    }
}
```

Активировать:

```bash
sudo rm -f /etc/nginx/sites-enabled/default
sudo ln -sfn /etc/nginx/sites-available/shopping-api /etc/nginx/sites-enabled/shopping-api
sudo nginx -t
sudo systemctl reload nginx
```

## 5. Повторный деплой (когда меняешь код)

```bash
cd portfolio/apis/dotnet-hello-linode
dotnet publish ShoppingApi/ShoppingApi.csproj -c Release -o ./publish
rsync -avz --delete ./publish/ infotrod-linode:/var/www/shopping-api/
ssh infotrod-linode 'chown -R www-data:www-data /var/www/shopping-api && systemctl restart shopping-api'
```

`--delete` убирает на сервере файлы, которых больше нет в `publish/`.  
SQLite `shopping.db` rsync не трогает, если её нет в локальном `publish/` (и не должна быть).

## 6. Проверка

На сервере:

```bash
systemctl status shopping-api
journalctl -u shopping-api -f
curl -s http://127.0.0.1:5000/api/shoppinglists
curl -s http://127.0.0.1/api/shoppinglists
```

С локальной машины:

```bash
curl -s http://YOUR_LINODE_IP/api/shoppinglists

curl -s -X POST http://YOUR_LINODE_IP/api/shoppinglists \
  -H 'Content-Type: application/json' \
  -d '{"name":"From Linode","items":["tea","sugar"]}'
```

### Swagger на Linode

На сервере Swagger **не открывается**. В `Program.cs` он включён только при `Development`, а systemd стартует с `ASPNETCORE_ENVIRONMENT=Production`.

- локально: http://localhost:5080/swagger  
- на Linode: только API, например http://YOUR_LINODE_IP/api/shoppinglists  

## 7. Как посмотреть SQLite на сервере

БД — обычный файл: `/var/www/shopping-api/shopping.db`.  
SQLite **не слушает сеть** (нет host:port как у Postgres), поэтому DBeaver «напрямую на Linode» не подключается.

Приложение при этом с базой работает и без CLI: EF использует встроенную библиотеку из NuGet.  
Консольный клиент `sqlite3` на сервере **по умолчанию не установлен**.

### Вариант A — CLI по SSH (сервер headless, GUI не нужен)

`sqlite3` — текстовый клиент в терминале, не окно. Работает в SSH-сессии.

Установить один раз:

```bash
sudo apt update && sudo apt install -y sqlite3
sqlite3 --version
```

Открыть базу от пользователя сервиса (владелец файлов — `www-data`):

```bash
sudo -u www-data sqlite3 /var/www/shopping-api/shopping.db
```

Внутри `sqlite>`:

```sql
.tables
SELECT * FROM ShoppingLists;
.quit
```

Что делают команды:

| Команда                 | Смысл                                           |
| ----------------------- | ----------------------------------------------- |
| `sudo -u www-data`      | запуск от пользователя сервиса (права на `.db`) |
| `sqlite3 …/shopping.db` | открыть файл БД в интерактивной оболочке        |
| `.tables`               | список таблиц (meta-команда sqlite3, не SQL)    |

### Вариант B — скопировать файл и открыть в DBeaver на Mac

DBeaver ставится и запускается **локально**, не на Linode.

Надёжный снимок (учитывая WAL):

```bash
ssh infotrod-linode "cd /var/www/shopping-api && sqlite3 shopping.db \".backup '/tmp/shopping-backup.db'\""
scp infotrod-linode:/tmp/shopping-backup.db ./shopping.linode.db
```

Если `sqlite3` ещё не ставил — можно просто скопировать файлы (лучше при остановленном сервисе или вместе с `-wal`/`-shm`):

```bash
scp infotrod-linode:/var/www/shopping-api/shopping.db ./shopping.linode.db
```

Дальше в DBeaver: New Connection → SQLite → путь к `shopping.linode.db`.

### Вариант C — через API

```bash
curl -s http://YOUR_LINODE_IP/api/shoppinglists
```

## Схема

```text
Internet :80
    → nginx          (публичный вход)
        → 127.0.0.1:5000 (Kestrel / shopping-api.service)
            → SQLite: /var/www/shopping-api/shopping.db
```

nginx принимает запросы снаружи и проксирует на Kestrel; Kestrel наружу не торчит.

## Краткий словарь

| Термин    | Зачем здесь                                                                 |
| --------- | --------------------------------------------------------------------------- |
| `rsync`   | умное копирование `publish/` на сервер (только изменения, опция `--delete`) |
| `systemd` | держит API как фон-сервис, рестарт при падении, автозапуск после reboot     |
| `nginx`   | reverse proxy на `:80` → Kestrel `:5000`                                    |
| `Kestrel` | веб-сервер ASP.NET Core                                                     |
| `sqlite3` | опциональный CLI для просмотра файла БД по SSH                              |

## Чеклист

- [x] `dotnet publish` → `./publish`
- [x] `rsync` на `/var/www/shopping-api`
- [x] systemd `shopping-api` (enabled, running)
- [x] nginx proxy на `:80` → `:5000`
- [x] `GET/POST http://YOUR_LINODE_IP/api/shoppinglists` работает
- [ ] (опционально) `apt install sqlite3` для просмотра БД по SSH

Дальше: CI deploy key → [`03_01_ci-deploy-key.md`](03_01_ci-deploy-key.md), затем GitHub Actions.
