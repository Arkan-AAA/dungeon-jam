# Сторонние ассеты и лицензии

Обязательный документ по п. 3.3 Правил. Одна строка на ассет.
Заполняется по ходу джема: любой файл не из шаблона Unity попадает сюда.

| Ассет | Автор / источник | Лицензия | Где используется | Ссылка на лицензию |
|---|---|---|---|---|
| `REF_01…06` | референс-борд команды | внутренний ориентир, не в билде | композиция, свет, пропсы | `docs/REFERENCE/` |
| `A_Characters` | Айкөркем (AI-3), оптимизация Архитектора | CC0, MakeHuman-источники в Credits.txt | Кайрат (портрет), рука игрока, Слухач + LOD | `_Project/Art/DeepBelowCharacters/` |
| `A_Voices` | ElevenLabs TTS | Free plan, требуется атрибуция elevenlabs.io | 23 реплики голоса Архива и рассказчика, `_Project/Audio/Voices/` | скриншот тарифа — `docs/PROOF/` |
| `A_Music` | Google Flow (Veo) | Google не претендует на владение, невидимый SynthID | 8 треков музыки и амбиента, `_Project/Audio/Music/` | `docs/AUDIO_MUSIC.md` §5 |
| `A_Intro` | Тимур (иллюстрации), сборка AI-3 | собственная работа в джеме | 5 кадров пролога, `docs/ART/intro/` | запись в таблице «сделано в джеме» |
| `A_Trailer` | Тимур (монтаж), Google Flow (музыка) | собственная работа + SynthID | трейлер `docs/trailer.mp4` | `docs/AUDIO_MUSIC.md` §5 |
| `A_Font_DejaVu` | DejaVu Project | Bitstream Vera + public domain, свободно для встраивания | шрифт интерфейса с кириллицей, `_Project/Art/UI/Fonts/DejaVuSans.ttf` | https://dejavu-fonts.github.io/License.html |
| `A_Font_Noto` | Google / The Noto Project | SIL Open Font License 1.1, свободно для встраивания | заголовок и тексты игры: Noto Serif Light/Regular, Noto Sans Light, `_Project/Art/UI/Fonts/` | https://fonts.google.com/noto/specimen/Noto+Serif/about |
| | | | | |

## Сгенерировано ИИ

Правила разрешают ИИ-инструменты без ограничений, но источник надо фиксировать.

| Ассет | Инструмент | Промпт / параметры | Файл |
|---|---|---|---|
| A_Intro_01 | ChatGPT | `PROMPTS_INTRO.md`, кадр 1 | `docs/ART/intro/intro_01.png` |
| A_Intro_02 | ChatGPT | `PROMPTS_INTRO.md`, кадр 2 | `docs/ART/intro/intro_02.png` |
| A_Intro_03 | ChatGPT | `PROMPTS_INTRO.md`, кадр 3 | `docs/ART/intro/intro_03.png` |
| A_Intro_04 | ChatGPT | `PROMPTS_INTRO.md`, кадр 4 | `docs/ART/intro/intro_04.png` |
| A_Intro_05 | ChatGPT | `PROMPTS_INTRO.md`, кадр 5 | `docs/ART/intro/intro_05.png` |
| A_Cover | ChatGPT | `PROMPTS_INTRO.md`, обложка | `docs/ART/cover_630x500.png` |

## Сделано в течение 48 часов

По п. 2.5 Правил — фиксируется отдельно.

| Ассет | Кто сделал | Время | Файл |
|---|---|---|---|
| 5 кадров пролога | Тимур | 3–5 дек | `docs/ART/intro/` |
| Обложка itch.io | Тимур | 3–5 дек | `docs/ART/cover_630x500.png` |
| Трейлер | Тимур | 5 дек | `docs/trailer.mp4` |
| Голос, 23 реплики | ElevenLabs, сборка Nurken11 | 4–5 дек | `_Project/Audio/Voices/` |
| Музыка, 8 треков | Google Flow, сборка Nurken11 | 3–5 дек | `_Project/Audio/Music/` |

## Процедурные ассеты Архитектора (3 дек)

Сгенерированы кодом в ходе джема, сторонних лицензий нет.

| Ассет | Инструмент | Файл |
|---|---|---|
| Штрек: камень, крепи, рельсы, вагонетка, провода, валуны | Blender Python (`make_mine3.py`), 11k tris | `_Project/World/Z1/PF_Cave_Tunnel.fbx` |
| Путь штрека для коллизий | тот же скрипт | `_Project/World/Z1/mine_path.json` |
| Текстуры камня (albedo+normal) | numpy/PIL, бесшовный fBm | `_Project/Art/T_Rock_Cave_*.png` |
| Текстуры дерева и ржавого металла | numpy/PIL | `_Project/Art/T_Wood_Beam_*.png`, `T_Metal_Rust_Albedo.png` |
| Виньетка и градиент меню | numpy/PIL | `_Project/Art/UI/menu_vignette.png`, `menu_gradient.png` |
| Фон главного меню | кадр из собственной сцены | `_Project/Art/UI/menu_bg.png` |
| Профиль пост-обработки | Unity Volume (ACES, виньетка, зерно) | `_Project/Art/PP_Mine.asset` |
