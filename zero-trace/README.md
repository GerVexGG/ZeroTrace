# ZERO//TRACE · Phase 01

Самостоятельное приложение для Windows 11 x64. Рабочая функция этой версии — локальная инвентаризация. Приложение не удаляет программы, не очищает файлы и не запускает помощников BCU.

## Запуск опубликованной сборки

1. Используйте каталог `artifacts/ZeroTrace/` или полностью распакуйте архив. Не запускайте отдельный EXE из ZIP.
2. Нужны Microsoft .NET Desktop Runtime 10 x64 и Microsoft Edge WebView2 Runtime. Это сборка с зависимостью от установленных сред. SDK, Node.js и доступ к интернету для работы приложения не нужны.
3. Откройте `ZeroTrace.exe` от обычного пользователя. Не выбирайте запуск администратором. Папки `web`, `worker`, `licenses` и `runtimes` оставьте рядом с EXE.
4. Дождитесь появления счётчика «Показано». Программы читаются из реестра. Откройте нужную строку, чтобы увидеть досье. Галочки задают отдельный выбор. Кнопка «Выбрано» раскрывает его целиком, включая строки вне фильтра.

Ctrl+F открывает поиск. Стрелки, Home, End и Page Up/Down перемещают фокус внутри списка. Пробел меняет выбор, Enter в узком окне открывает досье, Esc возвращает к списку. F5 повторяет чтение. При отмене сохраняется предыдущий результат. Размер берётся из реестра и может отличаться от занимаемого места. Ветка 32 или 64 описывает регистрацию.

Вкладки 02–07 содержат ДЕМО. Монитор не наблюдает за компьютером, выбор окна не захватывает реальные приложения. Закрытие демонстрации сбрасывает её состояние. Профиль WebView2 размещается в `%LOCALAPPDATA%\ZeroTrace\WebView2`. В приложении нет базы установленных программ и постоянного журнала.

## Сборка из исходников

Команды для PowerShell выполняются из `zero-trace/`. Нужны Windows x64, .NET SDK 10, современный Node с поддержкой запуска тестов .ts (проверено на 26.13.0), npm. В этой рабочей копии SDK находится в `.tools/dotnet`. Если SDK 10 системный, пропустите блок настройки его пути.

В корне репозитория требуются оригинальные `18-nox-circuit.jpg` и `18-nox-matrix.jpg`. Это предоставленные локальные материалы, в Git их нет. В рабочую сборку они копируются при сборке UI. Необходимо также исходное дерево BCU с GuidTools.cs, Licence.txt и NOTICE. Сам HTML служит только референсом.

```powershell
if (Test-Path .tools/dotnet/dotnet.exe) {
    $env:DOTNET_ROOT = (Resolve-Path .tools/dotnet).Path
    $env:Path = "$env:DOTNET_ROOT;$env:Path"
    $env:DOTNET_CLI_HOME = (Resolve-Path .tools).Path
}
Set-Location ui
npm ci --ignore-scripts --no-audit
node generate.mjs --check
npm run typecheck
npm test
npm run build
Set-Location ..
dotnet restore --locked-mode
dotnet build ZeroTrace.slnx -c Release --no-restore
dotnet test tests/ZeroTrace.Tests -c Release --no-build
dotnet publish desktop/ZeroTrace.Desktop -c Release --no-restore -o artifacts/ZeroTrace -p:DebugType=None -p:DebugSymbols=false
node --test tests/acceptance/package.test.mjs
```

Проверки живого чтения рассчитаны на машину с установленным MSI-продуктом. Если на машине нет MSI или вообще нет регистраций, смотрите отдельно результаты тестов на фикстурах. Сборка восстанавливает пакеты из npm и NuGet, для первой загрузки нужен доступ к ним.

Для проверки UI со скриншотами выполните из ui/ команду `node tests/window.mjs` при установленном Chrome. Для проверки реальной поставки из zero-trace/ выполните `powershell.exe -NoProfile -File tests/acceptance/WindowSmoke.ps1`. Тест открывает приложение, ищет непустой счётчик регистраций в дереве доступности Windows и закрывает только собственное окно. Сведения об установленных программах в отчёт не записываются.

Перед обновлением ZIP проверяйте результат публикации в чистом каталоге. Не включайте SDK, тестовые проекты и личные данные. Подробности в [журнале проверок](../docs/TEST_REPORT.md) и [передаче проекта](../docs/HANDOFF.md).
