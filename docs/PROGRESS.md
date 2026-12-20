# Журнал Phase 01

## 00 · Начало

Проверены исходные неотслеживаемые документы предыдущего аудита, HTML и два JPEG. Создана ветка codex/zero-trace-phase-01. Введены AGENTS.md, docs/ и CHANGELOG.md. Исправлен объём плана. Начата подготовка SDK 10 в локальной .tools/. Следующий шаг — спецификация сообщений.

## 01 · Контракты и фикстуры

В zero-trace/ созданы решение, contracts/ с JSON Schema v1, строгой проверкой, ограничением 1 МиБ, ui/generate.mjs для типов TS и tests/fixtures/messages.json. SDK 10.0.405 проверен по SHA-512 Microsoft и развёрнут в .tools/dotnet. npm install --ignore-scripts повторён после ECONNRESET. Далее — подключить выделенные части RegistryFactory, MsiTools, GuidTools. Свериться с docs/PATCHES.md.

## 02 · Выделение правил BCU

Собран engine/Bcu.ReadAdapter с правилами RegistryFactory, сверкой MSI и прямой ссылкой на GuidTools.cs. Не подключены UI, COM и помощники. Исходные файлы BCU не менялись. Далее — безопасный обход четырёх веток и проверка покрытия.

## 03 · Чтение регистраций Windows

RegistryInventory.cs читает четыре ветки Uninstall без прав записи и раскрытия переменных. Сверяет коды продуктов MSI. Ошибки учитываются в покрытии. InventoryTests.cs проверяет пропуски, дубликаты и отмену. Далее — реализовать изолированный процесс и WPF-мост, проверить отмену и протокол.

## 04 · Процессы и окно

Добавлены engine/ZeroTrace.Inventory, desktop/ZeroTrace.Session и ZeroTrace.Desktop. WPF с WebView2 принимает только start/cancel с локальной страницы. Процесс читает данные через BCU, два анонимных канала, счётчики и пакеты. Манифест asInvoker. Далее — собрать React UI в ui/dist и после него перестроить WPF. Для запуска нужен WebView2. Проверить настоящий рендер и публикацию.
