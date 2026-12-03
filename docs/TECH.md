# Технические соглашения — «Поющий пласт»

Замороженная часть проекта. Меняется только Архитектором, с записью в `DECISIONS.md`.

---

## 1. Стек

| Компонент | Версия | Примечание |
|---|---|---|
| Unity | 6000.3.29f1 | Unity 6.3 |
| URP | 17.3 | Renderer: 3D |
| Cinemachine | 3.1.8 | `CinemachineCamera`, не `VirtualCamera` |
| Input System | 1.20 | только новый Input System |
| AI Navigation | 2.0 | NavMesh для Слухача |
| Цветовое пространство | Linear | не менять |
| Сборка | Windows x64, Mono | IL2CPP только если останется время |

Запрещено добавлять пакеты без записи в `DECISIONS.md`. Любой новый пакет — риск
пересборки у всех.

---

## 2. Структура

```
game/Assets/
├── _Project/
│   ├── Core/            GameState, GameEvents, ContentLoader, BootLoader, SaveSystem
│   ├── Gameplay/        игрок, взаимодействия, головоломка
│   ├── Narrative/       VoiceDirector, TrustSystem, ArchiveReactor
│   ├── Enemy/           ListenerAI, NoiseEmitter
│   ├── UI/              меню, пролог, субтитры, подсказки, финал
│   ├── World/Z1 Z2 Z3/  префабы окружения
│   ├── Art/             материалы, текстуры
│   ├── Audio/           Voices, Ambience, SFX
│   ├── Materials/       материалы вне Art (перенесены из шаблона)
│   ├── Prefabs/         общие префабы
│   ├── Scripts/         мелкие скрипты вне Core/Gameplay
│   └── Scenes/          SC_Boot, SC_Zone*, SC_Menu, SC_Intro, SC_Ending
├── StreamingAssets/content/   JSON, имя папки менять нельзя
├── _ThirdParty/               импорт паков, руками не править
└── Settings/                  URP-ассеты, только Архитектор
```

Правило: всё, что мы написали, лежит в `_Project/` или `StreamingAssets/`. Всё, что
скачали, — в `_ThirdParty/`. Смешение запрещено: иначе обновление пака затирает наш код.

---

## 3. API (заморожен)

```csharp
namespace DeepBelow.Core
{
    public static class GameState
    {
        public static int TrustTier { get; set; }   // 1..3, сеттер публикует TrustChanged
        public static string Zone { get; set; }     // "z1" | "z2" | "z3", публикует ZoneEntered
        public static bool HasFlag(string id);
        public static void SetFlag(string id);
        public static void Reset();
    }

    public static class GameEvents
    {
        public static event Action<int> TrustChanged;
        public static event Action<string> FlagSet;
        public static event Action<string> ZoneEntered;
        public static event Action<string> LineFinished;
        public static event Action<string> PlayerCaught;
    }
}

namespace DeepBelow.Gameplay
{
    public interface IInteractable
    {
        string Prompt { get; }
        bool CanInteract(GameObject actor);
        void Interact(GameObject actor);
    }

    public interface INoiseSource
    {
        float NoiseLevel { get; }   // 0..3
    }
}
```

**Запрещено:** `FindObjectOfType`, `GameObject.Find`, статические ссылки на объекты сцены,
менеджеры-синглтоны, `DontDestroyOnLoad` для игровых объектов.

**Разрешено:** `GameEvents`, `GameState`, `[SerializeField]`, ссылки внутри префаба.

---

## 4. Данные

Контент — JSON в `Assets/StreamingAssets/content/`, читается `ContentLoader` один раз на
`SC_Boot`.

| Файл | Содержимое | Владелец |
|---|---|---|
| `voice_z1.json` | реплики Штольни | AI-3 |
| `voice_z2.json` | реплики Конторы | AI-3 |
| `voice_z3.json` | реплики Хора | AI-3 |
| `notes.json` | 6 записок | AI-3 |
| `endings.json` | 2 концовки | AI-3 |
| `flags.json` | список допустимых флагов | AI-3 |
| `intro.json` | карточки пролога: кадр, реплика, задержка | AI-3 |

Схема реплики:

```json
{
  "id": "z2_voice_tier2_03",
  "tier": 2,
  "text": "Тебя там не было. Так написали. Так было проще.",
  "clip": "z2_voice_tier2_03.ogg",
  "requires": ["read_protocol"],
  "once": true,
  "priority": 5
}
```

Ограничения: `text` ≤ 120 символов, `tier` 1..3, `priority` 1..9, `id` уникален глобально.

---

## 5. Шум и Слухач

| Действие | `NoiseLevel` | Слышимость |
|---|---|---|
| присед | 0.2 | 2 м |
| шаг | 1.0 | 10 м |
| бег | 2.5 | 25 м |
| клик фонарика | 0.5 (импульс) | 5 м |
| дверь | 1.5 (импульс) | 15 м |

Тайминги Слухача (значения по умолчанию, поля в инспекторе):

| Параметр | Значение |
|---|---|
| Скорость проверки / погони | 3.6 / 4.4 м/с |
| Подтверждение погони | 1.5 с |
| Потеря следа | 3 с |
| Вслушивание на точке | 3 с |
| Дистанция поимки | 1.2 м |

`ListenerAI`: `Idle → Investigate → Chase`. Скорость 3.6 м/с, игрок 3.2 / бег 5.0.
Догнал — `GameEvents.PlayerCaught`, возврат к чекпоинту зоны через 2 секунды.

---

## 6. Сцены

| Сцена | Владелец | Переход |
|---|---|---|
| `SC_Boot` | AI-1 | грузит JSON и сейв, `LoadScene("SC_Menu")` |
| `SC_Menu` | AI-3 | «Продолжить» → зона из сейва; «Новая игра» → `SC_Intro`; «Пролог» → `SC_Intro` без игры |
| `SC_Intro` | AI-3 | после карточек → `SC_Zone1_Mine`; `Esc` — пропустить |
| `SC_Zone1_Mine` | AI-2 | в `SC_Zone2_Office` по триггеру |
| `SC_Zone2_Office` | AI-2 | в `SC_Zone3_Choir` |
| `SC_Zone3_Choir` | AI-2 | в `SC_Ending` по финальному выбору |
| `SC_Ending` | AI-3 | в меню или выход |

**Видео в игре нет.** Пролог — пять картинок на Canvas (`Image` + `Text` + `AudioSource`),
без `VideoPlayer` и без MP4. Это снимает зависимость от кодека и чужого монтажа.

Состояние между сценами — только `static GameState`. Никаких ссылок на объекты прошлой
сцены.

---

## 7. Настройки Unity (делает Архитектор один раз)

1. `Editor → Asset Serialization = Force Text`, `Version Control = Visible Meta Files`,
   `Line Endings = Unix`.
2. `.gitattributes` с `merge=unityyamlmerge` для `*.unity`, `*.prefab`, `*.asset`.
3. `git config merge.unityyamlmerge.driver` с путём к `UnityYAMLMerge`.
4. Quality: один уровень, тени только у фонарика и ближних ламп.
5. Player: `1920×1080`, оконный режим по умолчанию, `Alt+Enter`, курсор захвачен.

---

## 7.1. Сохранение

`SaveSystem` пишет `save.json` в `Application.persistentDataPath`:

```json
{
  "version": 1,
  "zone": "z2",
  "checkpoint": "cp_office_desk",
  "trust_tier": 2,
  "flags": ["seen_intro", "read_journal", "power_on"],
  "finished": false,
  "saved_at": "2026-12-05T10:20:00+05:00"
}
```

API:

```csharp
namespace DeepBelow.Core
{
    public static class SaveSystem
    {
        public static string Checkpoint { get; }
        public static bool HasSave();                 // для «Продолжить»
        public static void Save(string checkpointId);
        public static bool Load();                    // false — сейва нет или он завершён
        public static void Clear();                   // новая игра
        public static void MarkFinished();            // финал
        public static string SceneForZone(string z);  // "z1" → "SC_Zone1_Mine"
    }
}
```

Правила:

1. Автосохранение на чекпоинтах и при переходе между зонами, не по таймеру.
2. «Продолжить» активно, если файл есть и `finished == false`.
3. «Новая игра» при существующем сейве спрашивает подтверждение и перезаписывает.
4. `seen_intro` хранится в сейве, а не в реестре: пролог показывается один раз на прохождение.
5. Финал ставит `finished: true`; меню снова предлагает «Новую игру».

## 7.2. Пролог

`intro.json` — массив карточек:

```json
{
  "pages": [
    {"image": "intro_01", "line": "intro_narr_01", "subtitle": "…"},
    {"image": "intro_01", "line": "intro_narr_02", "subtitle": "…"}
  ]
}
```

`IntroCardsUI`: ←/→ или клик по краям, точки прогресса, `Esc` — пропустить
с подтверждением. Смена карточки — кроссфейд 0.35 с. Звук карточки гаснет за 0.25 с
при досрочном листании.

---

## 8. Ловушки

| Ловушка | Лечение |
|---|---|
| Розовые материалы после импорта | Render Pipeline Converter или вручную URP Lit |
| Масштаб 100× | Convert Units при импорте, эталон — куб 1×1×1 |
| Анимации Mixamo не играют | риг `Humanoid`, не `Generic` |
| `.meta` потерялись | не двигать ассеты, восстановить из git |
| Сцена конфликтует при мерже | SmartMerge + один владелец |
| Билд 600 МБ | текстуры 1024, исходники вне `Assets/` |
| Тени «съедают» FPS | только ближние источники, дальние без теней |

---

## 9. Ограничения производительности

| Метрика | Цель |
|---|---|
| FPS | 60 на GTX 1050 / встроенной графике ноутбука |
| Draw calls | < 800 |
| Полигоны в кадре | < 300k |
| Источники света с тенями | ≤ 4 одновременно |
| Размер билда | ≤ 300 МБ |
| Время загрузки зоны | ≤ 3 секунды |

Если не укладываемся — сначала режем тени, потом декор, потом дальность тумана.
