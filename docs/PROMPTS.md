# Промпты для ИИ-генерации арта — «Поющий пласт»

Одна книга промптов на всех: AI-2 генерирует окружение, AI-4 — кадры пролога
и обложку itch.io. Стиль не обсуждается в чате, он здесь.

## Стиль

> Stylized low-poly mine, wet stone, weathered timber, industrial decay, cold darkness
> with one warm light source, violet crystal glow, thick dust and fog, muted tones,
> clean silhouettes, game-ready, no photorealism, no neon signs, no modern objects.

**Палитра** — из мастер-плана §7.2, не менять:

| Роль | Hex | Где |
|---|---|---|
| База | `#14131A` | камень, тьма, фон |
| Тёплый | `#E8A33A` | фонарик, лампы, безопасность |
| Магия | `#7C4DFF` | кристалл, пласт, голос |
| Тревога | `#C62828` | Слухач, финальный выбор |
| Финал Б | `#0E2A2A` | холодный зелёный, «ты остался» |

**Язык древней цивилизации — счётные насечки.** Ряды зарубок на камне и металле,
без рун, букв и символов-заклинаний. Машина считает, а не колдует.

**Чего в кадре быть не должно:** факелов, черепов, магии-в-руках, золота, сундуков,
скелетов, зелёной слизи, неона, киберпанка, современной одежды, текста и логотипов.

---

## Окружение

### Стена штольни (текстура)
```
Seamless tileable texture, rough wet mine rock, dark grey-brown, chipped edges,
mineral streaks, 1024x1024, flat stylized shading, low contrast, game-ready, no text
```

### Пол штольни (текстура)
```
Seamless tileable texture, wet stone floor with gravel and shallow puddles, dark,
stylized low-poly, 1024x1024, game-ready, no text
```

### Деревянная крепь (текстура)
```
Seamless tileable texture, weathered mine timber, cracked dark wood, rusty bolts,
stylized, 1024x1024, game-ready, no text
```

### Кристаллическая жила (текстура)
```
Seamless tileable texture, violet crystal vein embedded in dark rock, glowing facets,
stylized, 1024x1024, game-ready, no text, no lens flare
```

### Кристалл (модель-референс)
```
Single crystal cluster growing out of rock, low-poly, sharp facets, violet emissive core,
dark stone base, game-ready prop, three-quarter view, neutral dark background
```

### Клеть лифта
```
Rusted mine elevator cage, iron bars, wooden platform, hanging chain, low-poly,
weathered metal, single warm lamp inside, game-ready prop, dark background
```

### Стол конторы
```
Abandoned mine office desk, worn wood, old telephone without handset, paper stack,
green desk lamp, low-poly, dust, game-ready prop, dark background
```

### Щиток с предохранителями
```
Old industrial fuse panel, three ceramic fuses, rusted metal door open, cables,
low-poly, weathered, game-ready prop, dark background
```

---

## Записки и документы

### Лист записки
```
Aged paper sheet, torn edges, handwritten Cyrillic-style scrawl, coffee stains,
top-down view, flat lighting, game asset, 512x512, no printed text
```

### Журнал смены
```
Open worn ledger on a table, ruled pages with handwritten columns of names,
fountain pen, dust, top-down three-quarter view, game asset, no readable text
```

**Правило:** текст на записках набирается в Unity, а не генерируется в картинке.
Иначе он будет нечитаем и не переведётся при замене секретных слов.

---

## Интерфейс

### Иконка взаимодействия
```
Minimal game UI icon, hand pressing a button, thin white outline, transparent background,
256x256, flat, no text
```

### Иконка фонарика
```
Minimal game UI icon, flashlight beam, thin white outline, transparent background,
256x256, flat, no text
```

### Курсор-точка
```
Minimal game UI dot cursor, soft white circle with thin ring, transparent background,
64x64, flat
```

---

## Обложка и промо

### Обложка itch.io (630×500)
```
Key art for a first-person horror game set in a deep mine: a narrow timbered tunnel
descending into darkness, one warm flashlight beam, a faint violet glow far below,
a distant human silhouette. Stylized low-poly, cinematic, muted palette, no text,
no logo, space for title at the top
```

### Кадр для питча (16:9)
```
Wide shot inside a crystal cathedral deep underground, violet glowing facets, wooden
scaffolding, one tiny human figure with a flashlight, fog, stylized low-poly,
cinematic composition, no text
```

---

## Правила генерации

1. Один тип ассета — один промпт. Меняется только объект в квадратных скобках.
2. Генерировать 3–4 варианта, брать лучший, остальные не тащить в проект.
3. Сразу проверять масштаб: кристалл не выше человека, дверь не ниже 2 м.
4. Всё, что попало в билд, записывается в `docs/ASSETS.md`: инструмент, промпт, дата.
5. Промпт, который сработал, дописывается сюда с пометкой «работает».
6. Никаких чужих логотипов, лиц и узнаваемых персонажей — даже в промпте.

## Негативный промпт

Общий для всех генераций:

```
photorealistic, realistic skin, text, watermark, logo, signature, neon, cyberpunk,
modern clothing, torch, skull, gold, treasure chest, cartoon eyes, oversaturated,
blurry, low resolution, extra limbs
```
