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
