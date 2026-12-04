# Задачи — «Поющий пласт»

Доска задач. Ведёт Архитектор. Исполнитель меняет только статус своей строки.

Кто чья карточка — [`AI_ASSIGNMENTS.md`](AI_ASSIGNMENTS.md).
Промты исполнителей — [`prompts/`](prompts/00-BASE.md).

Статусы: `ожидает` → `в работе` → `на приёмке` → `готово`. Отдельно: `снято`.
Строку `готово` ставит Архитектор после приёмки, не автор.

Те же карточки живут в GitHub Issues: https://github.com/Arkan-AAA/dungeon-jam/issues

---

## Этап 0. Заморозка

| ID | Роль | Задача | Пути | Статус |
|---|---|---|---|---|
| TASK-001 | AI-1 | Перенести пустые папки в `_Project/`, создать `_ThirdParty/` | `game/Assets/**` | готово |
| TASK-002 | ARCH | `.gitattributes` + SmartMerge для сцен | корень, `.git/config` | готово |
| TASK-003 | ARCH | Проверить сборку пустой сцены на Windows | `game/ProjectSettings/` | готово |
| TASK-004 | ARCH | Создать `docs/PROOF/`, `tools/build.ps1` | `docs/`, `tools/` | готово |
| TASK-005 | ARCH | `flags.json` со всеми флагами из глоссария | `StreamingAssets/content/` | готово |

**Гейт 0:** проект собирается в Windows-билд, тег `jam-start` на месте, `flags.json` создан.
Запуск на чистой Windows 10 проверяется на этапе 7, кадры пролога — этап 1.

---

## Этап 1. Каркас, меню, пролог

| ID | Роль | Задача | Пути | Статус |
|---|---|---|---|---|
| TASK-010 | AI-1 | `GameState`, `GameEvents` | `_Project/Core/` | готово |
| TASK-011 | AI-1 | `ContentLoader`, `BootLoader` | `_Project/Core/` | готово |
| TASK-012 | AI-1 | `PlayerMotor`, `PlayerLook`, `PlayerInteractor`, `Flashlight` | `_Project/Gameplay/` | готово |
| TASK-013 | AI-1 | `IInteractable` + дверь, записка, щиток | `_Project/Gameplay/` | готово |
| TASK-014 | AI-2 | Тестовая сцена: комната, куб-эталон, дверь, записка | `_Project/Scenes/` | готово |
| TASK-015 | ARCH | `SC_Menu`: три пункта — начать игру, настройки, выход (решение Владельца) | `_Project/UI/`, `Scenes/` | готово |
| TASK-016 | ARCH | `SC_Intro`, `IntroCardsUI`, `intro.json`, переход в Штольню | `_Project/UI/`, `StreamingAssets/content/` | готово |
| TASK-017 | ARCH | Импорт кадров пролога, пресеты, спрайты для `SC_Intro` | `_Project/Art/` | готово |
| TASK-065 | AI-4 | Пять кадров пролога: 1920×1080, без текста, палитра плана | `docs/ART/` | готово |
| TASK-018 | AI-1 | `SaveSystem`: `save.json`, чекпоинты, загрузка из меню | `_Project/Core/` | готово |

**Гейт 1:** меню работает, пролог листается стрелками, «Продолжить» грузит сейв.

---

## Этап 2. Вертикальный срез

| ID | Роль | Задача | Пути | Статус |
|---|---|---|---|---|
| TASK-020 | AI-2 | Блокинг Штольни: пещера, тоннель, обвал, дверь | `_Project/World/Z1/`, `Scenes/SC_Zone1_Mine` | готово |
| TASK-021 | AI-1 | Пробуждение в пещере и обвал: скрипты и триггеры | `_Project/Gameplay/` | на приёмке |
| TASK-022 | AI-3 | `voice_z1.json`: 4 реплики тира 1 | `StreamingAssets/content/` | готово |
| TASK-023 | AI-3 | `VoiceDirector`, `TrustSystem` | `_Project/Narrative/` | готово |
| TASK-024 | ARCH | `SubtitleUI`, `PromptUI` | `_Project/UI/` | готово |
| TASK-025 | AI-2 | Свет и туман зоны 1 | `_Project/World/Z1/` | готово |
| TASK-074 | AI-1 | `FlagTrigger` и флаг `met_listener` на входе в галерею | `_Project/Gameplay/` | готово |
| TASK-075 | AI-1 | Play Mode прогон Штольни и фиксы | `_Project/Gameplay/` | готово |

**Гейт 2:** два человека подряд проходят две минуты и понимают, что происходит.

---

## Этап 3. Контора и головоломка

| ID | Роль | Задача | Пути | Статус |
|---|---|---|---|---|
| TASK-030 | AI-2 | Блокинг Конторы, журнал, протокол, верстак, щиток | `_Project/World/Z2/`, `Scenes/SC_Zone2_Office` | готово |
| TASK-031 | AI-1 | `PowerPuzzle`: три предохранителя, питание, гермозатвор | `_Project/Gameplay/` | готово |
| TASK-032 | AI-3 | `notes.json`: журнал, протокол, записка Айгуль, записка у стены | `StreamingAssets/content/` | готово |
| TASK-033 | AI-3 | `voice_z2.json`: 4 реплики тира 2 | `StreamingAssets/content/` | готово |
| TASK-034 | AI-3 | `ArchiveReactor`: 3 реакции на привычки | `_Project/Narrative/` | готово |

**Гейт 3:** путь от пещеры до гермозатвора проходится без подсказок разработчика,
слова «алиби» и «алгоритм» найдены.

---

## Этап 4. Слухач

| ID | Роль | Задача | Пути | Статус |
|---|---|---|---|---|
| TASK-040 | AI-1 | `NoiseEmitter` (присед/шаг/бег/клик) | `_Project/Enemy/` | готово |
| TASK-041 | AI-1 | `ListenerAI`: NavMesh, слух, три состояния | `_Project/Enemy/` | готово |
| TASK-042 | AI-2 | Галерея: укрытия, три «кармана» тишины | `_Project/World/Z2/` | готово |
| TASK-043 | AI-2 | Модель Слухача из CC0, эмиссивные уши | `_Project/World/`, `Art/` | готово |
| TASK-044 | AI-1 | Чекпоинт после поимки, интеграция с `SaveSystem` | `_Project/Core/` | готово |

**Гейт 4:** тихо — проходится, на бегу — ловят, повтор не раздражает.

---

## Этап 5. Хор, инкубатор, финал

| ID | Роль | Задача | Пути | Статус |
|---|---|---|---|---|
| TASK-045 | AI-2 | Инкубатор: три капсулы, шкаф с трафаретом АРХИВ | `_Project/World/Z3/` | готово |
| TASK-050 | AI-2 | Собор, ядро, два алтаря | `_Project/World/Z3/`, `Scenes/SC_Zone3_Choir` | готово |
| TASK-051 | AI-3 | `voice_z3.json`: 6 реплик, включая инкубатор | `StreamingAssets/content/` | готово |
| TASK-052 | AI-3 | `endings.json` и тексты финалов по тиру | `StreamingAssets/content/` | готово |
| TASK-054 | AI-1 | `EndingManager`: выбор, тир, титры | `_Project/Core/` | готово |
| TASK-053 | AI-3 | `EndingUI`, `FadeUI`, экран финала | `_Project/UI/` | на приёмке |

**Гейт 5:** обе концовки достижимы, слово «инкубатор» видно и объяснено.

---

## Этап 6. Свет, звук, интерфейс

| ID | Роль | Задача | Пути | Статус |
|---|---|---|---|---|
| TASK-060 | AI-2 | Арт-пасс всех зон: палитра, эмиссия, туман | `_Project/World/**`, `Art/` | на приёмке |
| TASK-061 | AI-3 | Озвучка 23 реплик через ElevenLabs, второй голос | `_Project/Audio/Voices/`, `tools/voice/` | на приёмке |
| TASK-062 | AI-3 | Музыка из Flow, амбиент, SFX, микс, приглушение под пролог | `_Project/Audio/` | на приёмке |
| TASK-063 | AI-3 | Пауза, настройки, чувствительность, полный экран | `_Project/UI/` | на приёмке |

**Гейт 6:** без звука, по субтитрам, сюжет понятен.

---

## Этап 7. Стабилизация

| ID | Роль | Задача | Пути | Статус |
|---|---|---|---|---|
| TASK-070 | ARCH | Прогон на чистой Windows 10 | `docs/BACKLOG.md` | ожидает |
| TASK-071 | ARCH | Баг-лист по приоритетам | `docs/BACKLOG.md` | ожидает |
| TASK-072 | ARCH | Размер билда, компрессия текстур и кадров пролога | `ProjectSettings/`, `Art/` | ожидает |
| TASK-073 | все | Три полных прохождения без исключений | — | ожидает |
| TASK-076 | ARCH | Сборка демо-среза, тег `demo-0.1`, отчёт | `game/Builds/` | ожидает |

**Гейт 7:** ноль блокеров, ноль исключений, билд ≤ 300 МБ.

---

## Этап 8. Сдача

| ID | Роль | Задача | Пути | Статус |
|---|---|---|---|---|
| TASK-080 | ARCH | Страница itch.io с открытой загрузкой | — | ожидает |
| TASK-081 | ARCH | GitHub public, тег, README | корень | ожидает |
| TASK-082 | ARCH | Презентация PDF/PPTX, 8 слайдов | `docs/` | ожидает |
| TASK-083 | AI-4 | Трейлер MP4, 30–60 сек | `docs/` | на приёмке (`docs/trailer.mp4`, 57 с, 1920×1080, выложил AI-1) |
| TASK-084 | ARCH | Скриншоты трёх секретных слов | `docs/PROOF/` | ожидает |
| TASK-085 | Владелец | Репетиция питча на 3 минуты | — | ожидает |

**Гейт 8:** всё загружено до 13:00 5 декабря.

---

## Этап 9. Фиксы перед сдачей (4 декабря)

Аудит `main` `89bd692`: подробные карточки с шагами и критериями приёмки —
[`FIX_TASKS.md`](FIX_TASKS.md). Ниже — только сводка для доски.

| ID | P | Роль | Задача | Пути | Статус |
|---|---|---|---|---|---|
| FIX-001 | **P0** | AI-3 + ARCH | Экран финала `SC_Ending` отсутствует — выбор концовки ломает игру | `Core/EndingManager.cs`, `UI/EndingUI.cs`, `Scenes/SC_Ending.unity`, `ProjectSettings/` | ожидает |
| FIX-002 | **P0** | ARCH | Пересобрать Windows после последнего коммита (билд 12:41, коммит 13:15) | `game/Builds/` | ожидает |
| FIX-003 | P1 | AI-1 | «Продолжить» в меню: `SaveSystem.HasSave()` не используется | `UI/MenuController.cs`, `Scenes/SC_Menu.unity` | ожидает |
| FIX-004 | P1 | AI-3 + AI-1 | Доверие всегда 1: `TrustSystem` не в сценах, `followed_voice_*` не ставятся | `Narrative/TrustSystem.cs`, сцены | ожидает |
| FIX-005 | P1 | AI-3 | 11 из 14 реплик `voice_z*.json` не привязаны; в Хоре `FlagVoiceCue` от Z2 | `Audio/FlagVoiceCue.cs`, `Scenes/SC_Zone*.unity` | ожидает |
| FIX-006 | P1 | AI-3 | Меню и пролог без звука: `mus_title`, `mus_intro`, `intro_narr_*` не играют | `Scenes/SC_Menu`, `SC_Intro`, `Audio/`, `Narrative/` | ожидает |
| FIX-007 | P1 | AI-2 + AI-1 | В Штольне нет `WakeUpSequence`, `FlashlightPickup`, чекпоинта (есть в #78) | `Scenes/SC_Zone1_Mine`, `Editor/MineStorySetup.cs` | ожидает |
| FIX-008 | P1 | AI-3 | Настройки неполные: чувствительность и полный экран не из меню (есть в #78) | `UI/SettingsPanelUI.cs`, `Core/GameSettings.cs` | ожидает |
| FIX-009 | P1 | AI-1 | `EndingManager` помечает сейв завершённым до загрузки финала | `Core/EndingManager.cs` | ожидает |
| FIX-010 | P2 | AI-3 | Подсказки и пауза захардкожены вместо `ui.json` (есть в #78) | `UI/UiOverlay.cs`, `Scenes/` | ожидает |
| FIX-011 | P2 | AI-2 | Missing script `SceneProbe` на Player в Штольне | `Scenes/SC_Zone1_Mine` | ожидает |
| FIX-012 | P2 | AI-3 | `DemoEndTrigger`: 999 с, игрок ходит, триггер обходится | `UI/DemoEndUI.cs`, `Scenes/SC_Zone3_Choir` | ожидает |
| FIX-013 | P2 | ARCH | `productName: DungeonJam` вместо DEEP BELOW | `ProjectSettings/` | ожидает |
| FIX-014 | P2 | AI-3 + AI-2 | `mus_pursuit` не используется; обвал без звука/тряски в main | `Enemy/ListenerAI.cs`, `Gameplay/CollapseTrigger.cs` | ожидает |
| FIX-015 | P2 | ARCH | vSync и antiAliasing выключены | `ProjectSettings/QualitySettings.asset` | ожидает |
| FIX-016 | P3 | AI-2 | В Конторе нет `FadeInOnStart` | `Scenes/SC_Zone2_Office` | ожидает |
| FIX-017 | P3 | AI-3 | В меню английская строка управления | `Scenes/SC_Menu` | ожидает |

**Критический путь:** FIX-001 + FIX-009 → FIX-004 + FIX-005 → FIX-003 + FIX-007 →
FIX-006 → FIX-002. Остальное — по остатку времени.

Issues: FIX-001…009 — [#79–#87](https://github.com/Arkan-AAA/dungeon-jam/issues?q=FIX-),
P2/P3 — [#88](https://github.com/Arkan-AAA/dungeon-jam/issues/88).

---

## Правила доски

1. Одна карточка — один владелец. Два человека на карточку не садятся.
2. Карточка не начинается, пока не закрыт гейт предыдущего этапа.
3. Исполнитель двигает статус только у своей строки.
4. `снято` ставит Архитектор, с причиной в `DECISIONS.md`, если решение крупное.
5. Новая карточка появляется только через Архитектора.

---

## Ветки и приёмка (проверка 4 декабря)

Все ветки сливаются с `main` без текстовых конфликтов, но сцены Unity при этом
могут задвоить объекты. Ниже — что где лежит и что уже влито.

| Ветка / PR | Что несёт | Статус |
|---|---|---|
| `feat/opencode` | 23 реплики, 8 треков, `endings.json`, `voice_*.json`, `ui.json`, `VoiceDirector`, `TrustSystem`, `ArchiveReactor`, `EndingUI`, `PauseController`, `SettingsUI` | **влито** |
| `feat/ai-2-zone3-choir` (#70) | сцена `SC_Zone3_Choir`: собор, ядро, два алтаря, 98 объектов | **влито** |
| `feat/ai-2-zone3-incubator` | префабы капсул, шкаф АРХИВ, насечки | **влито** |
| `feat/ai-1-interact` (#72) | `PlayerInteractor` не цепляется за невидимые коллайдеры | **влито** |
| `feat/ai-2` | спрайты пролога с Preserve Aspect | **влито** |
| `feat/ai-1-prompts` (#78) | пробуждение, пауза, русское меню, фиксы Штольни, `ui.json`; вбирает #71, #73, #74, #75, #76, #77 | ждёт ручного переноса сцен |
| `feat/ai-2-task-060-art-pass` | арт-пасс Z1 и Z2: палитра, эмиссия жилы и ламп | ждёт ручного переноса сцен |
| `feat/ai-1-arch-fixes` (#71) | коллизия пещеры, BACKLOG гейта 1 | входит в #78 |

**Не подключено в сцены:** голос, музыка, пауза, финалы и записки Z3 лежат в проекте,
но ни один объект сцены их не вызывает. Это следующая работа.

> **Осторожно с #78.** В его ветке `EditorBuildSettings` содержит только 5 сцен
> (нет `SC_Zone3_Choir`), а `fullscreenMode: 3` — оконный режим. Мержить целиком
> нельзя: переносить только код (`MineStorySetup`, `CameraShake`, `GameSettings`,
> `SettingsPanelUI`, `UiStrings`, `UiText`, `PauseMenu`), сцены и `ProjectSettings`
> оставлять из `main`. Подробности — [`FIX_TASKS.md`](FIX_TASKS.md), блок «Открытые PR».
