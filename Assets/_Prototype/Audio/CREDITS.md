# Audio Credits

All files are edits of downloaded recordings or human-made sound packs. No audio was synthesized for this project.
Every source is CC0 1.0 (public domain dedication). Attribution is not required; authors are listed for traceability.

Freesound sources were taken from the official public "HQ preview" (Ogg Vorbis, lossy) linked on each sound page.
Kenney sources come from the CC0 pack mirrors that Kenney uploaded to OpenGameArt.

Common processing (ffmpeg + numpy, all linear operations):
- "norm LUFS X" = measured EBU R128 integrated loudness, then one static gain to about X LUFS, capped at -1 dBFS sample peak (some files end slightly below target because of the cap).
- "norm peak X" = static gain so the sample peak is X dBFS (used for clips too short for LUFS gating).
- "loop xfade N s" = the clip was cut N s longer than the loop length and its tail was crossfaded into its head, so the end flows into the start.

## Ambience

| File | Source page | Direct download | Author | License | Processing |
|---|---|---|---|---|---|
| office_murmur_loop.ogg (60 s, stereo, 44.1k) | https://freesound.org/people/leonelmail/sounds/579568/ ("Office ambience - call center 3") | https://cdn.freesound.org/previews/579/579568_4437257-hq.ogg | leonelmail | CC0 1.0 | cut 30-94 s, loop xfade 4 s (equal-power), norm LUFS -20 (peak-capped, ends ~-22) |
| fluorescent_hum_loop.ogg (20 s, stereo, 48k) | https://freesound.org/people/kyles/sounds/454098/ ("neon tube fluorescent light hum cu2") | https://cdn.freesound.org/previews/454/454098_612689-hq.ogg | kyles | CC0 1.0 | cut 10-32 s, loop xfade 2 s (linear, length = whole number of 60 Hz cycles), norm LUFS -20 |
| room_tone_loop.ogg (40 s, stereo, 44.1k) | https://freesound.org/people/Soup_UnderScore/sounds/708021/ ("Empty Office Space Room Tone with Aircon SFX") | https://cdn.freesound.org/previews/708/708021_14714083-hq.ogg | Soup_UnderScore | CC0 1.0 | cut 10-53 s, loop xfade 3 s, norm LUFS -20 (+33 dB from a very quiet source) |
| keyboard_distant_loop.ogg (45 s, stereo, 48k) | https://freesound.org/people/dreamysoul/sounds/856105/ ("Typing in library") + https://freesound.org/people/Sadiquecat/sounds/789625/ ("Keychron K10 Keyboard : 1m behind the user XY") | https://cdn.freesound.org/previews/856/856105_17794615-hq.ogg + https://cdn.freesound.org/previews/789/789625_5287430-hq.ogg | dreamysoul; Sadiquecat | CC0 1.0 (both) | mix of 856105 (0-48 s, panned left) and 789625 (5-53 s, -5 dB, panned right); each band-limited (highpass 180/250 Hz, lowpass 3200/2600 Hz) and compressed to push them back; short room echo (aecho 37/63 ms) on the mix; loop xfade 3 s; norm LUFS -20 (peak-capped, ~-21) |

## Phone

| File | Source page | Direct download | Author | License | Processing |
|---|---|---|---|---|---|
| ringback.ogg (18 s, mono, 44.1k) | https://freesound.org/people/TRP/sounds/576364/ ("Dial tone ringing from speaker phone, 10") - recorded from a telephone earpiece, 2010 | https://cdn.freesound.org/previews/576/576364_97550-hq.ogg | TRP | CC0 1.0 | one recorded ring cycle (16.90-22.90 s: 2 s ring 440+480 Hz, 4 s gap) repeated 3x; mono; norm LUFS -18; 300 ms fade at end. Each 6 s cycle also loops cleanly. North American cadence |
| pickup.ogg (0.94 s, mono, 48k) | https://freesound.org/people/othercee/sounds/273349/ ("Telephone - Pick up hang up 02") | https://cdn.freesound.org/previews/273/273349_3873464-hq.ogg | othercee | CC0 1.0 | left channel only (close mic), cut 1.25-2.20 s (handset lifted off an office phone), fades, norm LUFS -16 (peak-capped) |
| hangup_busy.ogg (2.75 s, mono, 48k) | https://freesound.org/people/Osiruswaltz/sounds/432418/ ("busy signal") - recorded from a real phone line | https://cdn.freesound.org/previews/432/432418_4574070-hq.ogg | Osiruswaltz | CC0 1.0 | cut 1.22-3.97 s (3 busy pulses, 480+620 Hz), mono, fades, norm LUFS -18 |
| dtmf_0.ogg ... dtmf_9.ogg (0.17-0.18 s each, mono, 44.1k) | https://freesound.org/people/iggy1345/sounds/76927/ ("cell phone dial 0-9_bip") - recorded from the earpiece | https://cdn.freesound.org/previews/76/76927_1045209-hq.ogg | iggy1345 | CC0 1.0 | each digit cut from the 1-9,0 sequence (digit verified by frequency analysis), 4 ms fade in / 40 ms fade out, norm peak -6 |

## UI

| File | Source page | Direct download | Author | License | Processing |
|---|---|---|---|---|---|
| click.ogg (0.26 s, mono, 44.1k) | https://freesound.org/people/abstraktgeneriert/sounds/213004/ ("Mouse Click") | https://cdn.freesound.org/previews/213/213004_3610778-hq.ogg | abstraktgeneriert | CC0 1.0 | cut 1.02-1.28 s (press + release), mono, fades, norm peak -3 |
| window_open.ogg (0.23 s, mono, 44.1k) | https://opengameart.org/content/interface-sounds (Kenney "Interface Sounds" 1.0, file maximize_008.ogg) | https://opengameart.org/sites/default/files/kenney_interfaceSounds.zip | Kenney (kenney.nl) | CC0 1.0 | mono, 15 ms fade out, norm peak -6 |
| window_close.ogg (0.23 s, mono, 44.1k) | same pack, file minimize_008.ogg | https://opengameart.org/sites/default/files/kenney_interfaceSounds.zip | Kenney (kenney.nl) | CC0 1.0 | mono, 15 ms fade out, norm peak -6 |
| notify.ogg (0.33 s, mono, 44.1k) | same pack, file question_004.ogg (two descending notes, ~B4 to E4) | https://opengameart.org/sites/default/files/kenney_interfaceSounds.zip | Kenney (kenney.nl) | CC0 1.0 | mono, 30 ms fade out, norm peak -3 |
| error.ogg (0.32 s, mono, 44.1k) | https://freesound.org/people/chungus43A/sounds/817703/ ("Lenovo desktop RAM error beep") - recorded motherboard buzzer | https://cdn.freesound.org/previews/817/817703_12024110-hq.ogg | chungus43A | CC0 1.0 | first 0.32 s of the first beep, fades, norm peak -6 |
| transfer_ok.ogg (0.5 s, mono, 44.1k) | https://freesound.org/people/zerolagtime/sounds/144418/ ("Store Scanner Beep") - checkout scanner beep, derived from a recording | https://cdn.freesound.org/previews/144/144418_62484-hq.ogg | zerolagtime | CC0 1.0 | cut 0-0.5 s, mono, 150 ms fade out, norm peak -3 |
| tv_alert.ogg (1.9 s, mono, 44.1k) | https://freesound.org/people/Jofae/sounds/408141/ ("Cinematic Low Pitch Impact") | https://cdn.freesound.org/previews/408/408141_6512973-hq.ogg | Jofae | CC0 1.0 | cut 0-1.9 s of the 7 s impact, mono, 700 ms fade out, norm LUFS -16 (peak-capped). The author asks that their sounds be used in clean, appropriate projects (a request, not a license term) |

## Office

| File | Source page | Direct download | Author | License | Processing |
|---|---|---|---|---|---|
| typing_burst_01..04.ogg (0.94-1.2 s, mono, 44.1k) | https://freesound.org/people/Gamba96/sounds/320550/ ("Typing on computer keyboard") - standard desktop PC keyboard, close mic | https://cdn.freesound.org/previews/320/320550_5214135-hq.ogg | Gamba96 | CC0 1.0 | bursts cut at 6.59 s, 11.41 s, 12.42 s, 2.12 s (01-04), mono, 3 ms fade in / 60 ms fade out, norm LUFS -22 |
| chair_creak.ogg (1.35 s, mono, 44.1k) | https://freesound.org/people/kennydoug/sounds/464252/ ("Office chair - creaky") | https://cdn.freesound.org/previews/464/464252_7433899-hq.ogg | kennydoug | CC0 1.0 | cut 4.62-5.97 s (one lean creak), highpass 120 Hz to remove rumble, fades, norm LUFS -18 (peak-capped) |
| door_heavy.ogg (2.5 s, mono, 48k) | https://freesound.org/people/kyles/sounds/406197/ ("door metal big heavy close kinda slam thud echo offmic") | https://cdn.freesound.org/previews/406/406197_612689-hq.ogg | kyles | CC0 1.0 | cut 0.12-2.62 s, mono, 500 ms fade out, norm LUFS -16 |
| footsteps_hard_floor.ogg (3.75 s, mono, 48k) | https://freesound.org/people/Kinoton/sounds/546827/ ("Footsteps Leather Concrete") - leather soles, slow walk | https://cdn.freesound.org/previews/546/546827_2247456-hq.ogg | Kinoton | CC0 1.0 | cut 0.55-4.30 s (4 slow steps), mono, fades, norm LUFS -18 (peak-capped) |
| paper_shuffle.ogg (2.3 s, mono, 48k) | https://freesound.org/people/eddies2000/sounds/448463/ ("es-papershuffle") | https://cdn.freesound.org/previews/448/448463_9090982-hq.ogg | eddies2000 | CC0 1.0 | cut 0-2.3 s, mono, fades, norm LUFS -18 (peak-capped) |
| crt_power_on.ogg (2.6 s, mono, 44.1k) | https://freesound.org/people/Sanderboah/sounds/838728/ ("Computer CRT monitor turn on/off/degauss") - Compaq CRT, early 2000s | https://cdn.freesound.org/previews/838/838728_13017680-hq.ogg | Sanderboah | CC0 1.0 | cut 1.45-4.05 s (power button, degauss thunk/hum, flyback whine), highpass 35 Hz, mono, fades, norm LUFS -18 (peak-capped). The PC fan noise of the original room remains underneath |

- dtmf_star / dtmf_hash were removed: the only CC0 source was a generated tone, and this project uses recordings only. The * and # keys play no tone.

## Events (loaded from Resources/Proto/Audio)

| File | Source page | Direct download | Author | License | Processing |
|---|---|---|---|---|---|
| gunshot.ogg (1.0 s, mono, 44.1k) | https://freesound.org/people/acidsnowflake/sounds/402789/ ("Small pistol gunshot indoors") - real 9mm pistol shot recorded in a small room | https://cdn.freesound.org/previews/402/402789_7111288-hq.ogg | acidsnowflake | CC0 1.0 | cut 1.25-2.25 s (shot + room tail), stereo summed to mono, 3 ms fade in / 200 ms fade out, norm peak -1. Played by DayCycle at the first-day cull |
| escape_breath.wav (7.2 s, mono, 44.1 kHz) | https://freesound.org/people/SPAudiobooks/sounds/843335/ ("Breathe Running") | https://cdn.freesound.org/previews/843/843335_16019975-hq.mp3 | SPAudiobooks | CC0 1.0 | Cut 2.9–10.1 s of the recorded panting, mixed to mono, reduced low rumble and softened peaks. Escape ending fades the clip under the phone-call caption. |
