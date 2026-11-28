# Wiki по настольной игре «Взрывные котята»

Веб-сервер на C# (`HttpListener`) с собственной ORM и шаблонизатором.
Каталог карт, страницы карт, FAQ, обратная связь и админ-панель с CRUD.

## Технологии
- **Backend:** C# (.NET 10), `HttpListener`.
- **База данных:** PostgreSQL 15.
- **ORM:** собственная реализация (`MiniHttpServer.ORM`).
- **Шаблонизатор:** собственная реализация (`MiniHttpServer.HtmlTemplating`).
- **Frontend:** HTML, CSS, чистый JS. WYSIWYG-редактор — Quill (CDN).
- **Контейнеризация:** Docker / Docker Compose.


## Запуск через Docker
1. Убедитесь, что Docker Desktop запущен.
2. В корне проекта (где лежит `compose.yaml`) выполните в командной строке:
   docker compose up --build
3. Дождитесь, пока оба контейнера (db и app) запустятся. PostgreSQL при первом старте автоматически выполнит MyHttpServer/database.sql — таблицы создадутся.
4. Откройте: http://127.0.0.1:8888/home/index


## Запуск вручную (Rider / Visual Studio / dotnet run)
1. Подготовка базы данных
Установите PostgreSQL и создайте базу exploding_kittens:
Выполните скрипт MyHttpServer/database.sql в pgAdmin (или через psql):
psql -U postgres -d exploding_kittens -f MyHttpServer/database.sql
2. Настройка settings.json
Откройте MyHttpServer/settings.json и укажите актуальную строку подключения
3. Запуск (Rider / Visual Studio):
Откройте решение, выберите проект MyHttpServer как стартовый, нажмите Run.
Через CLI:
cd MyHttpServer
dotnet run
4. Проверка
Откройте http://127.0.0.1:8888/home/index. Должен открыться каталог карт.

Доступ в административную панель
URL: http://127.0.0.1:8888/auth/login

### Доступ в административную панель
Логин: admin
Пароль: 1234


## Функционал
- Каталог карт (динамическая загрузка из БД).
- Страница карты с подробным описанием (WYSIWYG-форматирование).
- Форма обратной связи (AJAX, валидация с регулярными выражениями, ограничение символов).
- Административная панель (авторизация, CRUD для карточек, загрузка изображений).
- Поиск по картам (JS).
