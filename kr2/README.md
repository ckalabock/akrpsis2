# Анализатор сетевых подключений

Проект выполнен по заданию из файла `Практическое занятие №2 Программирование корпоративных систем (1).pdf`.

## Что реализовано

Приложение представляет собой WPF-программу для анализа сетевых интерфейсов компьютера и базовой информации о подключениях.

В интерфейсе есть:
- список сетевых интерфейсов компьютера;
- область с информацией о выбранном интерфейсе;
- поле для ввода URL / URI;
- область результатов анализа URL;
- список истории проверенных URL.

Реализованный функционал:
- получение списка всех сетевых интерфейсов через `System.Net.NetworkInformation`;
- отображение для выбранного интерфейса IP-адресов, масок подсети, MAC-адреса, состояния подключения, скорости соединения и типа интерфейса;
- разбор введённого URL через `Uri`;
- вывод схемы, хоста, порта, пути, параметров запроса и фрагмента;
- проверка доступности хоста через `ping`;
- получение DNS-информации;
- определение типа адреса: `local`, `public` или `loopback`;
- сохранение истории проверенных URL в файл `url-history.txt` рядом с исполняемым файлом.

Дополнительная логика сверх задания не добавлялась.

## Структура проекта

- `NetworkConnectionAnalyzer/` - source code of the WPF application.
- `NetworkConnectionAnalyzer/MainWindow.xaml` - window markup.
- `NetworkConnectionAnalyzer/MainWindow.xaml.cs` - application logic.
- `NetworkConnectionAnalyzer/App.xaml` and `App.xaml.cs` - WPF startup files.
- `NetworkConnectionAnalyzer/AssemblyInfo.cs` - WPF assembly resource configuration.
- `Code_Explanation_RU.docx` - Word file with line-by-line code explanation in Russian.

## Требования

- Windows
- .NET SDK 8.0 or higher
- WPF support

## Запуск проекта

1. Откройте терминал в корне проекта.
2. Перейдите в папку приложения:
   ```powershell
   cd ./NetworkConnectionAnalyzer
   ```
3. Соберите проект:
   ```powershell
   dotnet build
   ```
4. Запустите приложение:
   ```powershell
   dotnet run
   ```

## Что проверено

Проект проверен командой:

```powershell
dotnet build
```

Сборка прошла успешно без предупреждений и ошибок.

## Примечание по истории URL

После запуска приложения файл `url-history.txt` создаётся автоматически в каталоге с исполняемым файлом, когда пользователь впервые выполняет проверку URL.
