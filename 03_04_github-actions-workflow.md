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

| Симптом                         | Что проверить                                                                                  |
| ------------------------------- | ---------------------------------------------------------------------------------------------- |
| `Permission denied (publickey)` | secret = **private** key; pubkey на сервере в `authorized_keys`                                |
| timeout / no route на :22       | firewall (полочка 3): SSH с Anywhere                                                           |
| `curl` verify упал              | сервис не поднялся: `ssh … 'journalctl -u shopping-api -n 50'`                                 |
| rsync удалил `shopping.db`      | не должно: `.db` нет в `publish/`; если случилось — смотри `--delete` и лишние файлы в publish |

## Следующая полочка

Прогон pipeline + фиксация результата в доке (полочка 5/6).
