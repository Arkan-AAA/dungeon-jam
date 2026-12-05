# Пакет фиксов перед сдачей — 4 декабря 2026

Аудит `main` **`89bd692`** (4 дек, 13:15) + открытые PR. Unity 6000.3.29f1, Windows x64.
Проверено: сцены через `unity command script eval`, консоль Unity, `tools/validate_content.py`,
`tools/check_ownership.py`, содержимое `Builds/Win64`, Build Settings.

Кому: **AI-1 «Каркас»**, **AI-2 «Мир»**, **AI-3 «Голос»**, **Архитектор**.
Формат карточки: симптом → где → шаги → приёмка → оценка.

> **Сначала прочитать блок «Открытые PR».** Часть P1/P2 уже исправлена в `#78`,
> но `#78` нельзя мержить целиком: он теряет `SC_Zone3_Choir` из Build Settings
> и ставит оконный режим. Нужен перенос кода, а не merge.

---

> **Статус на 5 декабря:** FIX-001, FIX-003…017 и FIX-002 закрыты.
> Финальная сборка — `game/Builds/Final/DEEP BELOW.exe`, 156 МБ, errors: [].

## Сводная таблица

| ID | P | Кому | Что | Оценка |
|---|---|---|---|---|
| FIX-001 | **P0** | AI-3 + ARCH | Экран финала `SC_Ending` отсутствует — выбор концовки ломает игру | 2–3 ч |
| FIX-002 | **P0** | ARCH | Финальная Windows-сборка сделана до последнего коммита | 1 ч |
| FIX-003 | P1 | AI-1 | В меню нет «Продолжить», `HasSave()` не используется | 1–2 ч |
| FIX-004 | P1 | AI-3 + AI-1 | Доверие всегда 1 → реплики Z2 и тиры 2–3 Z3 недоступны | 2–3 ч |
| FIX-005 | P1 | AI-3 | 11 из 14 реплик `voice_z*.json` не звучат: не привязаны или заблокированы тиром | 2–4 ч |
| FIX-006 | P1 | AI-3 | Меню и пролог без звука: `mus_title`, `mus_intro`, `intro_narr_*` не играют | 2–3 ч |
| FIX-007 | P1 | AI-2 + AI-1 | В Штольне нет пробуждения, подбора фонаря и чекпоинта | 1–2 ч |
| FIX-008 | P1 | AI-3 | Настройки неполные: чувствительность и полный экран недоступны из меню | 1–2 ч |
| FIX-009 | P1 | AI-1 | Сейв помечается завершённым до загрузки финала | 30 мин |
| FIX-010 | P2 | AI-3 | Тексты подсказок и паузы захардкожены вместо `ui.json` | 1 ч |
| FIX-011 | P2 | AI-2 | На Player в Штольне висит missing script `SceneProbe` | 15 мин |
| FIX-012 | P2 | AI-3 | `DemoEndTrigger`: надпись на 999 с, игрок ходит, триггер можно обойти | 1 ч |
| FIX-013 | P2 | ARCH | `productName: DungeonJam` вместо DEEP BELOW | 30 мин |
| FIX-014 | P2 | AI-3 + AI-2 | `mus_pursuit` не используется; обвал без звука и тряски в main | 1–2 ч |
| FIX-015 | P2 | ARCH | vSync и antiAliasing выключены | 30 мин |
| FIX-016 | P3 | AI-2 | В Конторе нет `FadeInOnStart` | 15 мин |
| FIX-017 | P3 | AI-3 | В меню английская строка управления | 15 мин |

**Критический путь до 13:00 5 декабря:** FIX-001 + FIX-009 → FIX-004 + FIX-005 →
FIX-003 + FIX-007 → FIX-006 → FIX-002. Остальное — по остатку времени.

---

## Открытые PR — не мержить вслепую

| PR | Ветка | Что важно |
|---|---|---|
| **#78** | `feat/ai-1-prompts` | Закрывает B-18 (Esc в конце демо → меню) и B-19 (подсказки из `ui.json`); несёт `MineStorySetup`, `CameraShake`, `GameSettings`, `SettingsPanelUI`, `UiStrings`, `UiText`, `PauseMenu`. **Но** в его `EditorBuildSettings` только 5 сцен (нет `SC_Zone3_Choir`), `fullscreenMode: 3` (окно), `productName: DungeonJam`. Мержить только код, сцены/настройки брать из main. |
| #77 | `feat/ai-1-buglist` | Баг-лист TASK-071, документы. |
| #76 | `feat/ai-1-menu-ru` | Русское меню, `ui.json`, `UiStrings`. |
| #75 | `feat/ai-1-wakeup` | Пробуждение, фонарь, тряска (B-05/B-06). |
| #74 | `feat/ai-1-pause` | Пауза и настройки (TASK-063). |
| #73 | `feat/ai-1-mine-bugs` | Упоры в крепь, офис в Build Settings. |
| #71 | `feat/ai-1-arch-fixes` | Коллизия пещеры. |

Порядок из тела #78: #76 → #77 → #75 → #74 → #73 → #71 → #78. После каждого шага —
проверка сцен: 6 сцен в Build Settings, `SC_Zone3_Choir` на месте, `fullscreenMode: 1`.

---

## Карточки

### FIX-001 · P0 · AI-3 (сцена/UI) + ARCH (Build Settings) · Экран финала `SC_Ending` отсутствует

**Симптом.** В Хоре на алтаре/ядре/капсуле удержать `E` 3 секунды → в консоли
`[EndingManager] сцена 'SC_Ending' не в Build Settings`; игрок остаётся в Хоре,
сейв уже помечен завершённым (`SaveSystem.MarkFinished()`), курсор и управление
не восстановлены. Обе концовки недостижимы, гейт 5 не закрыт.

**Где.**
- `game/Assets/_Project/Core/EndingManager.cs` — `endingScene = "SC_Ending"`, `LoadEnding()`.
- `game/Assets/_Project/UI/EndingUI.cs`, `FadeUI.cs` — экран готов, но сцены нет.
- `game/ProjectSettings/EditorBuildSettings.asset` — 6 сцен, `SC_Ending` нет.
- `game/Assets/_Project/Scenes/SC_Ending.unity` — файла нет (и в истории не было).
- `game/Assets/StreamingAssets/content/endings.json` — тексты есть; `end_voice_a/b` не подключены.

**Шаги.**
1. Создать `SC_Ending.unity`: Canvas (Screen Space Overlay), чёрный фон, `EndingUI`
   (`panel`, `body`, `fade`), `FadeUI`, `AudioListener`, две кнопки — «В МЕНЮ» и «ВЫХОД».
   Подписи — из `ui.json` (добавить `ui_ending_menu`, `ui_ending_quit`).
2. `EndingUI.autoShowOnStart = true`, `autoLoadFromStreamingAssets = true`;
   `FadeUI` — затемнение 1.5 с. `EndingUI` сам берёт `EndingManager.ChosenEnding` и тир.
3. Добавить `SC_Ending` в Build Settings после `SC_Zone3_Choir` (индекс 6, enabled).
4. `EndingManager`: `SaveSystem.MarkFinished()` вызывать **после** успешной загрузки
   сцены (или в `SC_Ending`), а не до. Если `!CanStreamedLevelBeLoaded` — не трогать
   сейв, показать `EndingUI` в текущей сцене как fallback, вернуть курсор.
5. Подключить `end_voice_a/b`: добавить строки в `voice_z3.json` (id `end_voice_a/b`,
   tier 1, `requires: []`) или отдельный `voice_ending.json` + `LocalContent.LoadVoice()`;
   в `SC_Ending` — `VoiceDirector` с этими клипами, играть по `ChosenEnding`.
6. Кнопки: «В МЕНЮ» → `SC_Menu` (`Time.timeScale = 1`, курсор свободен);
   «ВЫХОД» → `Application.Quit()`.

**Приёмка.**
- [ ] `end_a` (алтарь/ядро) и `end_b` (капсула) показывают текст, ошибок в консоли нет.
- [ ] Тир 1 и тир 3 дают разные тексты (`endings.json`).
- [ ] «В МЕНЮ» возвращает в меню, мышь свободна, `Time.timeScale == 1`.
- [ ] `SC_Ending` в Build Settings; Windows-сборка запускается.
- [ ] После выбора в консоли нет `error`.

**Оценка:** 2–3 ч. **Зависит:** FIX-009.

---

### FIX-002 · P0 · ARCH · Финальная Windows-сборка сделана до последнего коммита

**Симптом.** `game/Builds/Win64` записан 4 дек **12:41**, последний коммит `89bd692` —
**13:15**. Билд не содержит финальные правки сцен (маршрут, пауза). В Build Settings
билда 6 сцен, `SC_Ending` нет.

**Шаги.**
1. Дождаться FIX-001/003/004/005/007.
2. `Jam.EditorTools.BuildScript.BuildWindowsMenu()` (меню `Jam → Build Windows`).
3. Проверить `Builds/Win64/DungeonJam.exe`, размер, `DungeonJam_Data/StreamingAssets/content`
   (все JSON), число сцен, `DungeonJam_Data/globalgamemanagers`.
4. Прогнать на чистой Windows 10 (TASK-070): меню → пролог → Штольня → Контора → Хор →
   финал; Esc в каждой зоне; выход и «Продолжить».

**Приёмка.**
- [ ] Timestamp билда позже последнего коммита.
- [ ] 0 `error CS`, 0 исключений в Player.log.
- [ ] Маршрут проходится, обе концовки достижимы.
- [ ] Размер ≤ 300 МБ.

**Оценка:** 1 ч (плюс прогон на Windows).

---

### FIX-003 · P1 · AI-1 (Core/UI) · В меню нет «Продолжить»

**Симптом.** `SaveSystem.HasSave()` есть (`Core/SaveSystem.cs:23`), но нигде не
вызывается. В `SC_Menu` только `НАЧАТЬ ИГРУ / НАСТРОЙКИ / ВЫХОД`; `NewGame()` всегда
делает `SaveSystem.Clear()` (`UI/MenuController.cs:75`). После выхода прогресс нельзя
продолжить, хотя ТЗ и гейт 1 требуют пункт «Продолжить».

**Где.** `UI/MenuController.cs`, `Scenes/SC_Menu.unity`, `Core/SaveSystem.cs`,
`Core/GameState.cs`.

**Шаги.**
1. В `MenuController` добавить `ContinueGame()`:
   `if (!SaveSystem.HasSave()) return; if (!SaveSystem.Load()) return;`
   `var scene = SaveSystem.SceneForZone(GameState.Zone) ?? fallbackScene;`
   `SceneManager.LoadScene(scene);`
2. В `SC_Menu` добавить кнопку «ПРОДОЛЖИТЬ» над «НАЧАТЬ ИГРУ»: тот же шрифт/цвет/
   полупрозрачный фон, `onClick → ContinueGame`. В `Start()` скрывать/делать
   неинтерактивной, если `!HasSave()`.
3. Убедиться, что `GameState.Zone` пишется: в Z1 нет чекпоинта (FIX-007), поэтому
   сейв появляется только в Конторе (`cp_office_desk`). Для Z1 — чекпоинт или
   `WakeUpSequence` (он пишет `zone = "z1"`).
4. `NewGame()` оставить с `Clear()`, но при существующем сейве — подтверждение
   (опционально, если успеете).

**Приёмка.**
- [ ] Пройти до Конторы, выйти, запустить → «Продолжить» грузит `SC_Zone2_Office`
      на `cp_office_desk`.
- [ ] «Новая игра» стирает сейв и начинает с пролога.
- [ ] Без сейва кнопка неактивна/скрыта.
- [ ] После финала (`finished = true`) кнопки нет.

**Оценка:** 1–2 ч. **Зависит:** FIX-007 (для сейва в Z1).

---

### FIX-004 · P1 · AI-3 (Narrative) + AI-1 (сцены) · Доверие всегда 1, реплики Z2/Z3 заблокированы

**Симптом.** `TrustSystem` не стоит ни в одной сцене (проверено: `trust=False` в Z1/Z2/Z3).
`GameState.TrustTier` = 1. `VoiceDirector.TryPlay` отбрасывает `line.tier > TrustTier`
(`Narrative/VoiceDirector.cs:71`). Все 4 реплики `voice_z2.json` — tier 2; в
`voice_z3.json` tier 2/3 у пяти реплик. Итог: в Конторе голос почти молчит, в Хоре
недоступны `z3_voice_tier2_01`, `tier3_01`, `reveal`, `incubator`, `final`, финалы
по тиру 3 недостижимы. `TrustSystem` считает флаги `followed_voice_1..3`, но их
**никто не ставит** (`grep` находит только чтение).

**Где.** `Narrative/TrustSystem.cs`, `Narrative/VoiceDirector.cs`,
`Audio/FlagVoiceCue.cs`, `Audio/SceneAudioCue.cs`, `StreamingAssets/content/voice_z2.json`,
`voice_z3.json`, сцены Z1/Z2/Z3.

**Шаги.**
1. Повесить `TrustSystem` на объект `Audio`/`Narrative` в каждой игровой сцене
   (или на `SC_Boot` с `DontDestroyOnLoad`, если так решено; зафиксировать в `DECISIONS.md`).
2. Определить шаги доверия. Проще всего — считать шагами сами сюжетные флаги:
   `heard_first_call` (старт Z1), `read_journal` (Z2), `power_on` (Z2), а не
   `followed_voice_1..3`. Если оставлять `followed_voice_*`, ставить их в
   `TrustSystem.OnFlagSet` при этих трёх флагах — отдельный компонент не нужен.
   `heard_first_call` уже ставит `SceneAudioCue.startFlags` в Z1.
3. `FlagVoiceCue` опрашивает флаги в `Update`, поэтому реплика `read_journal` (tier 2)
   успеет после того, как `TrustSystem` поднимет тир в том же кадре. Если нет —
   `FlagVoiceCue` уже повторяет попытку каждый кадр, пока `TryPlay` возвращает false;
   проверить и не добавлять `played` до успеха.
4. `z2_voice_tier2_02` (`picked_flashlight`) ставится в Z1 до тира 2. Либо понизить
   её до tier 1, либо перенести на флаг после журнала. Решение — в `DECISIONS.md`.
5. Проверить сохранение: `SaveSystem` уже пишет `trust_tier` и восстанавливает его.

**Приёмка.**
- [ ] В Конторе после журнала `TrustTier == 2`, реплики `z2_*` звучат.
- [ ] После `power_on` `TrustTier == 3`.
- [ ] В Хоре звучат `z3_voice_tier2_01`, `tier3_01`, `reveal`, `incubator`, `final`.
- [ ] Финал показывает текст tier 3.
- [ ] `python3 tools/validate_content.py` зелёный.

**Оценка:** 2–3 ч. **Зависит:** FIX-005 (карта триггеров).

---

### FIX-005 · P1 · AI-3 (Narrative/Audio) · 11 из 14 реплик не звучат

**Симптом (точная карта).**
- **Z1:** `z1_voice_tier1_01` — старт (ок), `_02` — `read_note_1` (ок), `_03` и `_04` —
  **0 ссылок**.
- **Z2:** 4 реплики есть в `FlagVoiceCue`, но tier 2 (см. FIX-004).
- **Z3:** `z3_voice_tier1_01` — старт (ок); `tier2_01`, `tier3_01`, `reveal`,
  `incubator`, `final` — **0 ссылок**. При этом `FlagVoiceCue` в `SC_Zone3_Choir`
  содержит **флаги Z2** (`read_journal`, `picked_flashlight`, `read_protocol`,
  `power_on`) и `voiceId z2_*` — копипаста из Конторы. В Хоре эти флаги уже стоят,
  но реплики Z2 не про Хор.
- **Вне JSON:** `end_voice_a/b`, `intro_narr_01..06`, `intro_voice_00` — **0 ссылок**.
  Из 23 аудиофайлов реально звучат единицы.

**Шаги.**
1. **Z1:** `_03` — на новый флаг `z1_corridor` (`FlagTrigger` в коридоре после
   обвала; `met_listener` ставится только в Конторе и здесь не сработает);
   `_04` — на `FlagTrigger` у двери (`z1_at_door`); добавить пары в `FlagVoiceCue` Z1.
2. **Z3:** заменить `FlagVoiceCue` на Z3-пары:
   - `z3_voice_tier2_01` — `SceneAudioCue.startLines` (старт сцены);
   - `z3_voice_tier3_01` — после `read_journal` или на входе в собор при tier 3;
   - `z3_voice_reveal` — у ядра (`FlagTrigger` `z3_core`);
   - `z3_voice_incubator` — у капсулы (`z3_incubator`);
   - `z3_voice_final` — на `EndingChoice.onHoldStarted` или при выборе.
3. Одна реплика — один триггер, без дублей; `once` в JSON уже есть.
4. `end_voice_a/b` — в `SC_Ending` (FIX-001).
5. `intro_narr_*` — в `SC_Intro` (FIX-006).
6. Прогнать `python3 tools/validate_content.py` (проверяет наличие аудио и тиры Z3).

**Приёмка.**
- [ ] Каждая из 14 реплик `voice_z*.json` имеет триггер в сцене и звучит в прохождении.
- [ ] В `FlagVoiceCue` Хора нет записей Z2.
- [ ] Субтитры совпадают с текстом из JSON.
- [ ] `validate_content.py` зелёный.

**Оценка:** 2–4 ч. **Зависит:** FIX-004 (тиры).

---

### FIX-006 · P1 · AI-3 (Audio/UI) · Меню и пролог без звука

**Симптом.** `SC_Menu` — нет `MusicDirector`/`AudioSource` (`mus_title` не звучит),
есть только `AudioListener`. `SC_Intro` — нет ни `AudioSource`, ни `AudioListener`,
ни `VoiceDirector`; `mus_intro`, `intro_narr_01..06`, `intro_voice_00` не используются.
Пролог идёт в тишине, хотя `docs/BRIEF_INTRO.md` и `docs/MD/STORY.md` требуют голос
рассказчика.

**Где.** `Scenes/SC_Menu.unity`, `Scenes/SC_Intro.unity`, `UI/IntroCardsUI.cs`,
`Audio/MusicDirector.cs`, `Narrative/VoiceDirector.cs`, `Narrative/LocalContent.cs`,
`StreamingAssets/content/` (нет `voice_intro.json`).

**Шаги.**
1. **SC_Menu:** объект `Audio` с `AudioSource` (loop, `playOnAwake = false`) +
   `MusicDirector`; в `tracks` — `mus_title`; на старте `Play("mus_title")`.
2. **SC_Intro:** `AudioListener`, `AudioSource` для музыки + `MusicDirector`
   (`mus_intro`), `AudioSource` для голоса + `VoiceDirector` (клипы `intro_narr_01..06`,
   `intro_voice_00`).
3. Создать `voice_intro.json` по текстам `docs/MD/STORY.md` §«Пролог» (6 строк,
   tier 1, `requires: []`) и добавить файл в `LocalContent.LoadVoice()` — сейчас там
   жёстко `voice_z1..z3`.
4. `IntroCardsUI`: на `Apply()`/`CrossfadeTo` играть `intro_narr_0N` для карточки N;
   на 5-й — `intro_narr_06`, затем `intro_voice_00` («Малыш. Я здесь.») и переход в Z1;
   `Esc` — `VoiceDirector.Stop()` + остановить музыку.
5. `VoiceDirector.music` назначить, чтобы `MusicDirector.Duck` приглушал музыку под речью.
6. Если времени мало: минимум — `mus_title` + `mus_intro`; нарация — вторым шагом.

**Приёмка.**
- [ ] В меню звучит `mus_title`.
- [ ] В прологе — `mus_intro` и 6 реплик, каждая на своей карточке, без наложения.
- [ ] `Esc` обрывает звук.
- [ ] В `SC_Intro` нет warning «no audio listeners».
- [ ] `validate_content.py` не ругается на `voice_intro.json`.

**Оценка:** 2–3 ч.

---

### FIX-007 · P1 · AI-2 (сцена) + AI-1 (компоненты) · В Штольне нет пробуждения, подбора фонаря и чекпоинта

**Симптом (main).** В `SC_Zone1_Mine` нет `WakeUpSequence`, `FlashlightPickup`,
`Checkpoint`; фонарь горит со старта; `GameState.Zone` не устанавливается; сейва
в Z1 нет, «Продолжить» из Z1 невозможно. Классы уже есть:
`Gameplay/WakeUpSequence.cs`, `FlashlightPickup.cs`.

**Важно.** Это уже сделано в PR **#78** (`Assets/Editor/MineStorySetup.cs`,
`CameraShake.cs`, правки `PlayerLook`/`Flashlight`), но **не в main**, и #78 нельзя
мержить целиком. Взять код и прогнать генератор на main-сцене.

**Шаги.**
1. Перенести `MineStorySetup.cs` (и `CameraShake.cs`, если нужен) из
   `origin/feat/ai-1-prompts` в main.
2. Запустить `DeepBelow → Mine Story Setup` (или
   `-executeMethod Jam.EditorTools.MineStorySetup.Run`). Проверить объекты
   `WakeUp_Z1`, `FlashlightPickup_Z1`, `WakeStone_Z1`, фонарь `startOn = false`.
3. Добавить `Checkpoint` у старта (`cp_mine_start`, zone `z1`, spawn = Player) **или**
   сохранять зону в `WakeUpSequence.Start` (он уже пишет `GameState.Zone = "z1"`),
   чтобы «Продолжить» работало.
4. Проверить маршрут: старт → кашель/подъём → подбор фонаря → обвал (тряска) → дверь.

**Приёмка.**
- [ ] На старте камера лежит и поднимается, управление возвращается.
- [ ] Фонарь выключен, подбирается у камня, флаг `picked_flashlight` ставится.
- [ ] `GameState.Zone == "z1"`; сейв создаётся.
- [ ] Маршрут проходится без упоров.

**Оценка:** 1–2 ч (после переноса #78). **Связано:** FIX-003.

---

### FIX-008 · P1 · AI-3 (UI) · Настройки неполные

**Симптом.** `UI/SettingsUI.cs` не стоит ни в одной сцене (guid не найден); в меню
только громкость (`VolumeSlider`), чувствительность мыши не меняется, полный экран —
только кнопкой в паузе. В PR #78 есть `SettingsPanelUI.cs` + `GameSettings.cs` —
перенести.

**Шаги.**
1. Перенести `GameSettings.cs` и `SettingsPanelUI.cs` из #78.
2. В `SC_Menu` в `SettingsPanel` добавить `SensitivitySlider` и `FullscreenToggle`,
   повесить `SettingsPanelUI`; `volumeSlider` оставить/подключить.
3. В паузе — те же настройки (или кнопка «Настройки»), `PauseMenu` из #78.
4. `PlayerLook` должен читать `GameSettings.LookSensitivity` (в #78 есть правка).
5. `Screen.fullScreen` применять при старте (`GameSettings.Awake`).

**Приёмка.**
- [ ] В меню и паузе меняются громкость, чувствительность, полный экран.
- [ ] Значения сохраняются в PlayerPrefs и применяются после перезапуска.
- [ ] `Esc` закрывает панель.

**Оценка:** 1–2 ч.

---

### FIX-009 · P1 · AI-1 (Core) · Сейв помечается завершённым до загрузки финала

**Симптом.** `EndingManager.Choose()` делает `SaveSystem.MarkFinished()`
(`Core/EndingManager.cs:47`), затем `LoadEnding()`. Если сцена не загрузилась, сейв уже
`finished = true` → «Продолжить» исчезнет, прогресс потерян.

**Шаги.** Перенести `MarkFinished()` в `SC_Ending` (после успешной загрузки) или
вызывать только при `CanStreamedLevelBeLoaded`; при ошибке — не трогать сейв,
показать `EndingUI` в текущей сцене.

**Приёмка.**
- [ ] При отсутствии `SC_Ending` сейв остаётся `finished = false`.
- [ ] После успешного финала — `true`.

**Оценка:** 30 мин. **Входит в** FIX-001.

---

### FIX-010 · P2 · AI-3 · Тексты подсказок и паузы захардкожены

**Симптом.** `UI/UiOverlay.cs:72-77` возвращает русские строки `[E] прочитать` и т. д.
вместо `ui.json`; подписи паузы (`Пауза`, `Продолжить`, `Полный экран`,
`В главное меню`) захардкожены в `SC_Zone*.unity`. В #78 это закрыто
(`UiStrings`, `UiText`, `ui.json`).

**Шаги.** Перенести `UiStrings.cs`/`UiText.cs` и правки `UiOverlay`/`PauseMenu` из #78;
добавить в `ui.json` ключи `ui_pause_title/resume/fullscreen/menu`, `ui_ending_menu/quit`,
`ui_demo_end`.

**Приёмка.** В C# нет русских строк интерфейса; все подписи совпадают с `ui.json`.

**Оценка:** 1 ч. **Может быть закрыто** переносом #78.

---

### FIX-011 · P2 · AI-2 · На Player в Штольне висит missing script `SceneProbe`

**Симптом.** В `SC_Zone1_Mine` на `Player` есть компонент с
`m_EditorClassIdentifier: Assembly-CSharp::DeepBelow.Core.SceneProbe`, класса
`SceneProbe` в проекте нет. В консоли: «Script attached to 'Player' … is missing».

**Шаги.** Удалить компонент с `Player` (или восстановить класс, если он нужен).
Проверить, что после удаления `Player` сохраняет `PlayerMotor/Look/Interactor/NoiseEmitter`.

**Приёмка.** 0 предупреждений «missing script» по сценам.

**Оценка:** 15 мин.

---

### FIX-012 · P2 · AI-3 · `DemoEndTrigger`: надпись без затемнения, игрок ходит, триггер можно обойти

**Симптом.** В main `DemoEndUI.Show()` показывает «КОНЕЦ ДЕМО» на 999 с, освобождает
курсор, но не останавливает игрока и не ведёт в меню по `Esc`. Триггер — бокс
4 × 2.4 × 2 на `z = 14.6` в соборе шириной 30 м, его можно обойти. В #78 `Esc` уже
ведёт в меню (`PauseMenu`).

**Шаги.** Перенести `DemoEndUI`/`PauseMenu` из #78; добавить затемнение (`FadeUI`),
остановку `PlayerMotor`/`PlayerLook`/`PlayerInteractor` или `Time.timeScale = 0`
(с осторожностью — пауза), «Esc → SC_Menu», `Time.timeScale = 1`, курсор свободен.
Триггер сделать на всю ширину прохода или поставить у выхода.

**Приёмка.** После надписи игрок не ходит; `Esc` → меню; `timeScale == 1`; надпись
не перекрывает финальный экран.

**Оценка:** 1 ч. **Может быть закрыто** переносом #78.

---

### FIX-013 · P2 · ARCH · `productName: DungeonJam` вместо DEEP BELOW

**Симптом.** `ProjectSettings/ProjectSettings.asset:16 productName: DungeonJam`;
в меню — «DEEP BELOW». Окно, ярлык, папка с данными и exe называются DungeonJam.

**Шаги.** `productName: DEEP BELOW`; при необходимости
`BuildScript.ExecutableName = "DeepBelow.exe"` (или оставить `DungeonJam.exe`,
если так удобнее для загрузки); проверить `companyName`, `bundleVersion 0.1.0`,
иконку.

**Приёмка.** Окно/ярлык/имя exe = DEEP BELOW; сборка проходит; путь в `Builds/Win64`
не ломает `tools/build.sh`.

**Оценка:** 30 мин.

---

### FIX-014 · P2 · AI-3 + AI-2 · `mus_pursuit` не используется; обвал без звука и тряски

**Симптом.** `mus_pursuit` есть в `MusicDirector.tracks` (8 треков), но 0 ссылок в
коде/сценах. `CollapseTrigger.rumble = null`, `onCollapse` пуст (main). В #78
`CameraShake` вешается на `onCollapse`.

**Шаги.**
1. `ListenerAI`: добавить `UnityEvent onChaseStarted` / `onChaseLost`; в сцене
   Конторы — `MusicDirector.Play("mus_pursuit")` / `Play("mus_mine")`.
2. `CollapseTrigger`: назначить `rumble` (AudioSource с гулом) и `onCollapse`
   (CameraShake + при желании флаг/реплика).
3. Проверить, что музыка не конфликтует с `SceneAudioCue`.

**Приёмка.** При погоне музыка меняется, при потере — возвращается; обвал со звуком
и тряской; нет `[MusicDirector] нет трека`.

**Оценка:** 1–2 ч.

---

### FIX-015 · P2 · ARCH · vSync и antiAliasing выключены

**Симптом.** `ProjectSettings/QualitySettings.asset`: `vSyncCount: 0`,
`antiAliasing: 0` во всех уровнях. На Windows возможен разрыв/зубцы.

**Шаги.** Включить `vSyncCount: 1` и `antiAliasing: 2` (или 4) для уровня,
который используется в билде; проверить fps на целевом ноутбуке.

**Приёмка.** Нет разрывов, fps стабилен, картинка не «звенит» на краях.

**Оценка:** 30 мин.

---

### FIX-016 · P3 · AI-2 · В Конторе нет `FadeInOnStart`

**Симптом.** В `SC_Zone1_Mine` и `SC_Zone3_Choir` есть `FadeInOnStart`, в
`SC_Zone2_Office` — нет; вход из Штольни без затемнения.

**Шаги.** Добавить `FadeInOnStart` на `Fade`-канвас Конторы (или включить затемнение
в `ScenePortal`).

**Приёмка.** Вход в Контору с плавным затемнением, как в Z1/Z3.

**Оценка:** 15 мин.

---

### FIX-017 · P3 · AI-3 · В меню английская строка управления

**Симптом.** `SC_Menu`, подпись под кнопками:
`WASD  MOVE      MOUSE  LOOK      F  FLASHLIGHT      E  INTERACT` — на английском,
остальной интерфейс русский.

**Шаги.** Заменить на `WASD — движение · мышь — взгляд · F — фонарь · E — действие`
(или вынести в `ui.json`).

**Приёмка.** В меню нет английских строк, кроме названия DEEP BELOW.

**Оценка:** 15 мин.

---

## Что проверено — это не баги (не тратить время)

- **Маршрут трёх зон проходим** без телепортов: старт → дверь → 3 предохранителя →
  щиток → гермозатвор → Хор → «КОНЕЦ ДЕМО» (проверено контроллером 4 дек).
- **Esc работает** в каждой игровой сцене: первое нажатие — пауза (`Time.timeScale = 0`),
  второе — возврат; проверено реальными нажатиями, не вызовом метода.
- **`Note.onRead` пустой — не баг:** `Note.Interact()` сам вызывает
  `UiOverlay.ShowNote(noteId)` (`Gameplay/Note.cs:36`), текст показывается.
- **`EndingChoice` — не автотриггер:** выбор по удержанию `E` 3 с; 4 точки выбора
  (2 алтаря, ядро, капсула) — норма.
- **`CatchRespawner.lockOnCaught` — 4 компонента** (`PlayerMotor`, `PlayerLook`,
  `PlayerInteractor`, `Flashlight`) — корректно.
- **Чекпоинты зон:** `cp_office_desk`/`cp_gallery_entry` — `z2`, `cp_choir_entry` — `z3`.
- **NavMesh:** `agent.isOnNavMesh == false` в edit mode — не приговор; данные есть
  (bounds ≈ `(-5.7, 0, 20.4)..(5.7, 2.8, 54.7)`, `SamplePosition(0,0,43)` попадает).
  Проверять в Play Mode, а не по редактору.
- **`DemoEndTrigger` стоит на `z = 14.6` — после ядра** (`z ≈ 11.9`), а не перед
  алтарями (`z ≈ 1`). Прежнее утверждение «раньше алтарей» неверно.
- **Атрибуция:** ElevenLabs и Google Flow зафиксированы в `docs/ASSETS.md` и
  `docs/AUDIO_ELEVENLABS.md`; `Project_Documentation.docx` не трогать.

---

## Как проверять

```bash
cd /home/you/gamejam

# контент и границы
python3 tools/validate_content.py
python3 tools/check_ownership.py

# консоль Unity (ошибки/предупреждения)
unity command console status --project-path game --format json
unity command console get --level error --since 300 --project-path game --format json

# точечная проверка сцены (пример: пауза и голос)
cat > /tmp/opencode/check.cs <<'EOF'
var s = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(
    "Assets/_Project/Scenes/SC_Zone1_Mine.unity");
return "pause=" + (Object.FindFirstObjectByType<DeepBelow.UI.PauseController>() != null)
     + " voice=" + (Object.FindFirstObjectByType<DeepBelow.Narrative.VoiceDirector>() != null);
EOF
unity command script eval --file /tmp/opencode/check.cs --project-path game --format json

# сборка Windows
# Unity: меню Jam → Build Windows, или
# -executeMethod Jam.EditorTools.BuildScript.BuildWindowsCli
```

**Definition of Done для любой карточки:**
- код компилируется, 0 `error CS`;
- `validate_content.py` и `check_ownership.py` зелёные (если контент/пути);
- затронутая зона проходится в Play Mode;
- в консоли нет новых `error`/`warning` по теме;
- приложен манифест `CHANGED / UNVERIFIED / NEXT`;
- ничего вне своих путей не изменено.
