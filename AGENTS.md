# AGENTS.md — правила проекта «Поющий пласт»

Этот файл читается первым. Он один для всех: для людей и для любого ИИ-ассистента,
который открывает этот репозиторий.

Проект: 3D-хоррор «Поющий пласт» (DEEP BELOW), Dungeon Game Jam SU 2026.
Движок: Unity 6000.3.29f1, URP 17.3. Сдача: 5 декабря 13:00.

---

## Пять мест в проекте

| Место | Человек | ИИ | Промт | Зона |
|---|---|---|---|---|
| **1** | Arkan-AAA | Архитектор | [`docs/prompts/00-BASE.md`](docs/prompts/00-BASE.md) + этот файл | план, API, задачи, приёмка, мержи, сборка, itch, PROOF, питч |
| **2** | Тимур | AI-4 «Интро» | [`docs/prompts/AI-4-INTRO.md`](docs/prompts/AI-4-INTRO.md) | пять кадров пролога, трейлер, промо |
| **3** | Smaulen17 | AI-1 «Каркас» | [`docs/prompts/AI-1-CORE.md`](docs/prompts/AI-1-CORE.md) | `Core`, `Gameplay`, `Enemy`, сохранение |
| **4** | Hansolo557 | AI-2 «Мир» | [`docs/prompts/AI-2-WORLD.md`](docs/prompts/AI-2-WORLD.md) | `World`, `Art`, сцены, свет, инкубатор |
| **5** | Айкөркем (Nurken11) | AI-3 «Голос» | [`docs/prompts/AI-3-VOICE.md`](docs/prompts/AI-3-VOICE.md) | `Narrative`, `UI`, JSON, озвучка, музыка, пролог |

Владелец — **Arkan-AAA** (github.com/Arkan-AAA). Он утверждает, запрещает, репетирует
питч. Слово последнее. Технические споры решает Архитектор.

Кто какую карточку делает — [`docs/AI_ASSIGNMENTS.md`](docs/AI_ASSIGNMENTS.md).

### Что важно знать о проекте в двух строках

3D-хоррор от первого лица. Шахта, в которой очень развитый алгоритм (**АРХИВ**)
десять лет записывал смену и теперь говорит голосом погибшего брата **Алиби Ахметова**.
Игра начинается прологом-карточками, затем герой приходит в себя в пещере.

## Как выдать промт исполнителю

1. Сначала отдать [`docs/prompts/00-JOIN.md`](docs/prompts/00-JOIN.md) — подключение к репозиторию.
2. Затем файл его роли в `docs/prompts/` — он самодостаточен, в нём уже есть общая часть.
3. Скопировать **целиком** в новый чат. Ничего не сокращать: проверка возможностей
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

## Если у ИИ нет прав на git

Права в репозитории есть у всех четырёх участников. Если push не проходит — дело
не в доступе, а в авторизации на машине.

| Симптом | Причина | Лечение |
|---|---|---|
| `could not read Username` | нет входа в GitHub | `gh auth login`, аккаунт участника |
| `Permission denied (publickey)` | нет SSH-ключа | `ssh-keygen -t ed25519`, ключ в GitHub |
| `Author identity unknown` | не заданы имя и почта | `git config user.name` / `user.email` |
| `Updates were rejected` | ветка отстала | `tools/start.sh` или `git rebase origin/main` |
| ИИ вообще без терминала | песочница | человек сохраняет файлы и запускает `tools/save.sh` |

Порядок для человека:

```bash
tools/start.sh feat/ai-1          # свежий main и своя ветка
# ... работает ИИ ...
tools/save.sh "TASK-010: GameState и GameEvents"
```

`save.sh` сам коммитит, ребейзит на `main`, пушит ветку и открывает PR.
Токены в чат не вставляются: вход через `gh auth login` или SSH-ключ.

---

## Главное, что должен знать любой ИИ

1. Твоя зона — основная ответственность, а не запрет. Чужую сцену, префаб или
   ассет можно взять, продолжить или переделать по протоколу [`docs/LOCKS.md`](docs/LOCKS.md):
   заявка в issue, ветка от `main`, чужая работа сохраняется. Один файл не правят
   одновременно с его владельцем.
2. Не перемещай, не переименовывай и не удаляй ассеты и `.meta`.
3. `ProjectSettings/`, `Packages/`, `Assets/Settings/`, `Assets/_ThirdParty/` — не твои.
4. Не создавай синглтоны и менеджеры. Нужен — заявка в `docs/REQUESTS.md`.
5. Не меняй публичные сигнатуры из `docs/TECH.md`. Нужно — заявка.
6. Сначала план на 3–7 строк, потом работа. Один ответ — один шаг.
7. Не выдумывай API. Не уверен — «требует проверки».
8. Коммитить можно. Пушить и мержить — только человек: `tools/save.sh` или `tools/save.ps1`.
   `reset` и `checkout` чужих ветвей не делаешь никогда.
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
| 2.1 | `docs/MD/STORY.md` | АРХИВ, Алиби, реплики, записки, финалы |
| 3 | `docs/GLOSSARY.md` | как называются вещи |
| 4 | `docs/DECISIONS.md` | что уже решено и почему |
| 5 | `docs/AI_ASSIGNMENTS.md` | чья карточка |
| 6 | `docs/TECH.md` | API, события, структура |
| 7 | `docs/MD/DEEP_BELOW_PLAN.md` | игра целиком: этапы, резка, сдача |

---

## Кто главный

| Кто | Права | Чего не может |
|---|---|---|
| Владелец — [Arkan-AAA](https://github.com/Arkan-AAA) | утверждает, запрещает, меняет курс | — |
| Архитектор | план, API, задачи, приёмка, мержи | крупные изменения без согласия Владельца |
| Исполнитель | свои пути и чужие по заявке, заявки, предложения | менять план, откатывать чужую работу, пушить в `main` |

Спорные вопросы решает Владелец (Arkan-AAA). Технические — Архитектор.

---

## Быстрые ссылки

- Промты: [`docs/prompts/`](docs/prompts/00-BASE.md) · [распределение задач](docs/AI_ASSIGNMENTS.md)
- Сюжет: [`docs/MD/STORY.md`](docs/MD/STORY.md)
- Озвучка: [`docs/AUDIO_ELEVENLABS.md`](docs/AUDIO_ELEVENLABS.md) · [`tools/voice/tts.py`](tools/voice/tts.py)
- Музыка: [`docs/AUDIO_MUSIC.md`](docs/AUDIO_MUSIC.md) · [`tools/audio/music_plan.json`](tools/audio/music_plan.json)
- Распределение: [`docs/AI_ASSIGNMENTS.md`](docs/AI_ASSIGNMENTS.md)
- Аудит документации: `python3 tools/audit_docs.py`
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
