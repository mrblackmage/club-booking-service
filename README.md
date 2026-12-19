# Сервис бронирования компьютерного клуба

**Тема:** Сервис бронирования компьютерного клуба
**Студент:** Артём Курьянов

## Описание
Микросервисный облачный сервис для сети компьютерных клубов: бронирование
мест, управление сессиями, внутренние кошельки, мобильное приложение для
игроков, веб-админка для персонала и интеграция с локальным оборудованием клуба.

## Структура репозитория
club-booking-service/
├── .dockerignore
├── .gitignore
├── Dockerfile                  # Multi-stage build для API
├── docker-compose.yml          # API + PostgreSQL + volume db_data
├── README.md                   # Этот файл
├── REPORT.md                   # Отчёт по Docker Compose (текстовые выводы)
├── api-plan.md
├── project-notes.md
├── git-conflict.md             # Описание разрешённого конфликта
├── git-network.png             # Граф веток (Git)
├── architecture.drawio         # Исходник схем C4
├── architecture.md             # Описание архитектуры
├── architecture-1.png          # C4 Level 1 — Context
├── architecture-2.png          # C4 Level 2 — Container
├── architecture-3.png          # C4 Level 3 — Component
└── club-booking-service/
    ├── Data/AppDbContext.cs    # EF Core контекст
    ├── Models/Booking.cs       # Модель бронирования
    ├── Program.cs              # CRUD endpoints
    ├── appsettings.json        # Connection string
    └── club-booking-service.csproj

## Сущность Booking
- `Id` — уникальный идентификатор
- `SeatId` — идентификатор места (например, "VIP-01")
- `UserName` — имя пользователя
- `StartTime` / `EndTime` — время начала и окончания сессии
- `Status` — pending / active / completed / cancelled

---

## Git workflow
Минимум 3 ветки, merge в `main`, специально созданный и разрешённый конфликт.
- Ветки: `feature/api-plan`, `feature/notes`, `feature/readme-v2`
- Конфликт: одна строка описания в `README.md` изменена в `main` и `feature/readme-v2` по-разному; разрешён вручную (см. [git-conflict.md](./git-conflict.md))
- Граф веток: [git-network.png](./git-network.png)

---

## Docker (одиночный контейнер)

### Сборка образа
docker build -t club-booking:latest .

### Запуск контейнера
docker run -d -p 8080:8080 --name club-booking-app club-booking:latest

### Проверка
docker ps
curl.exe http://localhost:8080/health
docker logs club-booking-app

> Выводы команд — в [REPORT.md](./REPORT.md). Скриншоты добавляются после
> восстановления Docker Desktop на машине (проблема с WSL 2).

---

## Docker Compose (API + PostgreSQL)

### Запуск связки
docker compose up -d

### Проверка сервисов
docker compose ps
docker compose logs

### CRUD-запросы
# Создать бронь
curl.exe -X POST http://localhost:8080/bookings -H "Content-Type: application/json" -d "{\"seatId\":\"VIP-01\",\"userName\":\"player_1\",\"startTime\":\"2026-11-21T18:00:00Z\",\"endTime\":\"2026-11-21T21:00:00Z\",\"status\":\"active\"}"

# Получить все
curl.exe http://localhost:8080/bookings

# Получить одну
curl.exe http://localhost:8080/bookings/1

# Обновить
curl.exe -X PUT http://localhost:8080/bookings/1 -H "Content-Type: application/json" -d "{\"seatId\":\"VIP-01\",\"userName\":\"player_1\",\"startTime\":\"2026-11-21T18:00:00Z\",\"endTime\":\"2026-11-21T22:00:00Z\",\"status\":\"completed\"}"

# Удалить
curl.exe -X DELETE http://localhost:8080/bookings/1

### Проверка сохранения данных (volume db_data)
docker compose down
docker compose up -d
curl.exe http://localhost:8080/bookings   # данные на месте

> Текстовые выводы `docker compose ps` / `logs` / CRUD / сохранения — в
> [REPORT.md](./REPORT.md).

---

## Архитектура (C4 Model)

### Level 1 — Context: кто пользуется системой
![Context](./architecture-1.png)

### Level 2 — Container: из чего состоит система
![Container](./architecture-2.png)

### Level 3 — Component: внутренности API Service
![Component](./architecture-3.png)

**Ключевые компоненты:**
- **API Gateway (Nginx)** — единая точка входа, маршрутизация, rate limiting, SSL termination; работает на L7 (понимает URL, headers, методы, токены).
- **PostgreSQL 16** — пользователи, брони, тарифы, транзакции.
- **Redis 7** — кэш карты зала, распределённые блокировки против овербукинга, активные сессии и очередь ожидания.
- **RabbitMQ** — асинхронные события между сервисами.

**Почему Redis как дополнительный компонент:** кэш и блокировки требуют
миллисекундных ответов и структур данных (ZSET для waitlist), которые
PostgreSQL даёт слишком медленно; Memcached не поддерживает блокировки.
Полное обоснование — в [architecture.md](./architecture.md).

## Стек
.NET 19 Web API, PostgreSQL 16, Redis 7, RabbitMQ, Docker / Docker Compose.