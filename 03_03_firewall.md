# Шаг 3.3. Firewall для CI (полочка 3)

GitHub Actions ходит на Linode **с разных IP** (пул runner’ов).  
Если SSH разрешён только с твоего домашнего IP — деплой из CI упадёт на `Permission denied` / timeout.

Нужны два слоя: **UFW на ОС** и (если включён) **Linode Cloud Firewall**.

## 1. UFW на сервере

Проверка по SSH:

```bash
ssh infotrod-linode 'ufw status verbose'
```

Для CI достаточно:

| Port               | Action | From                  |
| ------------------ | ------ | --------------------- |
| `22/tcp` (OpenSSH) | ALLOW  | Anywhere              |
| `80/tcp`           | ALLOW  | Anywhere              |
| `443/tcp`          | ALLOW  | Anywhere (на будущее) |

Если `22` ограничен конкретным IP — для Actions так нельзя (без self-hosted runner или постоянного allowlist CIDR GitHub, что неудобно).

Проверка снаружи (с Mac):

```bash
nc -z -w 3 YOUR_LINODE_IP 22 && echo 'ssh_port_open'
curl -s -o /dev/null -w "%{http_code}\n" http://YOUR_LINODE_IP/api/shoppinglists
```

## 2. Linode Cloud Firewall (портал)

Cloud Manager → **Firewalls** → firewall, привязанный к Linode → **Inbound Rules**.

Для учебного деплоя через Actions:

| Label | Protocol | Ports | Sources                                             |
| ----- | -------- | ----- | --------------------------------------------------- |
| SSH   | TCP      | 22    | `All IPv4` / `0.0.0.0/0` (и IPv6 при необходимости) |
| HTTP  | TCP      | 80    | All                                                 |
| HTTPS | TCP      | 443   | All                                                 |

Если Source для SSH = только твой IP — GitHub Actions не подключится.  
Для продакшена позже можно сузить (отдельный user, fail2ban, VPN) — сейчас цель: CI должен пройти.

## 3. Чеклист полочки 3

- [ ] UFW: `22/tcp` ALLOW from Anywhere  
- [ ] Cloud Firewall: inbound SSH не ограничен одним личным IP  
- [ ] `nc`/`ssh` на `:22` с машины вне «белого списка» (или просто с Mac, если Cloud Firewall = All)  
- [ ] API на `:80` отвечает  

## Следующая полочка

→ [`03_04_github-actions-workflow.md`](03_04_github-actions-workflow.md)
