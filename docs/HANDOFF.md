# Передача разработки ZERO//TRACE

Работать в codex/zero-trace-phase-01. Только Phase 01 по [плану](../ROADMAP.md) с уточнениями из [AGENTS.md](../AGENTS.md). Предыдущий аудит уже выполнен в восьми документах корня, исходная база 30da6093. HTML и два JPEG в корне оставлять нетронутыми вне Git. Не запускать BCU и деинсталляторы. Не включать очистку истории браузеров. Никакой Phase 02 без разрешения.

Сначала git status, git log -5, [проверки](TEST_REPORT.md), [проблемы](KNOWN_ISSUES.md), [журнал](PROGRESS.md). Порядок — контракты, компоненты BCU, чтение, асинхронная связь, семь экранов (02–07 только ДЕМО), интеграция. Новый код — zero-trace/. Для локальной разработки использовать .tools/dotnet/dotnet.exe из этого каталога при отсутствии SDK 10 в PATH.

## Продолжить

01 · Контракты и фикстуры. В zero-trace/ созданы решение, contracts/ с JSON Schema v1, строгой проверкой, ограничением 1 МиБ, ui/generate.mjs для типов TS и tests/fixtures/messages.json. SDK 10.0.405 проверен по SHA-512 Microsoft и развёрнут в .tools/dotnet. npm install --ignore-scripts повторён после ECONNRESET.

Следующий шаг — подключить выделенные части RegistryFactory, MsiTools, GuidTools. Свериться с docs/PATCHES.md.
