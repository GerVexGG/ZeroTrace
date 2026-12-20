# Передача разработки ZERO//TRACE

Работать в codex/zero-trace-phase-01. Только Phase 01 по [плану](../ROADMAP.md) с уточнениями из [AGENTS.md](../AGENTS.md). Предыдущий аудит уже выполнен в восьми документах корня, исходная база 30da6093. HTML и два JPEG в корне оставлять нетронутыми вне Git. Не запускать BCU и деинсталляторы. Не включать очистку истории браузеров. Никакой Phase 02 без разрешения.

Сначала git status, git log -5, [проверки](TEST_REPORT.md), [проблемы](KNOWN_ISSUES.md), [журнал](PROGRESS.md). Порядок — контракты, компоненты BCU, чтение, асинхронная связь, семь экранов (02–07 только ДЕМО), интеграция. Новый код — zero-trace/. Для локальной разработки использовать .tools/dotnet/dotnet.exe из этого каталога при отсутствии SDK 10 в PATH.

## Продолжить

08 · Готова локальная сборка Phase 01 и проверен ZIP. Приложение собрано на Windows x64. В zero-trace/artifacts/ находятся ZeroTrace/ZeroTrace.exe, ZIP ZERO-TRACE-Phase01-win-x64.zip и screenshots/01.png–07.png. Обновлены README, ЗАПУСК.txt, протокол приёмки, тесты, решения и ограничения. Выполнена локальная приёмка, открыты проверки отдельной VM и доступности.

Следующий шаг — оставаться в Phase 01. В доступной чистой Windows 11 x64 VM завершить пункты [приёмки](../zero-trace/tests/acceptance/phase-01.md) и ручную проверку Narrator. Для запуска и пересборки открыть [инструкцию](../zero-trace/README.md). Переход к Phase 02 не согласован.

## Быстрый маршрут

1. Конкретная сборка — [ZeroTrace.exe](../zero-trace/artifacts/ZeroTrace/ZeroTrace.exe). Вся папка обязательна. ZIP, снимки и SDK не отслеживаются Git. Для нового клона сначала обеспечить наличие двух локальных JPEG из README. Системный SDK 9 не подходит. Установка зависимостей и сборка описаны в [README](../zero-trace/README.md).
2. Если список пуст или возникла ошибка, сначала повторить тест WindowsReadOnly отдельно от WorkerRoundTrip, затем WindowSmoke.ps1. Не выгружать названия установленных программ. Карта изменений BCU — [PATCHES](PATCHES.md).
3. Рабочие пути — zero-trace/contracts, engine/Bcu.ReadAdapter, engine/ZeroTrace.Inventory, desktop/ZeroTrace.Session, desktop/ZeroTrace.Desktop и ui/src. Сначала собрать UI, затем .NET. После изменений проверять обе среды и переиздавать локальную сборку. Не включать тестовый SlowWorker или fixtures в публикацию.
4. Оставшиеся пункты зафиксированы в [KNOWN_ISSUES](KNOWN_ISSUES.md). Ветку не отправляли на сервер. Все изменения этой фазы искать через git log 30da6093..HEAD.
