# Фактические проверки Phase 01

На старте git status и git log подтвердили исходную базу 30da6093 без изменений отслеживаемых файлов. dotnet --list-sdks показал только 9.0.203. Node 26.13.0, npm 11.20.0. Проверки приложения ещё не запускались.

## 01 · Контракты и фикстуры

До контракта CS0246 и ENOENT. После реализации dotnet test tests/ZeroTrace.Tests -c Release --no-restore дал 2/2, в ui npm test дал 1/1. node generate.mjs --check завершился без ошибок.

## 02 · Выделение правил BCU

Добавлены AdapterTests. До модуля CS0246. Исправлены предупреждение CS0414 и список разрешённых системных сборок для Microsoft.Win32.Primitives. dotnet test tests/ZeroTrace.Tests -c Release --no-restore дал 5/5. Реальный реестр ещё не читался.
