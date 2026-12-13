<!-- idiomas -->
<p align="right">
<a href="../../../CONTRIBUTING.md"><img src="https://api.iconify.design/flag/br-4x3.svg?width=24" alt="Português" title="Português" /></a>
<a href="../en/CONTRIBUTING.md"><img src="https://api.iconify.design/flag/us-4x3.svg?width=24" alt="English" title="English" /></a>
<a href="CONTRIBUTING.md"><img src="https://api.iconify.design/flag/ru-4x3.svg?width=24" alt="Русский" title="Русский" /></a>
</p>
<!-- /idiomas -->

# Участие в проекте

Спасибо за помощь в развитии WarOne Launcher. Изменения должны сохранять поддержку указанной сборки Warface и не раскрывать данные сервера или игроков.

## Подготовка среды

- Windows 10 или 11
- .NET 10 SDK с поддержкой Windows Desktop
- Клиент Warface сборки `1.11700.452.21500` и частный сервер для сквозной проверки

Сборка лаунчера:

```powershell
dotnet build launcher/src/WarOne/WarOne.csproj -c Release
```

Публикация автономного исполняемого файла Windows x64:

```powershell
dotnet publish launcher/src/WarOne/WarOne.csproj -c Release -r win-x64 --self-contained true
```

Чтобы создать архив версии, используйте чистый clone без локальных ресурсов в `Recursos/`:

```powershell
powershell -File ferramentas\empacotar-release.ps1
```

Скрипт берёт версию из `.csproj`, публикует Windows x64, исключает PDB и сохраняет ZIP с файлом SHA-256 в `pacotes/`.

## Перед отправкой изменений

1. Соберите лаунчер и затронутые вспомогательные проекты.
2. При изменении входа, проверки файлов или управления процессами укажите выполненные ручные интеграционные проверки и сборку сервера/клиента.
3. Проверьте diff на учётные данные, данные игроков, пути конкретной машины и сгенерированные файлы.
4. Если меняется поведение, обновите пользовательскую документацию на португальском, английском и русском.

В проекте используются тематические заголовки коммитов, например `[fix] validate the configured game folder`. Делайте каждый коммит узконаправленным; нетривиальные решения объясняйте в тексте коммита.

Не добавляйте `bin/`, `obj/`, персональный `launcher.config.json`, базы сервера, журналы, извлечённые игровые ресурсы и локальный значок приложения. Шаблоны в `launcher/exemplos/` можно публиковать.

## Сообщения

Функциональные ошибки и предложения отправляйте через [Issues](https://github.com/OTheMandaloriano/WarOne-Launcher/issues). Об уязвимостях сообщайте через закрытый канал из [SECURITY.md](SECURITY.md).
