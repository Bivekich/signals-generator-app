# Отчёт по задаче 3.1

## Д.4. Клонирование signals-core под другим именем

**Ситуация.** Репозиторий `signals-core` склонирован, например, в каталог `signals-core-copy` (или любое другое имя).

**Ошибка.** При открытии `SignalGenerator.sln` Visual Studio не находит проект библиотеки по пути
`..\signals-core\SignalProcessing.Core\SignalProcessing.Core.csproj`
(сообщение вида «The project file … could not be found» / проект недоступен в Solution Explorer).

**Причина.** В файле `.sln` хранится относительный путь к `.csproj`. Имя соседнего каталога зашито как `signals-core`.

**Устранение.** Переименовать каталог библиотеки обратно в `signals-core` и расположить рядом с `signals-generator-app` в общем родительском каталоге — либо поправить относительные пути в `SignalGenerator.sln` и `ProjectReference` в `SignalGenerator.App.csproj` (нежелательно для сдачи).
