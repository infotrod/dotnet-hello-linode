# Шаг 3.4. GitHub Actions workflow (полочка 4)

Автодеплой: push в `main` (или ручной запуск) → publish → rsync на Linode → restart `shopping-api`.

Файл: [`.github/workflows/deploy.yml`](.github/workflows/deploy.yml)

## Что делает pipeline

```text
GitHub Actions (ubuntu-latest)
  1. checkout репо
  2. setup .NET 8
  3. dotnet publish → ./publish
  4. SSH-ключ из secret LINODE_SSH_KEY
  5. rsync ./publish/ → USER@HOST:/var/www/shopping-api/
  6. chown www-data + systemctl restart shopping-api
  7. curl GET /api/shoppinglists (ожидаем успех)
```

Те же шаги, что ручной деплой в [`03_deploy-manual.md`](03_deploy-manual.md), только на runner’е.

## Триггеры

| Событие             | Когда                                      |
| ------------------- | ------------------------------------------ |
| `push` → `main`     | каждый пуш в main                          |
| `workflow_dispatch` | кнопка **Run workflow** в GitHub → Actions |

## Нужные Repository secrets

Из [`03_02_github-secrets.md`](03_02_github-secrets.md):

- `LINODE_SSH_KEY`
- `LINODE_HOST`
- `LINODE_USER`

## Как прогнать после коммита файла

1. Закоммитить и запушить `.github/workflows/deploy.yml` (+ доки, если нужно).
2. GitHub → **Actions** → workflow **Deploy to Linode**.
3. Либо дождаться run от push, либо **Run workflow**.
4. Открыть лог job’а: Publish / Rsync / Restart / Verify должны быть зелёные.

Проверка с Mac:

```bash
curl -s http://YOUR_LINODE_IP/api/shoppinglists
```

## Типичные ошибки

**`Permission denied (publickey)`**  
secret = **private** key; pubkey на сервере в `authorized_keys`.

**timeout / no route на :22**  
firewall (полочка 3): SSH с Anywhere.

**`kex_exchange_identification` / `Connection reset by peer` на :22**  
Часто перегруз `sshd` от интернет-брутфорса (`MaxStartups`).  
Сначала **Re-run** workflow. Смягчает: `PasswordAuthentication no` (см. `01_сервер.md` §7), позже fail2ban.

**`curl` verify упал**  
Сервис не поднялся: `ssh … 'journalctl -u shopping-api -n 50'`.

**rsync затирает `shopping.db`**  
Ожидаемо при `--delete`: `.db` нет в `publish/`, файл на сервере удаляется.  
Для учебного деплоя ок (видно, что выкатилось).  
Иначе — `--exclude '*.db*'` или БД вне `/var/www/shopping-api`.

## Прогон

- Первый run после добавления workflow мог упасть на rsync (`Connection reset`) под шумом сканеров.
- **Re-run** того же workflow — успех: publish → rsync → restart → verify.
- После отключения парольного SSH боты всё ещё стучатся, но паролем уже не войдут.

## Следующая полочка

По желанию: fail2ban / отдельный user `deploy` / БД вне каталога деплоя.
