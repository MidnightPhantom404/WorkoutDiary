# Дневник тренировок

Зачётная работа по дисциплине «Клиент-серверная разработка на C#».

## Тема
Вариант 18 — Дневник тренировок: хранение упражнений и подходов, подсчёт тренировочного объёма.

## Стек
- C# / .NET 8
- ASP.NET Core Web API (контроллеры) + TCP-сервер (TcpListener, порт 9000)
- PostgreSQL + Npgsql (ADO.NET, параметризованные SQL-запросы)
- Консольный клиент (`DiaryClient`) с `HttpClient` и `TcpClient`

## Структура решения
- `Server/` — Web API + TCP-сервер + работа с БД
- `DiaryClient/` — консольный клиент
- `init.sql` — SQL-скрипт создания таблиц

## Запуск

1. Создать БД `workout` в PostgreSQL и применить `init.sql`:
   ```
   CREATE DATABASE workout;
   \c workout
   \i init.sql
   ```
2. В `Server/Db.cs` проверить строку подключения (пароль postgres).
3. Открыть `Server.sln` в Visual Studio 2022.
4. Правый клик по решению → **Настроить запускаемые проекты** → **Несколько запускаемых проектов**: `Server` — Запуск, `DiaryClient` — Запуск.
5. Нажать **F5**.

## HTTP-эндпоинты
- `GET  /api/exercises` — список упражнений
- `POST /api/exercises` — добавить упражнение
- `GET  /api/sets` — история подходов
- `POST /api/sets` — записать подход

## TCP
Порт 9000, JSON-пакет `{"type":"WorkoutVolume","data":{"exerciseId":1,"from":"...","to":"..."}}`.
Ответ: `{"success":true,"data":{"exercise":"Жим лёжа","setsCount":2,"totalVolume":400},"error":null}`.

## Проверка
1. Добавить упражнение «Жим лёжа».
2. Записать два подхода: 10 повторений × 20 кг.
3. TCP-запрос объёма за сегодня → 400 кг.

## Автор
MidnightPhantom404
