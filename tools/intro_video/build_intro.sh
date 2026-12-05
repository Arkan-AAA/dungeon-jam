#!/usr/bin/env bash
# Собирает игровое интро StreamingAssets/intro.mp4 из кадров пролога, озвучки и музыки (STORY §8.1).
# Нужен ffmpeg с libx264, libfreetype. Запуск из корня репозитория: tools/intro_video/build_intro.sh
set -euo pipefail
ROOT=$(cd "$(dirname "$0")/../.." && pwd)
R=$ROOT/game/Assets/_Project
V=$R/Audio
F=$R/Art/UI/Fonts/NotoSerif-Regular.ttf
OUT=$ROOT/game/Assets/StreamingAssets/intro.mp4
W=$(mktemp -d); trap 'rm -rf "$W"' EXIT; cd "$W"

seg(){ # out img dur zoom_in(1|0)
  local N; N=$(python3 -c "print(int($3*30))")
  local Z; if [ "$4" = 1 ]; then Z="1.0+0.08*on/$N"; else Z="1.08-0.08*on/$N"; fi
  ffmpeg -v error -y -loop 1 -framerate 30 -i "$2" -t "$3" -vf "scale=3840:2160,zoompan=z='$Z':x='iw/2-(iw/zoom/2)':y='ih/2-(ih/zoom/2)':d=$N:s=1920x1080:fps=30,eq=saturation=0.85:brightness=-0.02,noise=alls=5:allf=t,fade=t=in:st=0:d=0.8,fade=t=out:st=$(python3 -c "print($3-0.8)"):d=0.8,format=yuv420p" -c:v libx264 -preset medium -crf 18 -r 30 "$1"
}
ffmpeg -v error -y -f lavfi -i color=c=black:s=1920x1080:r=30 -t 1.5 -c:v libx264 -pix_fmt yuv420p s0.mp4
seg s1.mp4 "$R/Art/Intro/intro_01.png" 8.0 1
seg s2.mp4 "$R/Art/Intro/intro_02.png" 8.5 0
seg s3.mp4 "$R/Art/Intro/intro_03.png" 6.5 1
seg s4.mp4 "$R/Art/Intro/intro_04.png" 7.5 0
seg s5.mp4 "$R/Art/Intro/intro_05.png" 10.0 1
ffmpeg -v error -y -f lavfi -i color=c=black:s=1920x1080:r=30 -t 14.5 -c:v libx264 -pix_fmt yuv420p s6.mp4
printf "file s%d.mp4\n" 0 1 2 3 4 5 6 > list.txt
ffmpeg -v error -y -f concat -safe 0 -i list.txt -c copy video_raw.mp4

# Субтитры: начало|конец|текст
i=0; VF=""
while IFS='|' read -r a b t; do
  i=$((i+1)); printf '%s' "$t" > sub$i.txt
  VF="$VF${VF:+,}drawtext=fontfile=$F:textfile=sub$i.txt:fontsize=42:fontcolor=0xE2DACC:shadowcolor=black@0.8:shadowx=2:shadowy=2:x=(w-text_w)/2:y=h-150:enable='between(t,$a,$b)':alpha='if(lt(t,$a+0.4),(t-$a)/0.4,if(gt(t,$b-0.4),($b-t)/0.4,1))'"
done <<'SUBS'
2.3|8.6|Мне было двенадцать, когда шахта забрала четырнадцать человек.
10.3|17.1|Мой брат был старшим на смене. Кайрат Ахметов, горный инженер.
18.8|23.6|Он поднял меня наверх и сказал: «Я скоро».
25.3|31.2|В протоколе написали, что меня там не было. Так было проще.
32.8|36.9|Десять лет я ждал звонка.
37.6|41.4|Сегодня телефон зазвонил.
50.3|55.4|Малыш. Я здесь.
SUBS
ffmpeg -v error -y -i video_raw.mp4 -vf "$VF" -c:v libx264 -preset slow -crf 23 -pix_fmt yuv420p -profile:v baseline -level 4.0 -x264-params "bframes=0:ref=1" -color_primaries bt709 -color_trc bt709 -colorspace bt709 video.mp4

# Звонок старого телефона (синтез), щелчок трубки, голос «по телефону».
ffmpeg -v error -y -f lavfi -i "aevalsrc='(0.5*sin(2*PI*820*t)+0.35*sin(2*PI*1270*t)+0.2*sin(2*PI*2150*t))*(0.6+0.4*sin(2*PI*22*t))*(lt(mod(t,3),1.0))':s=48000:d=4" -af "aecho=0.6:0.4:40|70:0.3|0.2,lowpass=f=5000,volume=0.35,afade=t=out:st=3.6:d=0.4,volume=9dB" -ac 2 ring.wav
ffmpeg -v error -y -f lavfi -i "anoisesrc=d=0.08:c=pink:a=0.6" -af "lowpass=f=1800,afade=t=out:st=0.02:d=0.06" click.wav
ffmpeg -v error -y -i "$V/Voices/intro_voice_00.ogg" -af "highpass=f=260,lowpass=f=3800,loudnorm=I=-19:TP=-3:LRA=7,aecho=0.8:0.3:25:0.15" -ar 48000 voice_phone.wav

ffmpeg -v error -y \
 -i "$V/Music/mus_intro.ogg" -i "$V/Voices/intro_narr_01.ogg" -i "$V/Voices/intro_narr_02.ogg" -i "$V/Voices/intro_narr_03.ogg" \
 -i "$V/Voices/intro_narr_04.ogg" -i "$V/Voices/intro_narr_05.ogg" -i "$V/Voices/intro_narr_06.ogg" -i ring.wav -i click.wav -i voice_phone.wav \
 -filter_complex "\
[0]aresample=48000,afade=t=in:d=1.5,afade=t=out:st=40:d=2.5,volume=0.45,apad=whole_dur=56.5[m];\
[1]adelay=2300:all=1[a1];[2]adelay=10300:all=1[a2];[3]adelay=18800:all=1[a3];\
[4]adelay=25300:all=1[a4];[5]adelay=32800:all=1[a5];[6]adelay=37600:all=1[a6];\
[7]adelay=45000:all=1[r];[8]adelay=49500:all=1,volume=0.5[c];[9]adelay=50300:all=1[v];\
[m][a1][a2][a3][a4][a5][a6][r][c][v]amix=inputs=10:normalize=0:duration=first,alimiter=limit=0.95,aformat=channel_layouts=stereo[out]" \
 -map "[out]" -t 56.5 -c:a aac -b:a 192k audio.m4a
ffmpeg -v error -y -i video.mp4 -i audio.m4a -c copy -movflags +faststart -shortest "$OUT"
echo "готово: $OUT"
