# Инструкции по сборке AntiBoss

## Требования

- .NET 8.0 SDK
- Visual Studio 2022 или VS Code
- Windows 10/11 (для тестирования)

## Сборка проекта

### 1. Восстановление зависимостей

```bash
dotnet restore
```

### 2. Сборка в режиме Debug

```bash
dotnet build -c Debug
```

### 3. Сборка в режиме Release

```bash
dotnet build -c Release
```

### 4. Публикация для развертывания

```bash
# Сервис
dotnet publish .\src\Service\AntiBoss.Service.csproj -c Release -r win-x64 --self-contained true -o .\publish\Service

# Агент
dotnet publish .\src\Agent\AntiBoss.Agent.csproj -c Release -r win-x64 --self-contained true -o .\publish\Agent
```

## Запуск тестов

```bash
dotnet test
```

## Установка

### Автоматическая установка

```powershell
# Запустите PowerShell от имени администратора
.\tools\install.ps1
```

### Ручная установка

1. Скопируйте файлы из `publish/Service` в `C:\Program Files\AntiBoss\`
2. Скопируйте файлы из `publish/Agent` в `C:\Program Files\AntiBoss\`
3. Создайте сервис:
   ```cmd
   sc create AntiBossService binPath= "C:\Program Files\AntiBoss\AntiBoss.Service.exe" start= auto
   sc start AntiBossService
   ```
4. Создайте задачу в Task Scheduler для агента

## Разработка

### Структура проекта

```
├── src/
│   ├── Service/          # Windows Service
│   │   ├── Services/     # Сервисы
│   │   └── Program.cs    # Точка входа
│   ├── Agent/           # User Agent
│   │   ├── Services/     # Сервисы
│   │   └── Program.cs    # Точка входа
│   └── Shared/          # Общие компоненты
│       ├── Models/       # Модели данных
│       └── Interfaces/   # Интерфейсы
├── tests/               # Тесты
├── tools/               # Скрипты установки
└── config/             # Примеры конфигурации
```

### Основные компоненты

1. **AntiBoss.Service** - Windows Service для выполнения команд
2. **AntiBoss.Agent** - Пользовательский агент для отслеживания курсора
3. **Shared** - Общие модели и интерфейсы

### Ключевые интерфейсы

- `IConfigurationService` - Работа с конфигурацией
- `ICommandExecutor` - Выполнение команд
- `IZoneDetector` - Определение зон курсора
- `ICursorTracker` - Отслеживание позиции курсора

## Отладка

### Запуск сервиса в режиме отладки

```bash
dotnet run --project src/Service/AntiBoss.Service.csproj
```

### Запуск агента в режиме отладки

```bash
dotnet run --project src/Agent/AntiBoss.Agent.csproj
```

### Логи

Логи сохраняются в:
- `C:\ProgramData\AntiBoss\Logs\service-*.log` - логи сервиса
- `C:\ProgramData\AntiBoss\Logs\agent-*.log` - логи агента

## Устранение неполадок

### Проблемы с компиляцией

1. Убедитесь, что установлен .NET 8.0 SDK
2. Выполните `dotnet restore`
3. Очистите кэш: `dotnet clean`

### Проблемы с правами доступа

1. Запускайте PowerShell от имени администратора
2. Проверьте права доступа к директориям
3. Убедитесь, что антивирус не блокирует выполнение

### Проблемы с сервисом

1. Проверьте логи в `C:\ProgramData\AntiBoss\Logs\`
2. Убедитесь, что конфигурационный файл существует
3. Проверьте права доступа к файлам конфигурации
