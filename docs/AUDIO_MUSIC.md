# Музыка через Google Flow — спецификация

**Решение:** музыка для игры и трейлера генерируется в Google Flow (Veo). Своих
композиторов и библиотек музыки нет. **Озвучка** — отдельно, ElevenLabs:
[`AUDIO_ELEVENLABS.md`](AUDIO_ELEVENLABS.md).
**Основание:** ADR-015.
**Список треков и промпты:** `tools/audio/music_plan.json`.
**Статус:** Flow не имеет публичного API для этого сценария, поэтому генерация ручная,
а этот документ — рабочая инструкция, а не скрипт.

---

## 1. Что за музыка и зачем

У нас хоррор без оркестра. Музыка делает три вещи и молчит всё остальное время:

1. **Держит гул.** Под землёй не тишина, а давление. Амбиент — это не украшение,
   а доказательство, что порода живая.
2. **Отделяет зоны.** Штольня — низкий гул и капель. Контора — тёплый электрический
   фон. Хор — стекло и подобие пения. Игрок понимает, что спустился глубже, не читая
   подсказок.
3. **Ведёт трейлер.** 45 секунд, которые продают игру на питче.

Правило: музыка не спорит с голосом. Голос Данияра — главный звук игры, музыка
уходит под него на 10–12 дБ и не имеет мелодии, которую можно напеть. Как только
появляется тема, игрок начинает слушать музыку вместо брата.

---

## 2. Что генерируем

Восемь треков. Порядок — по важности: если кредитов не хватит, режется снизу.

| # | id | Длина | Петля | Где | LUFS |
|---|---|---|---|---|---|
| 1 | `mus_trailer` | 45 с | нет | трейлер, питч | −18 |
| 2 | `mus_title` | 30 с | нет | титульный экран | −22 |
| 3 | `mus_choir` | 60 с | да | зона 3 «Хор» | −24 |
| 4 | `mus_mine` | 60 с | да | зона 1, фон зоны 2 | −26 |
| 5 | `mus_pursuit` | 20 с | да | Слухач активен | −24 |
| 6 | `mus_ending_a` | 30 с | нет | концовка А | −24 |
| 7 | `mus_ending_b` | 35 с | нет | концовка Б | −22 |
| 8 | `mus_intro` | 45 с | нет | пролог, карточки | −24 |

Если время горит, обязательный минимум — **1, 2, 3, 4**: трейлер, титул, Хор, Штольня.
Остальное — слои, без них игра играется.

### 2.1. Промпты

Промпт для Flow описывает **кадр и звук одновременно**: Veo генерирует аудио вместе
с картинкой. Поэтому просим не «трек», а сцену, в которой такой звук естественен.
Визуал нам почти не нужен, но он задаёт акустику помещения.

| id | Промпт (EN, для Flow) |
|---|---|
| `mus_trailer` | `Cinematic shot descending into a flooded mine shaft, pitch black with one distant lamp. Sound: cold sub drone, rising metallic tension, one deep impact at thirty seconds, then hollow silence and a single detuned piano note. No vocals, instrumental, no jump-scare stinger at the end.` |
| `mus_title` | `Static shot of a rusted mine cage in total darkness, dust in a single beam of light. Sound: deep subterranean hum, distant dripping water, low breath-like pad, one detuned piano note every eight seconds. No melody, no percussion, no vocals.` |
| `mus_choir` | `Slow push through a cathedral of glowing crystal deep underground. Sound: bowed glass, shimmering high harmonics, deep sub drone, wordless synthetic choir pad without any human voice, no lyrics. Awe and grief, instrumental.` |
| `mus_mine` | `Slow walk through a narrow timbered mine gallery, dust and dripping water. Sound: seamless dark ambient loop, sub bass drone around 45 Hz, slow metallic resonance, distant rock creaks, air pressure rumble. No rhythm, no melody, no vocals.` |
| `mus_pursuit` | `Blind creature moving through darkness, only breath and stone visible. Sound: low pulsing sub, irregular metallic ticking, rising dissonant string cluster. No melody, no vocals, claustrophobic, quiet but relentless.` |
| `mus_ending_a` | `Empty mine shaft at dawn, everything silent, one lamp still burning. Sound: sparse ambient outro, single low drone fading away, distant water drop, empty room reverb. No melody, no vocals, resignation.` |
| `mus_ending_b` | `A man walking away from a mine entrance in cold morning light. Sound: fragile warm ambient outro, soft analogue pad, slow heartbeat-like pulse, faint tape hiss, almost a lullaby without melody. No vocals, instrumental, grief and tenderness.` |
| `mus_intro` | `Slow cinematic shot of a mine at dusk in winter, one lamp at the entrance. Sound: sparse melancholic piano over a low string drone, distant wind, a single deep sub swell at the end, no vocals, instrumental, restrained grief.` |

Запрещённые слова в промпте: `epic`, `orchestral`, `trailer hit`, `drops`, `beat`,
`drums`, `female vocal`, `choir singing words`. Всё это даёт кино, а не шахту.

---

## 3. Как получить из видео музыку

Flow отдаёт MP4 со звуком. Нам нужен звук, а картинка — побочный продукт (иногда
полезный для трейлера).

```bash
# 1. вытащить дорожку
ffmpeg -i flow_clip.mp4 -vn -c:a pcm_s16le -ar 48000 -ac 2 raw.wav

# 2. обрезать до нужной длины с начала
ffmpeg -i raw.wav -t 60 -c:a pcm_s16le cut.wav

# 3. выровнять громкость под целевой LUFS
ffmpeg -i cut.wav -af loudnorm=I=-26:TP=-3:LRA=7 -c:a pcm_s16le norm.wav

# 4. в игру — OGG
ffmpeg -i norm.wav -c:a libvorbis -q:a 5 -ar 48000 mus_mine.ogg
```

### 3.1. Бесшовная петля

Flow не умеет зацикливать. Делаем вручную: рендерим с запасом 10–15 секунд, затем
сшиваем хвост с началом кроссфейдом.

```bash
# X = 8 секунд кроссфейда, L = нужная длина петли, R = длина рендера (L + 15)
ffmpeg -i render.wav -filter_complex "\
[0]atrim=8:52,asetpts=N/SR/TB[a];\
[0]atrim=52:60,asetpts=N/SR/TB[b];\
[0]atrim=0:8,asetpts=N/SR/TB[c];\
[b][c]acrossfade=d=8:c1=tri:c2=tri[blend];\
[a][blend]concat=n=2:v=0:a=1[out]" -map "[out]" loop.wav
```

Логика: тело петли — с 8-й по 52-ю секунду, а последние 8 секунд рендера плавно
переходят в первые 8 — шов приходится на середину кроссфейда и не слышен.

### 3.2. Если шов всё равно слышно

Порядок действий, от дешёвого к дорогому:

1. Увеличить кроссфейд до 12–15 секунд — для дронов это лечит почти всегда.
2. Срезать низ на кроссфейде: `highpass=f=200` только на переходном участке.
3. Сгенерировать заново с промптом `steady, no changes, no builds`.
4. Взять CC0-петлю из библиотеки и оставить Flow для трейлера, титула и финалов.

---

## 4. Микс

| Слой | Громкость | Примечание |
|---|---|---|
| Голос | −18 LUFS | всегда главный, на 6 дБ выше амбиента |
| Музыка (амбиент) | −26 LUFS | фон, не событие |
| Музыка (трейлер) | −18 LUFS | единственное место, где музыка громкая |
| Музыка (пролог) | −24 LUFS | приседает на 6 дБ под рассказчиком |
| SFX | −20 LUFS | шаги, двери, кристалл |
| Тишина | — | 8 секунд молчания в конторе — часть партитуры |

Правила:

1. **Ducking.** Пока играет реплика голоса, музыка приседает на 6 дБ за 0,3 с и
   возвращается через 1 с после конца. В Unity — `AudioMixer` + `AudioDuckVolume`,
   без кода в `Update`.
2. **Один трек на зону.** Никаких наложений двух амбиентов: игрок не должен слышать,
   как звук «переключается».
3. **`mus_pursuit` — слой, а не замена.** Он играет поверх амбиента на −24 LUFS,
   исчезает за 2 с, когда Слухач теряет след. Резкое выключение читается как ошибка.
4. **Финалы без музыки первые 3 секунды.** Сначала тишина, потом трек: контраст
   сильнее, чем любой аккорд.

---

## 5. Лицензия и кредиты

| Вопрос | Ответ |
|---|---|
| Владелец результата | Google не претендует на сгенерированный контент |
| Коммерческое использование | прямого разрешения нет, регулируется Terms of Service |
| Водяной знак | SynthID — невидимый, во всех генерациях Flow |
| Наша ситуация | игра бесплатная и открытая, атрибуция не требуется |
| В титрах | пишем честно: «Музыка и амбиент: Google Flow (Veo)» |

Атрибуция не обязательна, но мы её ставим: жюри любит прозрачность, а скрывать
происхождение ассетов — единственный реальный риск.

### 5.1. Кредиты

| Тариф | Что даёт | Наша оценка |
|---|---|---|
| Free | 50 кредитов в день | ~2 клипа Veo 3.1 Fast по 8 с в день |
| Google AI Pro | $19.99, 1000 кредитов в месяц | ~40 клипов, хватает с запасом |

На Free восемь треков — это 4–5 дней по два клипа в день. Поэтому:

1. Сначала генерируем **четыре обязательных** трека, по одному дублю.
2. Слушаем, отбраковываем, перегенерируем только провалившиеся.
3. Второй дубль — только если первый шумный или с голосом.
4. Всё, что не влезло в кредиты, заменяется CC0-петлёй, а не генерируется заново.

Клип, который не понравился, не удаляем сразу: из него часто берётся 8–10 секунд
хорошего гула для слоя.

---

## 6. Чек-лист приёмки музыки

- [ ] восемь (или четыре обязательных) файлов `.ogg` в `_Project/Audio/Music/`;
- [ ] имена совпадают с `id`, формат OGG Vorbis q5, 48 кГц;
- [ ] петли слушаются три раза подряд без слышимого шва;
- [ ] ни в одном треке нет слов, вокала и «киношного» удара, кроме трейлера;
- [ ] громкость по таблице §4, музыка не перекрывает голос;
- [ ] приглушение под реплику работает;
- [ ] в титрах и на itch.io стоит строка про Google Flow;
- [ ] строки `A_Music` в `docs/ASSETS.md` заполнены;
- [ ] `python3 tools/audio/check_music.py` зелёный.

---

## 7. Если Flow не даёт нужный звук

Три отступления, по возрастанию цены:

1. **Слой.** Взять 8 секунд из неудачного клипа, растянуть в петлю, добавить
   CC0-гул. Часто получается лучше исходника.
2. **CC0-библиотека.** Ambient-петли есть в freesound (CC0) и в бесплатных паках
   Unity Asset Store. Записываются в `docs/ASSETS.md` так же, как Flow.
3. **Своя запись.** Телефон, металлическая труба, вентиляция — 10 минут шума,
   обработка в Audacity. Это честный «звук шахты» и он всегда лучше генерации.

Ни одно отступление не меняет код: `MusicDirector` играет файл по `id`, ему всё
равно, откуда он взялся.

---

*Создано 2 декабря 2026. Меняется вместе с `tools/audio/music_plan.json`.*
