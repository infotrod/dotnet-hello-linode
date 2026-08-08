# Шаг 3.1. CI deploy key (полочка 1)

Отдельный SSH-ключ для GitHub Actions → Linode.  
**Private key в git не класть** — только `.pub` попадает на сервер в `authorized_keys`.

## Файлы (локально, вне репозитория)

| Файл                        | Что                                                      |
| --------------------------- | -------------------------------------------------------- |
| `linode-github-actions`     | **private** key → потом в GitHub Secret `LINODE_SSH_KEY` |
| `linode-github-actions.pub` | public key → в `~/.ssh/authorized_keys` на Linode        |

Comment ключа: `github-actions-dotnet-hello-linode`  
Fingerprint: `SHA256:2BD06Luc4ioxF+yxj0mBUN7ditu4B9xvJ2nUipfODi4`

## Как pubkey физически попал на Linode

Ключ генерили локально. На сервер уехала **только** строка из `.pub` — она дописалась в
`~/.ssh/authorized_keys` у deploy-пользователя (у нас — `root`). Private key на Linode не копировали.

### 1. Генерация

Храните пару ключей **вне git** (отдельная локальная папка или `~/.ssh/`).

```bash
ssh-keygen -t ed25519 \
  -C "github-actions-dotnet-hello-linode" \
  -f ./linode-github-actions \
  -N ""

chmod 600 ./linode-github-actions
chmod 644 ./linode-github-actions.pub
```

### 2. Копирование pubkey на сервер

Дописали строку из `.pub` в `authorized_keys` по уже работающему SSH
(alias вроде `infotrod-linode` из `~/.ssh/config` → `root@YOUR_LINODE_IP` с личным ключом):

```bash
PUB=$(cat ./linode-github-actions.pub)

ssh infotrod-linode "mkdir -p ~/.ssh && chmod 700 ~/.ssh && \
  touch ~/.ssh/authorized_keys && chmod 600 ~/.ssh/authorized_keys && \
  grep -qxF '$PUB' ~/.ssh/authorized_keys || echo '$PUB' >> ~/.ssh/authorized_keys"
```

Что происходит:
1. локально читаем одну строку из `.pub`;
2. логинимся на Linode **личным** ключом (`infotrod-linode`);
3. на сервере создаём `~/.ssh` при необходимости;
4. если такой строки ещё нет — `echo … >> authorized_keys`.

### 3. Проверка, что новый ключ пускает

```bash
ssh -o IdentitiesOnly=yes \
  -i ./linode-github-actions \
  root@YOUR_LINODE_IP \
  'echo OK_CI_KEY; whoami'
```

Ожидаемо: `OK_CI_KEY` / `root`.

Проверить, что строка на сервере есть:

```bash
ssh infotrod-linode 'grep github-actions-dotnet-hello-linode ~/.ssh/authorized_keys'
```

## Следующая полочка

→ [`03_02_github-secrets.md`](03_02_github-secrets.md)
