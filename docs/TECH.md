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
│   ├── Core/            GameState, GameEvents, ContentLoader, BootLoader
│   ├── Gameplay/        игрок, взаимодействия, головоломка
│   ├── Narrative/       VoiceDirector, TrustSystem, ArchiveReactor
│   ├── Enemy/           ListenerAI, NoiseEmitter
│   ├── UI/              субтитры, подсказки, финал
│   ├── World/Z1 Z2 Z3/  префабы окружения
│   ├── Art/             материалы, текстуры
│   ├── Audio/           Voices, Ambience, SFX
│   └── Scenes/
├── StreamingAssets/content/   JSON, имя папки менять нельзя
├── _ThirdParty/               импорт паков, руками не править
└── Settings/                  URP-ассеты, только A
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
        public static int TrustTier;          // 1..3
        public static string Zone;            // "z1" | "z2" | "z3"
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

Схема реплики:

```json
{
  "id": "z2_voice_tier2_03",
  "tier": 2,
  "text": "Малыш, не свети так — оно слышит.",
  "clip": "z2_tier2_03.ogg",
  "requires": ["read_journal"],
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

`ListenerAI`: `Idle → Investigate → Chase`. Скорость 3.6 м/с, игрок 3.2 / бег 5.0.
Догнал — `GameEvents.PlayerCaught`, возврат к чекпоинту зоны через 2 секунды.

---

## 6. Сцены

| Сцена | Владелец | Переход |
|---|---|---|
| `SC_Boot` | AI-1 | грузит JSON, `LoadScene("SC_Zone1_Mine")` |
| `SC_Zone1_Mine` | AI-2 | в `SC_Zone2_Office` по триггеру |
| `SC_Zone2_Office` | AI-2 | в `SC_Zone3_Choir` |
| `SC_Zone3_Choir` | AI-2 | в `SC_Ending` по финальному выбору |
| `SC_Ending` | AI-3 | в меню или выход |

Состояние между сценами — только `static GameState`. Никаких ссылок на объекты прошлой
сцены.

---

## 7. Настройки Unity (делает A один раз)

1. `Editor → Asset Serialization = Force Text`, `Version Control = Visible Meta Files`,
   `Line Endings = Unix`.
2. `.gitattributes` с `merge=unityyamlmerge` для `*.unity`, `*.prefab`, `*.asset`.
3. `git config merge.unityyamlmerge.driver` с путём к `UnityYAMLMerge`.
4. Quality: один уровень, тени только у фонарика и ближних ламп.
5. Player: `1920×1080`, оконный режим по умолчанию, `Alt+Enter`, курсор захвачен.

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
