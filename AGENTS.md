# AGENTS.md — правила проекта «Поющий пласт»

Этот файл читается первым. Он один для всех: для людей и для любого ИИ-ассистента,
который открывает этот репозиторий.

Проект: 3D-хоррор «Поющий пласт» (DEEP BELOW), Dungeon Game Jam SU 2026.
Движок: Unity 6000.3.29f1, URP 17.3. Сдача: 5 декабря 13:00.

---

## Пять мест в проекте

| Место | Кто | Промт | Зона |
|---|---|---|---|
| **ARCH** | Архитектор — ведущий агент | [`docs/prompts/00-BASE.md`](docs/prompts/00-BASE.md) | план, API, задачи, приёмка, интеграция |
| **AI-1** | «Каркас» — техлид | [`docs/prompts/AI-1-CORE.md`](docs/prompts/AI-1-CORE.md) | `Core`, `Gameplay`, `Enemy`, `SC_Boot` |
| **AI-2** | «Мир» — зоны и свет | [`docs/prompts/AI-2-WORLD.md`](docs/prompts/AI-2-WORLD.md) | `World`, `Art`, `SC_Zone*` |
| **AI-3** | «Голос» — сюжет и звук | [`docs/prompts/AI-3-VOICE.md`](docs/prompts/AI-3-VOICE.md) | `Narrative`, `Audio`, `StreamingAssets/content` |
| **AI-4** | «Сдача» — UI и упаковка | [`docs/prompts/AI-4-SHIP.md`](docs/prompts/AI-4-SHIP.md) | `UI`, `tools`, `docs/PROOF`, сборка |

Владелец — **Arkan-AAA** (github.com/Arkan-AAA). Он не исполнитель: утверждает,
запрещает, репетирует питч. Слово последнее.

Кто какую карточку делает — [`docs/AI_ASSIGNMENTS.md`](docs/AI_ASSIGNMENTS.md).

---

## Как выдать промт исполнителю

1. Открыть файл его роли в `docs/prompts/` — он самодостаточен, в нём уже есть общая часть.
2. Скопировать **целиком** в новый чат. Ничего не сокращать: проверка возможностей
   и запреты — не украшение, а рабочий механизм.
3. Дать доступ к репозиторию, если он есть. Если нет — работать через человека.
4. Первый ответ исполнителя — отчёт о возможностях и границах, а не код.
5. После первого ответа выдать одну карточку из `docs/TASKS.md` или issue.

Промты собираются скриптом:

```bash
python3 tools/build_prompts.py          # пересобрать
python3 tools/build_prompts.py --check  # проверить, что не разъехались
```

Источник правды — `docs/prompts/parts/base.md` и `role-N.md`. Собранные файлы руками
не правятся: правка потеряется при следующей сборке.

---

## Главное, что должен знать любой ИИ

1. Ты работаешь **в своих путях**. Всё остальное — только чтение.
2. Не перемещай, не переименовывай и не удаляй ассеты и `.meta`.
3. `ProjectSettings/`, `Packages/`, `Assets/Settings/`, `Assets/_ThirdParty/` — не твои.
4. Не создавай синглтоны и менеджеры. Нужен — заявка в `docs/REQUESTS.md`.
5. Не меняй публичные сигнатуры из `docs/TECH.md`. Нужно — заявка.
6. Сначала план на 3–7 строк, потом работа. Один ответ — один шаг.
7. Не выдумывай API. Не уверен — «требует проверки».
8. Не пушишь, не мержишь, не делаешь `reset` и `checkout` чужих ветвей.
9. Комментарии по-русски, идентификаторы по-английски.
10. Тексты игры — только в JSON. Реплики в C# не хардкодятся.
11. Ничего не «улучшай» попутно — строка в `docs/BACKLOG.md`.
12. Свою идею не внедряй: `docs/PROPOSALS.md`, затем «да» от Владельца.
13. В конце ответа — манифест `CHANGED / UNVERIFIED / NEXT`.
14. План, API, задачи и приёмка — только у Архитектора.

Полный текст правил с объяснениями — в промте роли, раздел 6.

---

## Порядок чтения

| # | Файл | Зачем |
|---|---|---|
| 1 | `AGENTS.md` | этот файл, места в команде и запреты |
| 2 | `docs/prompts/<своя роль>.md` | полный контракт твоей роли |
| 3 | `docs/GLOSSARY.md` | как называются вещи |
| 4 | `docs/DECISIONS.md` | что уже решено и почему |
| 5 | `docs/AI_ASSIGNMENTS.md` | чья карточка |
| 6 | `docs/TECH.md` | API, события, структура |
| 7 | `docs/MD/STORY.md` | сюжет, реплики, записки, финалы |
| 8 | `docs/MD/DEEP_BELOW_PLAN.md` | игра целиком: этапы, резка, сдача |

---

## Кто главный

| Кто | Права | Чего не может |
|---|---|---|
| Владелец — [Arkan-AAA](https://github.com/Arkan-AAA) | утверждает, запрещает, меняет курс | — |
| Архитектор | план, API, задачи, приёмка, мержи | крупные изменения без согласия Владельца |
| Исполнитель | свои пути, заявки, предложения | менять план, трогать чужое, пушить в `main` |

Спорные вопросы решает Владелец (Arkan-AAA). Технические — Архитектор.

---

## Быстрые ссылки

- Промты: [`docs/prompts/`](docs/prompts/00-BASE.md) · [распределение задач](docs/AI_ASSIGNMENTS.md)
- Сюжет: [`docs/MD/STORY.md`](docs/MD/STORY.md)
- Озвучка: [`docs/AUDIO_ELEVENLABS.md`](docs/AUDIO_ELEVENLABS.md) · [`tools/voice/tts.py`](tools/voice/tts.py)
- Музыка: [`docs/AUDIO_MUSIC.md`](docs/AUDIO_MUSIC.md) · [`tools/audio/music_plan.json`](tools/audio/music_plan.json)
- План игры: [`docs/MD/DEEP_BELOW_PLAN.md`](docs/MD/DEEP_BELOW_PLAN.md)
- Контракт: [`docs/AI_CONTRACT.md`](docs/AI_CONTRACT.md)
- Технические соглашения: [`docs/TECH.md`](docs/TECH.md)
- Задачи: [`docs/TASKS.md`](docs/TASKS.md) · доска: [issues](https://github.com/Arkan-AAA/dungeon-jam/issues)
- Решения: [`docs/DECISIONS.md`](docs/DECISIONS.md)
- Заявки: [`docs/REQUESTS.md`](docs/REQUESTS.md)
- Предложения: [`docs/PROPOSALS.md`](docs/PROPOSALS.md)
- Замки: [`docs/LOCKS.md`](docs/LOCKS.md)
- Баги: [`docs/BACKLOG.md`](docs/BACKLOG.md)
- Ассеты и лицензии: [`docs/ASSETS.md`](docs/ASSETS.md)
