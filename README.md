# AntiBoss - Anti-boss cursor zones

Система для автоматического выполнения команд при перемещении курсора в определенные зоны экрана. Позволяет быстро запускать административные скрипты, не привлекая внимания.

## ⚠️ Важные ограничения

- **Экран блокировки**: Полноценная работа на экране блокировки Windows не гарантируется из-за ограничений системы. Приоритет - работа в интерактивной сессии пользователя.
- **Права администратора**: Требуются для установки и работы сервиса.
- **Безопасность**: Все команды выполняются с повышенными правами. Настройте белый список команд в конфигурации.

## Архитектура

Система состоит из двух компонентов:

1. **Windows Service** (`AntiBoss.Service`) - выполнение команд с повышенными правами
2. **User Agent** (`AntiBoss.Agent`) - отслеживание позиции курсора в пользовательской сессии

Компоненты общаются через Named Pipes с аутентификацией по токену.

## Установка

### Автоматическая установка

```powershell
# Запустите PowerShell от имени администратора
.\tools\install.ps1
```

### Ручная установка

1. Соберите проект:
```bash
dotnet build -c Release
```

2. Скопируйте файлы в `C:\Program Files\AntiBoss\`

3. Создайте сервис:
```cmd
sc create AntiBossService binPath= "C:\Program Files\AntiBoss\AntiBoss.Service.exe" start= auto
sc start AntiBossService
```

4. Создайте задачу в Task Scheduler для агента (запуск при входе в систему)

## Удаление

```powershell
# Удаление с сохранением конфигурации
.\tools\uninstall.ps1 -KeepConfig

# Полное удаление
.\tools\uninstall.ps1
```

## Конфигурация

Файл конфигурации: `C:\ProgramData\AntiBoss\config.ini`

### Основные настройки

```ini
[General]
hold_ms = 600                    ; Время удержания курсора в зоне (мс)
cooldown_ms = 3000              ; Кулдаун между срабатываниями (мс)
zone_size_pct = 5               ; Размер зоны в процентах от экрана
multiMonitorMode = all          ; all|primary - режим работы с мониторами
log_dir = C:\ProgramData\AntiBoss\Logs
verify_hash = true              ; Проверка хешей файлов
allowed_paths = C:\ProgramData\AntiBoss\scripts;C:\Windows\System32
auth_token = YOUR_SECRET_TOKEN  ; Токен аутентификации
```

### Настройка зон

```ini
[Zone:TR]                       ; Top-Right (правый верхний угол)
enabled = true
command = taskkill /IM notepad.exe /F
run_as = service
hash = e3b0c44298fc1c149...     ; SHA256 хеш файла (опционально)
hold_ms = 600                   ; Переопределение для зоны
cooldown_ms = 3000

[Zone:TL]                       ; Top-Left
enabled = false
command = 

[Zone:BR]                       ; Bottom-Right
enabled = false
command = 
```

### Типы зон

- `TL` - Top-Left (левый верхний угол)
- `TM` - Top-Middle (середина верхней стороны)
- `TR` - Top-Right (правый верхний угол)
- `ML` - Middle-Left (середина левой стороны)
- `MR` - Middle-Right (середина правой стороны)
- `BL` - Bottom-Left (левый нижний угол)
- `BM` - Bottom-Middle (середина нижней стороны)
- `BR` - Bottom-Right (правый нижний угол)

## Примеры скриптов

### Batch скрипт для завершения приложений
```batch
@echo off
taskkill /IM notepad.exe /F 2>nul
taskkill /IM calculator.exe /F 2>nul
echo Applications terminated.
```

### PowerShell скрипт для сетевых настроек
```powershell
# Проверка сетевых адаптеров
Get-NetAdapter | Where-Object {$_.Status -eq "Up"} | 
    Select-Object Name, InterfaceDescription, LinkSpeed
```

## Безопасность

### Рекомендации

1. **Используйте сильные токены аутентификации**
2. **Настройте белый список путей** в `allowed_paths`
3. **Включите проверку хешей** (`verify_hash = true`)
4. **Ограничьте доступ к конфигурационному файлу**
5. **Регулярно проверяйте логи**

### Проверка хешей файлов

```bash
# Получить SHA256 хеш файла
certutil -hashfile "C:\path\to\script.bat" SHA256
```

Добавьте хеш в конфигурацию:
```ini
[Zone:TR]
command = C:\path\to\script.bat
hash = a1b2c3d4e5f6...
```

## Логирование

Логи сохраняются в `C:\ProgramData\AntiBoss\Logs\`:
- `service-YYYY-MM-DD.log` - логи сервиса
- `agent-YYYY-MM-DD.log` - логи агента

Настройки ротации:
- Максимум 10 файлов
- Максимум 5 МБ на файл

## Устранение неполадок

### Сервис не запускается
```cmd
# Проверьте статус
sc query AntiBossService

# Просмотрите логи
type "C:\ProgramData\AntiBoss\Logs\service-*.log"
```

### Агент не работает
```cmd
# Проверьте задачу в Task Scheduler
schtasks /query /tn AntiBossAgent

# Просмотрите логи агента
type "C:\ProgramData\AntiBoss\Logs\agent-*.log"
```

### Команды не выполняются
1. Проверьте права доступа к файлам
2. Убедитесь, что пути в `allowed_paths`
3. Проверьте хеши файлов
4. Проверьте токен аутентификации

## Разработка

### Сборка проекта

```bash
# Восстановление пакетов
dotnet restore

# Сборка
dotnet build -c Release

# Запуск тестов
dotnet test
```

### Структура проекта

```
├── src/
│   ├── Service/          # Windows Service
│   ├── Agent/           # User Agent
│   └── Shared/          # Общие модели и интерфейсы
├── tests/               # Тесты
├── tools/               # Скрипты установки
└── config/             # Примеры конфигурации
```

## Лицензия

MIT License

## Поддержка

При возникновении проблем:
1. Проверьте логи в `C:\ProgramData\AntiBoss\Logs\`
2. Убедитесь в корректности конфигурации
3. Проверьте права доступа и токены аутентификации
