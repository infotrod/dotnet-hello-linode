# Шаг 3.2. GitHub Secrets для деплоя (полочка 2)

Secrets нужны workflow’у, чтобы по SSH достучаться до Linode.  
В репозиторий они **не коммитятся** — только в настройках GitHub.

## Куда зайти

1. Открыть репозиторий на GitHub (org).
2. **Settings** → **Secrets and variables** → **Actions**.
3. **New repository secret** — три раза (по одному на каждый secret).

Нужны права admin (или maintain с доступом к secrets) на репо/org.

## Какие secrets создать

| Name             | Value                                                                                                          |
| ---------------- | -------------------------------------------------------------------------------------------------------------- |
| `LINODE_SSH_KEY` | весь **private** key CI (файл `linode-github-actions`), включая строки `-----BEGIN …-----` и `-----END …-----` |
| `LINODE_HOST`    | публичный IPv4 Linode (`YOUR_LINODE_IP`)                                                                       |
| `LINODE_USER`    | `root` (пока деплоим под root)                                                                                 |

Реальные значения IP/путь к ключу — в локальных заметках вне репо.

## Как скопировать private key в буфер (macOS)

Из папки, где лежит ключ (вне git):

```bash
# весь файл целиком, с BEGIN/END
pbcopy < ./linode-github-actions

# проверка, что в буфере похоже на ключ (не печатает секрет целиком)
pbpaste | head -n 1
pbpaste | tail -n 1
```

Ожидаемо первая/последняя строки вида:

```text
-----BEGIN OPENSSH PRIVATE KEY-----
...
-----END OPENSSH PRIVATE KEY-----
```

Потом в GitHub: New secret → Name `LINODE_SSH_KEY` → вставить → Add secret.

Для `LINODE_HOST` / `LINODE_USER` — просто текст, без пробелов и кавычек.

## Проверка, что secrets на месте

На странице Actions secrets должны быть имена:

- `LINODE_SSH_KEY`
- `LINODE_HOST`
- `LINODE_USER`

Значения GitHub **больше не показывает** (только обновить/удалить) — это нормально.

## Важно

- В secret — **private** key, не `.pub`.
- Не коммить ключ и не вставлять его в Issues/PR.
- После утечки — сразу ротировать: новый ключ, убрать старый из `authorized_keys`, обновить secret.

## Следующая полочка

→ [`03_03_firewall.md`](03_03_firewall.md)
