# Dungeon Game Jam SU 2026

Проект для пятого, юбилейного геймджема **Dungeon Game Jam SU 2026**
(Satbayev University, Алматы, 3–6 декабря 2026).

Тема: «Магия ИИ в фэнтези мире» + 10 секретных подтем (минимум 3 обязательны).

- Команда: Arkan-AAA · Unity 6.3 LTS (6000.3.29f1) · URP 17.3 · сборка Windows x64
- Старт: 3 декабря, 13:00 · сдача: 5 декабря, 13:00 · защита: 6 декабря

## Документация

| Документ | Что внутри |
|---|---|
| [docs/MD/dungeon-game-jam-su-2026.md](docs/MD/dungeon-game-jam-su-2026.md) | Полный свод правил джема: сроки, требования, чек-лист сдачи, критерии оценки, расхождения между документами организаторов |
| [docs/PDF/dungeon-game-jam-su-2026.pdf](docs/PDF/dungeon-game-jam-su-2026.pdf) · [docs/DOCX/dungeon-game-jam-su-2026.docx](docs/DOCX/dungeon-game-jam-su-2026.docx) | Тот же свод в PDF (для чата команды) и Word (для правок) |
| [docs/MD/ASSET_PIPELINE.md](docs/MD/ASSET_PIPELINE.md) | 3D-пайплайн ассетов: источники CC0, ИИ-генерация, интеграция в URP, лицензии |
| [docs/PDF/ASSET_PIPELINE.pdf](docs/PDF/ASSET_PIPELINE.pdf) · [docs/DOCX/ASSET_PIPELINE.docx](docs/DOCX/ASSET_PIPELINE.docx) | Тот же пайплайн в PDF и Word |
| [docs/MD/IDEAS_3D.md](docs/MD/IDEAS_3D.md) | 16 концептов, 32 механики, топ-3 и протокол выбора за 20 минут |
| [docs/PDF/IDEAS_3D.pdf](docs/PDF/IDEAS_3D.pdf) · [docs/DOCX/IDEAS_3D.docx](docs/DOCX/IDEAS_3D.docx) | Те же идеи в PDF и Word |
| [docs/PRE_JAM.md](docs/PRE_JAM.md) | Что подготовлено до старта и учёт лимита 50 % на заготовки |
| [docs/ASSETS.md](docs/ASSETS.md) | Реестр сторонних ассетов и лицензий (требование п. 3.3 правил) |
| [docs/JAM_LOG.md](docs/JAM_LOG.md) | Хронология работы по часам — доказательство работы в 48 часов |
| [docs/PROMPTS.md](docs/PROMPTS.md) | Библия промптов для ИИ-генерации арта |
| [Project_Documentation.docx](Project_Documentation.docx) | Внутренняя проектная документация команды (12 разделов) |

## Ключевые дедлайны

| Когда | Что |
|---|---|
| 3 декабря, 08:30–10:00 | Регистрация на площадке |
| 3 декабря, 13:00 | Старт разработки, объявление секретных слов · тег `jam-start` |
| 5 декабря, 13:00 | Сдача билда, исходников и Google-формы |
| 5 декабря, до конца дня | Презентация (PDF/PPTX) или трейлер (MP4) |
| 6 декабря, 14:00–19:00 | Защита проектов, 3 минуты на команду |
| 20 декабря | Репозиторий публично доступен (код + билд + ReadMe) — уже публичный |

## Структура репозитория

```
.
├── game/                        Unity-проект (6000.3.29f1, URP)
│   ├── Assets/
│   │   ├── Art/                 импортированные текстуры, модели
│   │   ├── Audio/               музыка и SFX
│   │   ├── Editor/              BuildScript.cs — сборка билда
│   │   ├── Materials/           материалы
│   │   ├── Prefabs/             префабы
│   │   ├── Scenes/              сцены (SampleScene — единственная в билде)
│   │   ├── Scripts/             код игры
│   │   └── Settings/            URP-ассеты и volume-профили
│   ├── Builds/                  билды (не в git)
│   └── ProjectSettings/
├── docs/
│   ├── MD/                      источники документации в Markdown
│   ├── DOCX/                    те же документы в Word
│   ├── PDF/                     те же документы в PDF
│   ├── ASSETS.md                реестр ассетов и лицензий
│   ├── JAM_LOG.md               хронология джема
│   ├── PRE_JAM.md               учёт заготовок до старта
│   └── PROMPTS.md               промпты для ИИ-арта
├── tools/
│   └── close-unity-splash.py    утилита для Linux-редактора, к билду не относится
├── Project_Documentation.docx
└── README.md
```

Правило репозитория: `.md` — источник истины, `.docx`/`.pdf` — производные копии
для команды и жюри. Правки вносятся в Markdown, затем пересобираются DOCX/PDF.

## Сборка

1. Открыть `game/` в Unity 6000.3.29f1.
2. Меню **Jam → Build Windows**.
3. Результат: `game/Builds/Win64/DungeonJam.exe` (+ `DungeonJam_Data`).

Из консоли (CI, batchmode) — команда проверена 1 декабря:

```bash
unity run game -- -executeMethod Jam.EditorTools.BuildScript.BuildWindowsCli
```

Билд под Windows x64, Mono, папка `Builds/` в git не попадает — она уходит в
релиз на GitHub и на itch.io.

Про `tools/close-unity-splash.py`: это dev-утилита для Linux/XWayland, которая
закрывает зависшее окно сплэша **редактора**. К сплэшу билда отношения не имеет —
у лицензии Unity Student он обязателен и остаётся включённым.

## Официальные ссылки

- Сайт: https://gamejam.su
- Telegram-канал: https://t.me/gamejam_su
- Положение: https://docs.google.com/document/d/1z4N_x_L-dpxTzqoV-cOA70iXvJVlC4jBpjmGzRN9x04/edit
- Правила: https://docs.google.com/document/d/1SBXxRvyOzBCdHAZ6KYqrUw0o1Bv4n8seM-fFz_y3t6s/edit
