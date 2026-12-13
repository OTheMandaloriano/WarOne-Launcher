<div align="center">

# WarOne

**Лаунчер и инструменты для приватного сервера Warface**

[![.NET](https://img.shields.io/badge/.NET-10.0-512BD4?logo=dotnet&logoColor=white)](https://dotnet.microsoft.com)
[![C#](https://img.shields.io/badge/C%23-13-239120?logo=csharp&logoColor=white)](https://learn.microsoft.com/dotnet/csharp/)
[![WPF](https://img.shields.io/badge/WPF-XAML-0C54C2?logo=windows&logoColor=white)](https://learn.microsoft.com/dotnet/desktop/wpf/)
[![Node.js](https://img.shields.io/badge/Node.js-API-339933?logo=nodedotjs&logoColor=white)](https://nodejs.org)
[![MongoDB](https://img.shields.io/badge/MongoDB-4.4-47A248?logo=mongodb&logoColor=white)](https://www.mongodb.com)
[![PowerShell](https://img.shields.io/badge/PowerShell-скрипты-5391FE?logo=powershell&logoColor=white)](https://learn.microsoft.com/powershell/)

[![Сборка игры](https://img.shields.io/badge/сборка-1.11700.452.21500-00D96A?style=flat-square)](#version)
[![Платформа](https://img.shields.io/badge/платформа-Windows%2010%20%7C%2011-0078D6?style=flat-square&logo=windows11&logoColor=white)](#requirements)
[![Языки](https://img.shields.io/badge/языки-PT%20%7C%20EN%20%7C%20RU-lightgrey?style=flat-square)](#languages)
[![Предварительный релиз](https://img.shields.io/badge/release-0.2.0--rc.2-orange?style=flat-square)](https://github.com/OTheMandaloriano/WarOne-Launcher/releases/tag/v0.2.0-rc.2)
[![Лицензия](https://img.shields.io/badge/license-MIT-blue?style=flat-square)](LICENSE)

<p align="center">
<a href="README.md"><img src="launcher/src/WarOne/Recursos/bandeiras/br.png" width="24" alt="Português" title="Português" /></a>
<a href="README.en.md"><img src="launcher/src/WarOne/Recursos/bandeiras/us.png" width="24" alt="English" title="English" /></a>
<a href="README.ru.md"><img src="launcher/src/WarOne/Recursos/bandeiras/ru.png" width="24" alt="Русский" title="Русский" /></a>
</p>

</div>

---

WarOne заменяет оригинальный лаунчер Warface на тот, который работает с вашим
собственным сервером. Он проверяет аккаунт перед запуском игры, сверяет файлы клиента,
показывает профиль вошедшего игрока и управляет локальными настройками.

Сам сервер — это [IgEmulator](https://github.com/ivanygames/igemulator). В этом
репозитории находятся лаунчер, API, который его питает, и скрипты, поддерживающие
установку в рабочем состоянии.

**[Скачать 0.2.0-rc.2](https://github.com/OTheMandaloriano/WarOne-Launcher/releases/tag/v0.2.0-rc.2) · [История](CHANGELOG.ru.md) · [Участие](CONTRIBUTING.md) · [Безопасность](SECURITY.md)**

**[Версия игры](#version) · [Скриншоты](#screenshots) · [Возможности](#what-it-does) · [Требования](#requirements) · [Использование](#usage) · [Языки](#languages) · [Структура](#layout) · [Внутри](#internals) · [Планы](#roadmap) · [Благодарности](#credits)**

---

## <img src="docs/assets/icons/monitor.svg" width="22" height="22" align="top" alt="" /> &nbsp;Скриншоты

<a name="screenshots"></a>

<div align="center">
<a href="docs/screenshots/ru/home.png"><img src="docs/screenshots/ru/home.png" width="720" alt="Главная страница WarOne Launcher на русском языке" /></a>
<br>
<sub>Главная страница на русском языке. Данные аккаунта и профиля замаскированы.</sub>
</div>

<details>
<summary><b>Показать остальные 9 скриншотов на русском</b></summary>

<br>

Снимки экрана входа и меню языка сохраняют исходное расположение. В RC2 флаг и название языка размещены по центру над полями входа.

<table>
<tr><td align="center"><b>Запуск</b><br><a href="docs/screenshots/ru/splash.png"><img src="docs/screenshots/ru/splash.png" width="360" alt="Запуск на русском языке" /></a></td><td align="center"><b>Вход</b><br><a href="docs/screenshots/ru/login.png"><img src="docs/screenshots/ru/login.png" width="360" alt="Вход на русском языке, поля замаскированы" /></a></td></tr>
<tr><td align="center"><b>Проверка сервера</b><br><a href="docs/screenshots/ru/server-checking.png"><img src="docs/screenshots/ru/server-checking.png" width="360" alt="Проверка сервера" /></a></td><td align="center"><b>Сервер доступен</b><br><a href="docs/screenshots/ru/server-online.png"><img src="docs/screenshots/ru/server-online.png" width="360" alt="Сервер доступен" /></a></td></tr>
<tr><td align="center"><b>Новости</b><br><a href="docs/screenshots/ru/news.png"><img src="docs/screenshots/ru/news.png" width="360" alt="Новости на русском языке" /></a></td><td align="center"><b>Рейтинг</b><br><a href="docs/screenshots/ru/ranking.png"><img src="docs/screenshots/ru/ranking.png" width="360" alt="Рейтинг игроков и кланов, имена и данные замаскированы" /></a></td></tr>
<tr><td align="center"><b>Профиль</b><br><a href="docs/screenshots/ru/profile.png"><img src="docs/screenshots/ru/profile.png" width="360" alt="Профиль, личные данные замаскированы" /></a></td><td align="center"><b>Настройки</b><br><a href="docs/screenshots/ru/settings.png"><img src="docs/screenshots/ru/settings.png" width="360" alt="Настройки на русском языке" /></a></td></tr>
<tr><td align="center"><b>О программе</b><br><a href="docs/screenshots/ru/about.png"><img src="docs/screenshots/ru/about.png" width="360" alt="Информация о лаунчере, идентификаторы владельца замаскированы" /></a></td><td align="center"><b><a href="docs/screenshots/ru/README.md">Полная галерея с подписями</a></b></td></tr>
</table>

</details>

---

## <img src="docs/assets/icons/gamepad.svg" width="22" height="22" align="top" alt="" /> &nbsp;Совместимость

<a name="version"></a>

| | |
|---|---|
|  **Сборка** | `1.11700.452.21500` |
|  **Регион** | `br` (Бразилия) |
|  **Клиент** | Warface в версии, распространявшейся Level Up |

> [!IMPORTANT]
> Другие сборки используют иной протокол и формат данных. Лаунчер, скорее всего,
> подключится, но эмулятор отклонит клиент, а манифест файлов не совпадёт.

---

## <img src="docs/assets/icons/shield-check.svg" width="22" height="22" align="top" alt="" /> &nbsp;Возможности

<a name="what-it-does"></a>

<table>
<tr>
<td width="33%" valign="top">

### <img src="docs/assets/icons/security.svg" width="20" height="20" align="top" alt="" /> &nbsp;Перед запуском

Проверяет логин и пароль напрямую через XMPP, поэтому ошибка пароля видна здесь, а не
через минуту уже внутри игры.

Сверяет файлы клиента с манифестом сервера и сам загружает недостающее.

Запоминает логин, защищая пароль средствами Windows DPAPI.

</td>
<td width="33%" valign="top">

### <img src="docs/assets/icons/server.svg" width="20" height="20" align="top" alt="" /> &nbsp;Во время работы

Показывает профиль с сервера: никнейм, звание со знаком различия, все три валюты, клан
и прогресс до следующего звания.

Содержит новости, рейтинг игроков и рейтинг кланов с поиском и постраничным выводом.

Сообщает, доступен ли сервер, на техобслуживании или отключён.

</td>
<td width="33%" valign="top">

### <img src="docs/assets/icons/download.svg" width="20" height="20" align="top" alt="" /> &nbsp;Обслуживание

Убирает журналы запусков, которые игра создаёт и никогда не удаляет.

Сам отвечает на окно «Too many apps», которое игра показывает при запущенных выделенных
серверах.

Запускается в одном экземпляре и закрывается при старте игры.

</td>
</tr>
</table>

---

## <img src="docs/assets/icons/server.svg" width="22" height="22" align="top" alt="" /> &nbsp;Требования

<a name="requirements"></a>

### Чтобы играть

| Значок | Требование | Версия | Примечание |
|---|---|---|---|
| <img src="docs/assets/icons/monitor.svg" width="18" height="18" alt="" /> | **Windows** | 10 или 11 | |
| <img src="docs/assets/icons/gamepad.svg" width="18" height="18" alt="" /> | **Клиент Warface** | сборка выше | лаунчер не распространяет игру |
| <img src="docs/assets/icons/server.svg" width="18" height="18" alt="" /> | **Сервер WarOne** | работающий | и его адрес |

> [!NOTE]
> Устанавливать .NET не нужно: среда выполнения встроена в исполняемый файл.

### Чтобы разместить сервер

| Значок | Требование | Примечание |
|---|---|---|
| <img src="docs/assets/icons/code.svg" width="18" height="18" alt="" /> | **Node.js** | входит в серверный пакет |
| <img src="docs/assets/icons/database.svg" width="18" height="18" alt="" /> | **MongoDB** | входит в серверный пакет |
| <img src="docs/assets/icons/network.svg" width="18" height="18" alt="" /> | **Свободные порты** | 5222, 5224, 5347, 8081, 8095, 27017 |

### Чтобы собрать

| Значок | Требование | Минимальная версия |
|---|---|---|
| <img src="docs/assets/icons/code.svg" width="18" height="18" alt="" /> | **.NET SDK** | [10.0](https://dotnet.microsoft.com/download) |

---

## <img src="docs/assets/icons/download.svg" width="22" height="22" align="top" alt="" /> &nbsp;Установка и запуск

<a name="usage"></a>

<details open>
<summary><b><img src="docs/assets/icons/gamepad.svg" width="18" height="18" align="top" alt="" /> &nbsp;Игра</b></summary>

<br>

1. Распакуйте клиентский пакет.
2. Запустите `WarOne.exe`.
3. При первом запуске укажите адрес сервера в настройках.
4. Войдите с логином и паролем, которые дал владелец сервера.

Лаунчер стартует на языке Windows. Чтобы сменить язык, используйте переключатель в углу
экрана входа: выбор сохранится и будет применяться при следующих запусках.

</details>

<details>
<summary><b><img src="docs/assets/icons/server.svg" width="18" height="18" align="top" alt="" /> &nbsp;Размещение сервера</b></summary>

<br>

Скрипты в [`servidor/scripts`](servidor/scripts) охватывают жизненный цикл установки:

| Скрипт | Назначение |
|---|---|
| `INSTALAR-TUDO.ps1` | подготавливает установку с нуля |
| `INICIAR-SERVIDOR.ps1` | запускает базу, эмулятор и выделенные серверы |
| `PARAR-SERVIDOR.ps1` | останавливает только процессы этой установки |
| `CRIAR-CONTA.ps1` | создаёт аккаунт игрока |
| `GERAR-MANIFESTO.ps1` | публикует список файлов для проверки |
| `EMPACOTAR.ps1` | собирает пакет без локальных данных |
| `VERIFICAR-SAUDE.ps1` | сообщает, что работает, а что нет |
| `LIMPAR.ps1` | удаляет накопившиеся журналы запусков |

> [!TIP]
> Все они по умолчанию работают в режиме проверки и действуют только с явным параметром.
> Запустите без параметров, чтобы увидеть, что произошло бы.

</details>

<details>
<summary><b><img src="docs/assets/icons/code.svg" width="18" height="18" align="top" alt="" /> &nbsp;Сборка</b></summary>

<br>

```bash
git clone https://github.com/OTheMandaloriano/WarOne-Launcher.git
cd WarOne-Launcher/launcher/src/WarOne
dotnet publish -c Release
```

На выходе — один самодостаточный исполняемый файл.

Для создания ZIP-релиза вернитесь в корень клона и запустите
`powershell -File ferramentas\empacotar-release.ps1`. В пакет входят три флага языка с лицензиями и пример конфигурации;
игровой клиент и извлечённая из него графика не включены.

Чистый клон собирается и запускается без графики игры. Три флага языка распространяются
по MIT; игровые звания, аватары и изображения валют не хранятся в репозитории. Скрипт
[`ferramentas/baixar-assets.ps1`](ferramentas/baixar-assets.ps1) собирает папку
`Recursos` с необязательными игровыми ресурсами, а лаунчер корректно работает при их отсутствии.

</details>

---

## <img src="docs/assets/icons/book-open.svg" width="22" height="22" align="top" alt="" /> &nbsp;Языки

<a name="languages"></a>

<div align="center">

| Флаг | Язык | Состояние |
|---|---|---|
| <img src="launcher/src/WarOne/Recursos/bandeiras/br.png" width="24" alt="" /> | Português | полный |
| <img src="launcher/src/WarOne/Recursos/bandeiras/us.png" width="24" alt="" /> | English | полный |
| <img src="launcher/src/WarOne/Recursos/bandeiras/ru.png" width="24" alt="" /> | Русский | полный |

</div>

Лаунчер стартует на языке Windows, если это один из трёх, и на английском в остальных
случаях. Ручной выбор имеет приоритет и сохраняется. На экране входа флаг и название
языка расположены по центру над полями логина.

<details>
<summary>Добавление языка</summary>

<br>

Одна строка в [`Nucleo/Idioma.cs`](launcher/src/WarOne/Nucleo/Idioma.cs), словарь с теми
же ключами и файл флага. Ни один экран трогать не нужно.

Тест проверяет, что таблицы содержат одинаковые ключи и что маркеры форматирования
(`{0}`, `{1:N0}`) совпадают между ними: маркер, который есть в одном языке и отсутствует
в другом, вызовет исключение во время работы, и только на машине того, кто использует
этот язык.

**Названия званий — исключение.** Они хранятся в файлах локализации игры, по одному на
язык, и не переводятся: «Sargento de 2ª Classe» — это название, которое Crytek дала
этому званию на португальском, а русский эквивалент — другое название. Без таблицы для
текущего языка лаунчер показывает «Звание 21», и это честно.

</details>

---

## <img src="docs/assets/icons/book-open.svg" width="22" height="22" align="top" alt="" /> &nbsp;Документация

<a name="layout"></a>

```
WarOne/
├──   launcher/          лаунчер на C# и WPF
│   ├── src/WarOne/
│   └── exemplos/          шаблоны настроек
├──   servidor/          скрипты сервера, API и документация
│   ├── scripts/
│   ├── bats/
│   └── exemplos/
├──   cliente/           скрипты на стороне игрока
├──   ferramentas/       утилиты разработки
└──   docs/              состояние, решения и находки
```

<details>
<summary><b>Техническая документация</b></summary>

<br>

Написана на португальском.

| Документ | Содержание |
|---|---|
| [Галерея скриншотов](docs/screenshots/README.md) | интерфейс PT, EN и RU с замаскированными личными данными |
| [`ESTADO.md`](docs/ESTADO.md) | текущее состояние проекта и следующий шаг |
| [`ROADMAP.md`](docs/ROADMAP.md) | что дальше, с оценкой трудозатрат и пользы |
| [`API.md`](docs/API.md) | маршруты API и что возвращает каждый |
| [`DECISOES.md`](docs/DECISOES.md) | почему было принято каждое решение |
| [`DESCOBERTAS.md`](docs/DESCOBERTAS.md) | что выяснилось на собственных ошибках |

</details>

---

## <img src="docs/assets/icons/code.svg" width="22" height="22" align="top" alt="" /> &nbsp;Архитектура и детали

<a name="internals"></a>

<details>
<summary><b><img src="docs/assets/icons/shield-check.svg" width="18" height="18" align="top" alt="" /> &nbsp;Вход</b></summary>

<br>

Лаунчер говорит на том же протоколе, что и игра, ровно настолько, чтобы понять, подходит
ли пароль:

```
1. TCP на порт входа  →  отправка заголовка XMPP
2. STARTTLS           →  переход на шифрованное соединение
3. SASL PLAIN         →  \0логин\0версия~пароль
```

Версия и пароль идут вместе, разделённые тильдой, поэтому пароль не может содержать этот
символ.

Сертификат сервера самоподписанный, и лаунчер принимает любой сертификат. TLS
шифрует трафик, но не подтверждает подлинность сервера; активный перехват может
раскрыть учётные данные. Пока проверка или закрепление сертификата не реализованы,
используйте только доверенную частную сеть и не вводите настоящие пароли в публичных сетях.

</details>

<details>
<summary><b><img src="docs/assets/icons/license.svg" width="18" height="18" align="top" alt="" /> &nbsp;Проверка файлов</b></summary>

<br>

Два уровня, и разница между ними — причина, по которой их два:

| Уровень | Когда | Что проверяет | Стоимость |
|---|---|---|---|
| **Быстрая** | при каждом запуске | наличие и размер | секунды на 5 ГБ |
| **Полная** | по кнопке восстановления | SHA-256 каждого файла | читает все байты |

То, что расходится, записывается во временный файл и только затем ставится на место:
обрыв связи оставит недописанным временный файл, а не тот, который нужен игре.

> [!WARNING]
> Сравнение идёт по файлу целиком. Семнадцать файлов составляют 78,7% веса игры, а самый
> большой — 811 МБ: изменение одной текстуры внутри него означает загрузку всех 811 МБ.
> Поблочное сравнение — в [планах](docs/ROADMAP.md).

</details>

<details>
<summary><b><img src="docs/assets/icons/book-open.svg" width="18" height="18" align="top" alt="" /> &nbsp;Об оригинальном лаунчере</b></summary>

<br>

Лаунчер Level Up присутствует в файлах игры, но не запускается. Он ждёт службу
обновлений, которая исчезла вместе с закрытием игры в Бразилии, и зависает в ожидании
ответа, который не придёт.

Исполняемый файл — .NET без обфускации, поэтому его логика читаема. Именно оттуда пришло
понимание протокола входа, реализованного здесь.

</details>

---

## <img src="docs/assets/icons/roadmap.svg" width="22" height="22" align="top" alt="" /> &nbsp;Планы

<a name="roadmap"></a>

| Значок | Пункт | Зачем |
|---|---|---|
| <img src="docs/assets/icons/refresh-cw.svg" width="18" height="18" alt="" /> | **Поблочное сравнение** | сегодня правка на килобайты может стоить 811 МБ загрузки |
| <img src="docs/assets/icons/download.svg" width="18" height="18" alt="" /> | **Установщик** | ярлык, папка по умолчанию и удаление, чего ZIP не даёт |
| <img src="docs/assets/icons/refresh-cw.svg" width="18" height="18" alt="" /> | **Самообновление лаунчера** | новая версия по-прежнему передаётся вручную |
| <img src="docs/assets/icons/database.svg" width="18" height="18" alt="" /> | **Автоматическая копия базы** | одно повреждение теряет всё, и это уже случалось |
| <img src="docs/assets/icons/credits.svg" width="18" height="18" alt="" /> | **Аккаунты в базе** | создание сегодня требует перезапуска, который выкидывает всех онлайн |

[`ROADMAP.md`](docs/ROADMAP.md) описывает каждый пункт с трудозатратами, пользой и
предпосылками.

---

## <img src="docs/assets/icons/credits.svg" width="22" height="22" align="top" alt="" /> &nbsp;Авторы и благодарности

<a name="credits"></a>

<div align="center">

Разработано

[![GitHub](https://img.shields.io/badge/@OTheMandaloriano-181717?style=for-the-badge&logo=github&logoColor=white)](https://github.com/OTheMandaloriano)

</div>

**На плечах:**

| Проект | Что дал |
|---|---|
| [IgEmulator](https://github.com/ivanygames/igemulator) | сервер, от Ivan Ygames |
| [WFPakCrypt](https://github.com/n1kodim/WFPakCrypt) | подход к чтению файлов `.pak`, от n1kodim |

---

## <img src="docs/assets/icons/license.svg" width="22" height="22" align="top" alt="" /> &nbsp;Лицензия и уведомления

<a name="license"></a>

> [!NOTE]
> Независимый проект, не связанный с **Crytek** или **Level Up Games**.

Warface — товарный знак и собственность Crytek. Репозиторий **не распространяет игровой
клиент или извлечённые из него изображения**. Код проекта распространяется по лицензии MIT;
она не охватывает товарные знаки, названия, локализованные тексты и графику Warface.
Подробнее: [NOTICE](NOTICE.md).

<div align="center">
<br>
<img src="docs/assets/icons/star.svg" width="16" height="16" align="top" alt="" /> &nbsp;<sub>Если проект полезен, поставьте звезду на GitHub.</sub>
</div>
