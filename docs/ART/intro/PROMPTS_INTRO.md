# TASK-065 — производственный лист пяти кадров пролога

**Карточка:** TASK-065 · issue #45
**Исполнитель:** AI-4 «Интро» (место 2, Тимур)
**Пути:** `docs/ART/intro/`
**Статус:** черновик производственного листа, PNG делает Тимур

---

## 0. Что это за файл

Это не сами кадры, а задание для генерации: композиция, свет, палитра, промпты
и чек-лист приёмки. Готовые PNG кладутся рядом:

```
docs/ART/intro/
├── PROMPTS_INTRO.md
├── intro_01.png
├── intro_02.png
├── intro_03.png
├── intro_04.png
└── intro_05.png
```

Черновики и варианты не перезаписывают финал: `intro_01_v1.png`, `intro_01_v2.png`,
финал — строго `intro_01.png`.

---

## 1. Источник стиля и решение по противоречию

В репозитории было два разных указания:

- `docs/prompts/AI-4-INTRO.md` — «graphic novel, ink and wash, no photorealism»;
- `docs/ART/BRIEF_INTRO_TIMUR.pdf` §2 — «тёмная реалистичная живопись, реализм лица,
  руки, ткани — как в кино».

**Решение Тимура от 3 декабря 2026:** основной стиль — **PDF-бриф, тёмный реализм**.
Этот файл собран под него.

Архитектору: противоречие между промтом роли и брифом стоит зафиксировать в
`docs/DECISIONS.md` или поправить `docs/prompts/AI-4-INTRO.md`, чтобы следующий
исполнитель не выбирал заново.

---

## 2. Общий стиль

> Cinematic dark realism, painterly film still, grounded practical lighting,
> wet stone, rusty metal, soot, dust and moisture, deep shadows, muted palette,
> one warm light source, no readable text, no logos, no recognizable faces.

Палитра:

| Роль | Hex | Где |
|---|---|---|
| База | `#14131A` | тени, камень, металл, ночь |
| Тёплый свет | `#E8A33A` | лампа, фонарь, бумага, пар |
| Кристалл / магия | `#7C4DFF` | только там, где кристалл реально есть в сцене |
| Тревога | `#C62828` | индикатор телефона, редкий акцент |
| Финал Б | `#0E2A2A` | в прологе не использовать |

Правила композиции:

1. Один смысловой центр. Не рассыпать детали по краям.
2. Нижняя треть — спокойная зона под субтитр. Не класть туда лица, руки, печать,
   телефон и другие важные объекты.
3. Лица либо не читаются, либо вымышленные. Реальные люди и узнаваемые актёры запрещены.
4. На картинке нет текста, букв, логотипов, водяных знаков и интерфейса.
5. Если генератор добавляет надписи — кадр не принимается, даже если композиция хорошая.

Общий negative prompt:

```
readable text, letters, words, captions, subtitles, watermark, logo, UI, HUD,
cartoon, anime, comic book, graphic novel, ink wash, 3D render, CGI, plastic skin,
neon, cyberpunk, fantasy runes, magic symbols, glowing spells, gold, treasure,
skulls, blood, gore, monsters, recognizable celebrity, real person likeness,
modern smartphone, modern clothing, clean pristine surfaces, oversaturated colors
```

---

## 3. Технические требования

| Параметр | Значение |
|---|---|
| Размер | 1920×1080, горизонтально, 16:9 |
| Формат | PNG, sRGB |
| Вес | до 4 МБ на кадр |
| Имена | `intro_01.png` … `intro_05.png` |
| Текст | нет вообще; подписи набирает Unity |
| Нижняя треть | спокойная, без важных деталей |
| Варианты | 3–4 генерации на кадр, в работу — лучшая |
| Лица | вымышленные, не узнаваемые |

Для Midjourney достаточно `--ar 16:9`; версию модели не фиксирую, чтобы не выдумывать
несуществующий параметр. Для Flux / Stable Diffusion / другого генератора — обычный
текстовый промпт ниже, ratio 16:9.

---

## 4. Пять кадров

Порядок и реплики — `docs/MD/STORY.md` §8.1. Реплики к кадрам — `intro_narr_01…06`.
На пятом кадре две строки: «Десять лет я ждал звонка» и «Сегодня телефон зазвонил».

### Кадр 1 — шахта снаружи

**Когда:** «Мне было двенадцать, когда шахта забрала четырнадцать человек.»

**Композиция:** широкий план, серое зимнее небо, копёр справа, у входа группа людей
мелко, лица не читаются, пар изо рта, вагонетка, снег, мокрое дерево крепи.
Настроение — обычный рабочий день, который закончится плохо. Без пафоса.

**Свет:** пасмурный рассеянный свет + один тёплый натриевый фонарь у входа.

**Промпты:**

1. `Cinematic dark realism, wide establishing shot of a snow-covered late-1980s Central Asian mine in winter, grey overcast sky, steel headframe on the right, a small group of workers in heavy coats near the entrance, faces indistinct, breath vapor, rusty mine cart, packed snow, wet timber, muted charcoal and cold grey palette, one warm sodium work lamp glowing near the entrance, film still, 35mm, deep shadows, lower third calm and dark, no text, no logos, --ar 16:9`
2. `Cinematic dark realism, low angle view of a winter mine headframe against a heavy grey sky, snow drifting, tiny silhouettes of workers at the portal, warm lamp light cutting through cold mist, rusty rails and a mine cart in the foreground, wet stone, soot, muted palette, painterly film still, high contrast, lower third uncluttered, no readable text, --ar 16:9`
3. `Cinematic dark realism, cold winter morning at a remote late-1980s Central Asian mine entrance, group of miners gathered small in the frame, steam breath, snow on timber, headframe looming on the right, one warm practical lamp, overcast diffuse light, documentary mood, muted desaturated colors, deep shadows, film grain, no recognizable faces, no text, --ar 16:9`

---

### Кадр 2 — брат

**Когда:** «Мой брат был старшим на смене. Кайрат Ахметов, горный инженер.»

**Композиция:** поясной портрет, три четверти, каска с лампой, лицо в саже, усталое
и спокойное. Ему 34. Это человек, который отработал смену, а не герой на плакате.
Фон — тёмный тоннель, расфокус. Лицо вымышленное, не узнаваемое.

**Свет:** тёплая лампа каски снизу, заполняющий холодный свет почти отсутствует.

**Промпты:**

1. `Cinematic dark realism, waist-up portrait of a fictional 34-year-old Central Asian mining engineer, three-quarter turn, soot-stained tired face, calm eyes, worn hard hat with a warm headlamp, lamp light from below, dark tunnel bokeh behind, deep shadows, muted palette, painterly film still, 50mm, shallow depth of field, lower third calm, no text, no logos, --ar 16:9`
2. `Cinematic dark realism, close bust portrait of a fictional miner, mid-thirties, weathered face, coal dust, calm exhausted expression, steel hard hat and warm lamp, rim light on the shoulder, dark mine background out of focus, one warm practical light source, muted charcoal and amber palette, film still, no recognizable real person, no text, --ar 16:9`
3. `Cinematic dark realism, three-quarter portrait of a mine engineer in a dark tunnel, hard hat lamp glowing warm, soot on skin and collar, quiet fatigue instead of heroism, background lost in shadow, subtle dust in the air, painterly cinematic lighting, 85mm, lower third dark and empty for subtitles, no text, --ar 16:9`

---

### Кадр 3 — рука

**Когда:** «Он поднял меня наверх и сказал: „Я скоро“.»

**Композиция:** крупно две руки — взрослая держит детскую, пальцы в пальцах. Вокруг
решётка клети лифта, сверху падает свет, в воздухе пыль. Лиц нет.

**Свет:** холодный свет сверху + тёплый отблеск на коже; металл решётки холодный.

**Промпты:**

1. `Cinematic dark realism, extreme close-up of an adult soot-stained hand holding a child's small hand, fingers intertwined, lift cage grating behind, cold rusty metal, dust motes floating in a shaft of warm light from above, deep shadows, muted palette, painterly film still, shallow depth of field, no faces, lower third calm, no text, --ar 16:9`
2. `Cinematic dark realism, close-up of two hands, one large and work-worn, one small and childlike, clasped together through the grating of a mine elevator cage, light falling from above, dust and moisture in the air, cold steel and warm skin, dark realistic painting, cinematic still, no faces, no text, --ar 16:9`
3. `Cinematic dark realism, side view of an adult hand gripping a child's hand inside an old lift cage, metal grid, shaft light from above, particles of dust, tense but gentle grip, deep shadows around, muted charcoal palette with warm amber highlights, film still, no text, no logos, --ar 16:9`

---

### Кадр 4 — протокол

**Когда:** «В протоколе написали, что меня там не было. Так было проще.»

**Композиция:** стол, лист с машинописными строками, круглая печать, подпись,
чернильное пятно. Текст нечитаемый — важны фактура бумаги и печать. Свет настольной
лампы сбоку, бумага тёплая, остальное в тени.

**Свет:** одна настольная лампа сбоку, тёплое пятно на бумаге, глубокие тени.

**Промпты:**

1. `Cinematic dark realism, close-up of an old typed accident protocol on a worn wooden desk, typewritten lines as abstract texture, unreadable, round official stamp, illegible fountain-pen signature, ink blot, warm desk lamp from the side, paper grain, dust, deep shadows, muted palette, painterly film still, lower third calm, no readable text, no logos, --ar 16:9`
2. `Cinematic dark realism, top-down view of a yellowed official document on a dark desk, blurred typewritten paragraphs, heavy round stamp, smudged ink, fountain pen beside the paper, warm lamp light raking across the surface, cold darkness around, cinematic still life, no readable words, no text overlays, --ar 16:9`
3. `Cinematic dark realism, macro still life of a stamped paper sheet, embossed round seal, illegible signature, ink stain bleeding into the paper fibers, single warm desk lamp, deep shadow, dust in the air, painterly cinematic texture, no readable text, no watermark, --ar 16:9`

---

### Кадр 5 — телефон

**Когда:** «Десять лет я ждал звонка. Сегодня телефон зазвонил.»

**Композиция:** тёмная комната, на столе старый дисковый телефон, красный индикатор
горит, трубка снята или лежит рядом. За окном ночь. Свет только от индикатора
и уличного фонаря.

**Свет:** холодный уличный фонарь через окно + красный акцент индикатора.

**Промпты:**

1. `Cinematic dark realism, dark apartment room at night, old black rotary telephone on a wooden table, red indicator glowing, handset off the hook lying beside it, cold street lamp light through a window, deep shadows, muted palette with a single red accent, painterly film still, lower third calm, no text, no modern smartphone, --ar 16:9`
2. `Cinematic dark realism, close-up of an old rotary phone in a dark room, red light pulsing on the base, handset resting off the cradle, dust on the plastic, cold blue-grey window light, warm red reflection, cinematic still life, shallow depth of field, no text, no logos, --ar 16:9`
3. `Cinematic dark realism, over-the-shoulder view of a dark room, old telephone on a table by the window, red indicator glowing in the shadows, night outside, cold street light, handset slightly off the hook, quiet dread, painterly cinematic lighting, no readable text, no modern objects, --ar 16:9`

---

## 5. Чек-лист приёмки

- [ ] пять PNG 1920×1080, sRGB, имена `intro_01.png` … `intro_05.png`;
- [ ] на кадрах нет текста, букв, логотипов и водяных знаков;
- [ ] нижняя треть спокойная, под субтитр;
- [ ] палитра совпадает: база `#14131A`, тёплый `#E8A33A`, кристалл `#7C4DFF`;
- [ ] лица вымышленные и не узнаваемые; реальных людей нет;
- [ ] нет факелов, черепов, золота, сундуков, неона, киберпанка, рун, заклинаний,
      крови и расчленёнки;
- [ ] кадр 1 — копёр, зима, люди мелко, лица не читаются;
- [ ] кадр 2 — брат, 34, каска с лампой, усталость, не героизм;
- [ ] кадр 3 — только руки и решётка клети, лиц нет;
- [ ] кадр 4 — печать, подпись, чернильное пятно, текст нечитаемый;
- [ ] кадр 5 — дисковый телефон, красный индикатор, трубка снята/рядом, ночь;
- [ ] кадры принял Архитектор;
- [ ] `docs/ASSETS.md` дополнен.

---

## 6. Учёт в `docs/ASSETS.md`

После генерации дописать **только в существующие таблицы**, не переписывать файл.

В таблицу «Сгенерировано ИИ»:

```md
| A_Intro_01 | <инструмент> | `PROMPTS_INTRO.md`, кадр 1, вариант <A/B/C> | `docs/ART/intro/intro_01.png` |
| A_Intro_02 | <инструмент> | `PROMPTS_INTRO.md`, кадр 2, вариант <A/B/C> | `docs/ART/intro/intro_02.png` |
| A_Intro_03 | <инструмент> | `PROMPTS_INTRO.md`, кадр 3, вариант <A/B/C> | `docs/ART/intro/intro_03.png` |
| A_Intro_04 | <инструмент> | `PROMPTS_INTRO.md`, кадр 4, вариант <A/B/C> | `docs/ART/intro/intro_04.png` |
| A_Intro_05 | <инструмент> | `PROMPTS_INTRO.md`, кадр 5, вариант <A/B/C> | `docs/ART/intro/intro_05.png` |
```

В строке `A_Intro` уже указано: автор Тимур, собственная работа в джеме. Если
генератор использовал чужие лица или логотипы — кадр не принимается.

---

## 7. Чего не делать

- Не добавлять на кадры надписи, даты, логотипы и водяные знаки.
- Не использовать референсы из `docs/REFERENCE/` как готовые фоны или текстуры.
- Не делать Слухача, монстров и сцены, которых нет в прологе.
- Не придумывать новые реплики: тексты уже есть в `STORY.md` и в озвучке.
- Не публиковать кадры до приёмки Архитектором.
- Не трогать Unity, сцены, JSON и чужие пути.
