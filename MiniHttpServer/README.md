# BANG! — первый запуск

1. Установите .NET SDK 10 и PostgreSQL с утилитой psql. Запустите службу PostgreSQL.
2. Откройте PowerShell в папке с `MiniHttpServer.sln`. Выполните команду и введите пароль пользователя PostgreSQL `postgres`.

   ```powershell
   .\database\init.ps1
   ```

   Скрипт создаст базу `orisdb_bang_local`, таблицы и категории карт. Если файла `MiniHttpServer/settings.json` ещё нет, скрипт сохранит в нём настройки подключения с паролем.

3. Запустите сервер и откройте [BANG!](http://127.0.0.1:8888/bang/).
