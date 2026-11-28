# Библия промптов для ИИ-генерации арта

Заполняется визуальным судьёй до джема. Все генерации — по этому шаблону.

## Стиль (один абзац)

> Low-poly dungeon, warm torch light, stone walls, muted earth tones (brown, grey, orange), no neon, no photorealism, stylized low-detail, clean edges, consistent lighting from upper-left.

## Палитра

| Цвет | Hex | Использование |
|---|---|---|
| Основной (камень) | #6B5B4F | Стены, пол |
| Акцент (факел) | #FF8C42 | Свет, огонь |
| Опасность | #C0392B | Враги, ловушки |
| Успех | #27AE60 | Предметы, прогресс |
| Фон | #1A1A2E | Тени, фон |
| Текст/UI | #ECF0F1 | Интерфейс |
| Вторичный (металл) | #7F8C8D | Оружие, решётки |

## Промпты по типам ассетов

### Текстура стены
```
Low-poly stone wall texture, 512x512, seamless tileable, warm grey-brown, subtle cracks, torch-lit, flat shading, game-ready
```

### Текстура пола
```
Low-poly dungeon floor texture, 512x512, seamless tileable, dark stone with moss patches, flat shading, muted tones
```

### Иконка предмета
```
Game item icon, 256x256, [OBJECT NAME], low-poly style, isolated on dark background, consistent lighting from upper-left, clean edges, no text
```

### Концепт-арт врага
```
Low-poly dungeon enemy concept, [DESCRIPTION], stylized, muted earth tones, warm torch light, clean silhouette, game-ready 3D reference
```

## Правила

1. Все ассеты одного типа — одним промптом (менять только объект).
2. Генерировать 3–4 варианта, выбирать лучший.
3. Отбраковывать несогласованные по стилю.
4. Сохранять удачные промпты сюда с пометкой «работает».
5. Не использовать неон, фотореализм, современные материалы.
