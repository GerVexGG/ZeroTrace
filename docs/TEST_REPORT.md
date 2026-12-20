# Фактические проверки Phase 01

На старте git status и git log подтвердили исходную базу 30da6093 без изменений отслеживаемых файлов. dotnet --list-sdks показал только 9.0.203. Node 26.13.0, npm 11.20.0. Проверки приложения ещё не запускались.

## 01 · Контракты и фикстуры

До контракта CS0246 и ENOENT. После реализации dotnet test tests/ZeroTrace.Tests -c Release --no-restore дал 2/2, в ui npm test дал 1/1. node generate.mjs --check завершился без ошибок.

## 02 · Выделение правил BCU

Добавлены AdapterTests. До модуля CS0246. Исправлены предупреждение CS0414 и список разрешённых системных сборок для Microsoft.Win32.Primitives. dotnet test tests/ZeroTrace.Tests -c Release --no-restore дал 5/5. Реальный реестр ещё не читался.

## 03 · Чтение регистраций Windows

До реализации CS0246 для ICatalog. dotnet test tests/ZeroTrace.Tests -c Release --no-restore --logger «console;verbosity=detailed» дал 8/8. Чтение этой Windows дало 343 регистрации, 236 совпадений MSI, 0 пропусков. Это снимок одной машины, отдельной VM не было.

## 04 · Процессы и окно

До реализации отсутствовал Main (CS5001). dotnet build -c Release --no-restore дал 0 ошибок и предупреждений. dotnet test tests/ZeroTrace.Tests -c Release --no-build дал 13/13, включая реальный запуск процесса чтения, проверку порядка, отмены тестовой сессии, сбоя и отказа чужому origin. Окно ещё без web-ресурсов.

## 05а · Логика списка и клиентского моста

До модуля catalog.ts npm test завершился ERR_MODULE_NOT_FOUND. Теперь 3/3, включая поиск и сортировку 10 000 синтетических записей. Это проверка логики, не измерение задержки в окне.

## 05б · Реализованы семь экранов и локальная сборка UI

После прерывания из-за лимита автоматического согласования повторены npm run typecheck, npm test (3/3), npm run build и node tests/window.mjs. Все прошли. В автономном Chrome проверены 7 экранов на 6 размерах от 640×440 до 1920×1080. В этом прогоне p95 на 30 вводах при 10 000 строках составил 12,3 мс. Снимки в zero-trace/artifacts/screenshots/.

## 06 · Проверена публикация и реальное окно

До публикации получен ENOENT, затем исправлен разбор uiAccess в тесте. dotnet restore --locked-mode, dotnet publish desktop/ZeroTrace.Desktop -c Release --no-restore -o artifacts/ZeroTrace, node --test tests/acceptance/package.test.mjs (2/2). В Windows UI Automation исправлено ожидание ненулевого дескриптора и раздельных текстовых узлов. Повторный powershell.exe -NoProfile -File tests/acceptance/WindowSmoke.ps1 подтвердил 4/4 элемента и 343 регистрации за 3139 мс, рабочий набор хоста 119721984 байт (без процессов WebView).

## 07 · Исправлены отмена зависшего чтения, фокус и неполные данные

Новый CancelHungHandshake сначала завершался EndOfStreamException через 10 с, после исправления пройден примерно за 3 с. Команда dotnet build ZeroTrace.slnx -c Release --no-restore дала 0 ошибок и предупреждений, dotnet test tests/ZeroTrace.Tests -c Release --no-build — 15/15. Проверка фокуса до исправления завершалась тайм-аутом. Повторные node generate.mjs --check, npm run typecheck, npm test (3/3), npm run build и node tests/window.mjs прошли. p95 10,9 мс в Chrome.
