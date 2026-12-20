# Заимствования из BCU

База 30da609384c98ba6e35c6530129541ea4ff3970a. Файлы в source/ не изменять. Производные файлы регистрировать здесь с причиной и проверками.

## 02 · Bcu.ReadAdapter

- source/KlocTools/Tools/GuidTools.cs подключён через Compile Link без изменений. MsiTools.cs — выборка MsiEnumProducts из KlocTools/IO/MsiTools.cs и объявления из Native/MsiWrapper.cs. Использованы Unicode и только System32, добавлена проверка кода окончания и исключение вместо вывода GUID.
- RegistryFactory.cs производный от UninstallTools/Factory/RegistryFactory.cs. Сохранены имена, ветки, GetGuid, GetKeyFuzzy, выбор команды, дата с запасным порядком, IsUpdate, защита, тип и распознавание пустой MSI-регистрации. Из ApplicationEntryTools взяты PathPointsToMsiExec и CleanupDisplayVersion, из InfoAdders/UninstallerTypeAdder — только строковые эвристики. Замена ContainsAny/All на LINQ исключает лишние зависимости.
- Вход методов заменён на снимок значений Registration. Исключены обращение к EXE, UI, глобальная конфигурация и исходная модель с файловыми сеттерами. DTO сохраняет различие неизвестного размера и нуля. Это целевая выборка из исходников, не подключение всей UninstallTools.dll. Проверки в AdapterTests.cs.
