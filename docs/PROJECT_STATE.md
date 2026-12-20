# Состояние ZERO//TRACE

Утверждена Phase 01 от 20.12.2026. Начальная база BCU 6.3, 30da6093. Ветка codex/zero-trace-phase-01. Единственный рабочий раздел — «Программы». Остальные шесть разрешены как явно обозначенные демонстрации.

## Текущая точка

01 · Контракты и фикстуры. В zero-trace/ созданы решение, contracts/ с JSON Schema v1, строгой проверкой, ограничением 1 МиБ, ui/generate.mjs для типов TS и tests/fixtures/messages.json. SDK 10.0.405 проверен по SHA-512 Microsoft и развёрнут в .tools/dotnet. npm install --ignore-scripts повторён после ECONNRESET.

Следующий шаг — подключить выделенные части RegistryFactory, MsiTools, GuidTools. Свериться с docs/PATCHES.md.
