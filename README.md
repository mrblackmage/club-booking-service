# Сервис бронирования компьютерного клуба

**Тема:** Сервис бронирования компьютерного клуба  
**Студент:** Артём Курьянов

## Описание системы

Микросервисный облачный сервис для сети компьютерных клубов. Игрок через API (за nginx-шлюзом) создаёт пользователя, бронирует место; сервис брони проверяет пользователя через user-service и отправляет уведомление через notification-service. Данные хранятся в PostgreSQL, кэш — в Redis.

## Архитектура (C4 Model)

### Level 1 — Context: кто пользуется системой
![Context](./docs/architecture-1-context.png)

### Level 2 — Container: из чего состоит система
![Container](./docs/architecture-2-container.png)

### Level 3 — Component: внутренности booking-service
![Component](./docs/architecture-3-component.png)

**Ключевые компоненты:**
- **API Gateway (Nginx)** — единая точка входа, маршрутизация, rate limiting, SSL termination; работает на L7 (понимает URL, headers, методы, токены).
- **PostgreSQL 16** — пользователи, брони, тарифы, транзакции.
- **Redis 7** — кэш броней, распределённые блокировки против овербукинга.
- **RabbitMQ** — асинхронные события между сервисами (в архитектуре, в коде — HTTP).

**Почему Redis как дополнительный компонент:** кэш и блокировки требуют миллисекундных ответов и структур данных (ZSET для waitlist), которые PostgreSQL даёт слишком медленно; Memcached не поддерживает блокировки. Полное обоснование — в [architecture.md](./docs/architecture.md).

## Структура репозитория

```
club-booking-service/
├── docker-compose.yml          # Запуск всего стека
├── README.md                   # Этот файл
├── REPORT.md                   # Отчёт по Docker Compose
├── api-plan.md
├── project-notes.md
├── git-conflict.md             # Описание разрешённого конфликта
├── git-network.png             # Граф веток (Git)
├── docs/
│   ├── architecture.drawio     # Исходник схем C4
│   ├── architecture.md         # Описание архитектуры
│   ├── architecture-1-context.png
│   ├── architecture-2-container.png
│   └── architecture-3-component.png
├── api-examples/
│   └── requests.http           # Примеры запросов
├── screenshots/                # Скриншоты для сдачи
├── gateway/
│   ├── Dockerfile
│   └── nginx.conf
└── services/
    ├── club-booking-service/   # Брони (ядро, CRUD, HTTP-вызовы)
    ├── user-service/           # Пользователи
    └── notification-service/   # Имитация push-уведомлений (логи)
```

## Список сервисов

| Сервис | Роль | Порт (внутр.) |
|--------|------|---------------|
| gateway (nginx) | единая точка входа, L7-роутинг | 80 → 8080 |
| user-service (.NET 10) | пользователи, CRUD | 8080 |
| booking-service (.NET 10) | брони, HTTP-вызовы к другим сервисам, кэш Redis | 8080 |
| notification-service (.NET 10) | имитация push (пишет в логи) | 8080 |
| db (PostgreSQL 16) | одна база на систему, volume `db_data` | 5432 |
| redis (Redis 7) | кэш броней, volume `redis_data` | 6379 |

## Взаимодействие сервисов

```
Client → API Gateway (nginx, L7)
           ├─ /users       → user-service
           ├─ /bookings    → booking-service
           └─ /notifications → notification-service

booking-service → user-service        [HTTP GET /users/{id}]   проверка пользователя
booking-service → notification-service [HTTP POST /notifications] отправка уведомления
booking-service → Redis               [TCP 6379]               кэш брони
booking-service → PostgreSQL          [SQL 5432]               сохранение брони
```

## Сущности

### Booking
- `Id` — уникальный идентификатор
- `UserId` — внешний ключ на пользователя (user-service)
- `SeatId` — идентификатор места (например, "VIP-01")
- `StartTime` / `EndTime` — время начала и окончания сессии
- `Status` — pending / active / completed / cancelled

### User
- `Id` — уникальный идентификатор
- `Name` — имя
- `Phone` — телефон

## Git workflow

Минимум 3 ветки, merge в `main`, специально созданный и разрешённый конфликт.
- Ветки: `feature/api-plan`, `feature/notes`, `feature/readme-v2`
- Конфликт: одна строка описания в `README.md` изменена в `main` и `feature/readme-v2` по-разному; разрешён вручную (см. [git-conflict.md](./git-conflict.md))
- Граф веток: [git-network.png](./git-network.png)

## Запуск системы

### Сборка и запуск всего стека

```bash
docker compose up -d --build
```

### Проверка контейнеров

```bash
docker compose ps
```

Должно быть 6 контейнеров: `club-booking-db`, `club-booking-redis`, `user-service`, `notification-service`, `booking-service`, `api-gateway`.

### Логи сервисов

```bash
docker compose logs
```

В логах видно реальное межсервисное взаимодействие: `Checked user`, `Booking created`, `PUSH sent`.

## Минимальный сценарий использования

### 1. Создать пользователя

```powershell
Invoke-RestMethod -Uri http://localhost:8080/users -Method POST -ContentType "application/json" -Body '{"name":"player_1","phone":"+79001112233"}'
```

**Ожидаемый ответ:**
```json
{"id":1,"name":"player_1","phone":"+79001112233"}
```

### 2. Создать бронь

Этот запрос запускает цепочку: `booking-service` → проверка пользователя в `user-service` → сохранение в PostgreSQL → отправка уведомления в `notification-service`.

```powershell
Invoke-RestMethod -Uri http://localhost:8080/bookings -Method POST -ContentType "application/json" -Body '{"userId":1,"seatId":"VIP-01","startTime":"2026-11-21T18:00:00Z","endTime":"2026-11-21T21:00:00Z","status":"active"}'
```

**Ожидаемый ответ:**
```json
{"id":1,"userId":1,"seatId":"VIP-01","startTime":"2026-11-21T18:00:00Z","endTime":"2026-11-21T21:00:00Z","status":"active"}
```

### 3. Получить все брони

```powershell
Invoke-RestMethod -Uri http://localhost:8080/bookings
```

### 4. Проверка сохранения данных (volume `db_data`)

```bash
docker compose down
docker compose up -d
Invoke-RestMethod -Uri http://localhost:8080/bookings
```

Данные должны вернуться после перезапуска — это доказывает работу volume `db_data`.

### 5. Остановка

```bash
docker compose down
```

## Скриншоты для сдачи

- [docker compose ps](./screenshots/01-compose-ps.png) — 6 запущенных контейнеров
- [docker compose logs](./screenshots/02-compose-logs.png) — межсервисное взаимодействие
- [CRUD-сценарий](./screenshots/03-crud.png) — создание пользователя и брони
- [Сохранение данных](./screenshots/04-persistence.png) — данные переживают перезапуск

## Стек

.NET 10 Web API, EF Core + Npgsql, StackExchange.Redis, PostgreSQL 16, Redis 7, Nginx, Docker Compose.