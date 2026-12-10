"""Cuts the self-recorded take into the submission demo.

usage: python edit.py <take folder> <out.mp4>
Reads [DEMO] markers from <take>.log, renders captions/cards with cards.py, renders every segment
with ffmpeg (game picture framed at 1664x936 over a caption band), then joins them and normalises loudness.
"""
import json
import os
import re
import subprocess
import sys

import cards

FF = "ffmpeg"
TAKE = sys.argv[1]
OUT = sys.argv[2]
WORK = os.path.join(TAKE, "edit")
os.makedirs(WORK, exist_ok=True)
VIDEO = os.path.join(TAKE, "video.mp4")
AUDIO = os.path.join(TAKE, "audio.wav")
GOLD, CREAM = (255, 214, 90), (255, 246, 220)
MUSIC_DIR = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Assets", "Script", "Music_Loading")
if not os.path.isdir(MUSIC_DIR):
    MUSIC_DIR = "D:/Unity/rfg/Assets/Script/Music_Loading"
MENU_BGM = "Whispers in the Field.wav"
GAME_BGM = "GamePlay_music.wav"
WIN_BGM = "Victory.wav"
BED_GAIN = 0.6   # music sits a little under the game's sound effects

# ---------------------------------------------------------------- markers
markers = []
for line in open(TAKE + ".log", encoding="utf-8", errors="ignore"):
    m = re.match(r"\[DEMO\] ([\d.]+) (.*)", line.strip())
    if m:
        markers.append((float(m.group(1)), m.group(2)))


def at(name, n=1, after=0.0):
    """Time of the n-th marker starting with `name` (after time `after`)."""
    hits = [t for t, e in markers if e.startswith(name) and t >= after]
    if len(hits) < n:
        raise KeyError(f"marker {name!r} #{n} after {after} not found")
    return hits[n - 1]


def has(name, after=0.0):
    return any(e.startswith(name) and t >= after for t, e in markers)


def run(args):
    r = subprocess.run([FF, "-hide_banner", "-loglevel", "error", "-y"] + args)
    if r.returncode:
        raise SystemExit("ffmpeg failed: " + " ".join(args))


def frame(t, path):
    run(["-ss", f"{t:.2f}", "-i", VIDEO, "-frames:v", "1", path])
    return path


# ---------------------------------------------------------------- segments
segments = []   # (kind, data)
cues = {}       # name -> (segment index, seconds into that segment's source)


def clip(start, end, title, sub="", speed=1.0):
    segments.append(("clip", dict(start=max(0.0, start), end=end, title=title, sub=sub, speed=speed)))


def card(lines, seconds, bg_time, audio_time, kicker=None):
    segments.append(("card", dict(lines=lines, seconds=seconds, bg=bg_time, audio=audio_time, kicker=kicker)))


def build_plan():
    med = at("scene GameScene_medium")
    hard = at("scene GameScene_hard") if has("scene GameScene_hard") else None
    q1 = at("quiz", 1)
    g0, g1 = at("guide_open"), at("guide_closed")
    x2 = at("speed_x2")
    win_scene = at("scene WinScene_2")
    med_end = at("level_end")

    card([("RICE FIELD GUARDIAN", 110, GOLD), ("Farm Levels Update", 58, CREAM)], 4.5,
         bg_time=x2 + 20, audio_time=4.0, kicker="A pixel-art defence game about natural pest control")
    clip(0.5, at("scene Difficulty"), "Meet CrazyReach, your farming guide", "Redesigned welcome dialogue in the game's own pixel-art style", speed=1.5)
    clip(at("scene Difficulty"), med, "Two brand-new levels on Medium and Hard")
    cues["medium"] = (len(segments), 0.0)
    clip(at("intro_card"), at("intro_closed") + 0.6, "NEW: Monsoon Paddies", "A new rainy-season map, drawn to match the game's pixel art")
    h0 = at("intro_closed") + 0.6
    clip(h0, min(h0 + 16, at("pest_card", 1) - 0.3), "Harvest ripe crops, spend the grain on natural allies",
         "Rice, corn, cabbage and chili each grow and pay differently")
    clip(at("pest_card", 1) - 0.2, at("pest_card_closed", 1) + 0.5, "Every new pest comes with a real-world fact",
         "...and a tip on which ally beats it")
    clip(at("pest_card_closed", 1) + 0.5, at("pest_card_closed", 1) + 13, "Six allies, each with its own job",
         "Ladybugs bite, frogs gulp, spiders web, crows peck, ducks patrol, scarecrows block")
    f0 = at("pest_card_closed", 1, after=x2) + 0.4 if has("pest_card_closed", after=x2) else x2 + 1
    clip(f0, f0 + 12, "Double speed for the bigger waves", "Frogs swallow small pests whole, then need time to digest")
    clip(q1 - 0.3, at("quiz_closed", 1) + 0.4, "Farmer's Quiz between waves", "Right answers earn +50 grain and an explanation")
    clip(max(g0, at("quiz_closed", 1) + 0.4), g1 + 0.4, "Field Guide", "16 crops, allies and pests to discover", speed=1.5)
    late = max(g1 + 5, med_end - 40)
    clip(late, late + 14, "Armyworms and snails need teamwork", "Scarecrows block, spiders slow, crows finish them off")
    cues["win1"] = (len(segments), win_scene - (med_end - 6))
    clip(med_end - 6, win_scene + 4.5, "Harvest saved!")
    if hard is not None:
        cues["hard"] = (len(segments), 0.0)
        clip(at("intro_card", 1, after=hard), at("intro_closed", 1, after=hard) + 0.5, "NEW: Harvest Dusk",
             "The Hard level: golden rice at sunset, lanterns and fireflies")
        rat = [t for t, e in markers if e == "pest_card" and t > hard]
        # find the rat card: the last pest card of the Hard level
        if rat:
            r = rat[-1]
            clip(r - 0.2, at("pest_card_closed", 1, after=r) + 0.5, "Field rats come out at dusk",
                 "Fast, tough and very hungry")
            clip(at("pest_card_closed", 1, after=r) + 0.5, at("pest_card_closed", 1, after=r) + 14,
                 "Hold the line until the harvest is in")
        if has("scene WinScene_3"):
            hend = at("level_end", 1, after=hard)
            cues["win2"] = (len(segments), at("scene WinScene_3") - (hend - 7))
            clip(hend - 7, at("scene WinScene_3") + 3.5, "Harvest Dusk cleared",
                 "Both levels were won by the autopilot in one uninterrupted take")
    cues["end"] = (len(segments), 0.0)
    card([("What's new", 72, GOLD),
          ("2 new levels and maps  -  4 crops  -  3 new pests  -  2 new allies", 40, CREAM),
          ("Pest fact cards  -  Farmer's Quiz  -  Field Guide", 40, CREAM),
          ("Bug fixes across all three difficulties", 40, CREAM),
          ("Made with Unity  -  art and sound generated with Python", 32, (200, 220, 190))], 7.0,
         bg_time=x2 + 30, audio_time=10.0)


# ---------------------------------------------------------------- soundtrack
def seg_duration(kind, d):
    return (d["end"] - d["start"]) / d["speed"] if kind == "clip" else d["seconds"]


def video_time(cue):
    """Where a cue lands in the finished video."""
    idx, into = cues[cue]
    start = sum(seg_duration(k, d) for k, d in segments[:idx])
    kind, d = segments[idx]
    return start + (into / d["speed"] if kind == "clip" else into)


def build_bed(path):
    """One continuous music track: the menu theme under the intro, the gameplay theme running through each
    level, the victory jingle exactly when each win screen appears, then the menu theme under the end card.
    Used when the take was recorded with the in-game music muted (-demoNoMusic), so nothing doubles up."""
    total = sum(seg_duration(k, d) for k, d in segments)
    pieces = []   # (file, start in video, length, fade in, fade out)
    t_med = video_time("medium")
    t_win1 = video_time("win1")
    pieces.append((MENU_BGM, 0.0, t_med + 0.8, 0.8, 1.2))
    pieces.append((GAME_BGM, t_med - 0.4, t_win1 - (t_med - 0.4), 1.0, 0.6))
    pieces.append((WIN_BGM, t_win1, 7.1, 0.05, 0.8))
    if "win2" in cues:
        t_hard = max(video_time("hard"), t_win1 + 5.5)
        t_win2 = video_time("win2")
        pieces.append((GAME_BGM, t_hard, t_win2 - t_hard, 1.5, 0.6))
        pieces.append((WIN_BGM, t_win2, 7.1, 0.05, 0.8))
        tail = t_win2 + 6.0
    else:
        tail = video_time("end")
    pieces.append((MENU_BGM, tail, total - tail, 1.5, 2.0))

    args, chains = [], []
    for i, (name, start, length, fin, fout) in enumerate(pieces):
        length = max(0.5, min(length, total - start))
        args += ["-stream_loop", "-1", "-t", f"{length:.3f}", "-i", os.path.join(MUSIC_DIR, name)]
        ms = int(round(start * 1000))
        chains.append(f"[{i}:a]aresample=48000,aformat=channel_layouts=stereo,"
                      f"afade=in:st=0:d={fin},afade=out:st={max(0, length - fout):.3f}:d={fout},"
                      f"adelay={ms}|{ms},volume={BED_GAIN}[m{i}]")
        print(f"bed {name:28s} at {start:6.1f}s for {length:5.1f}s")
    mix = "".join(f"[m{i}]" for i in range(len(pieces)))
    graph = ";".join(chains) + f";{mix}amix=inputs={len(pieces)}:normalize=0,apad,atrim=0:{total:.3f}[a]"
    run(args + ["-filter_complex", graph, "-map", "[a]", "-ar", "48000", "-ac", "2", path])
    return path


# ---------------------------------------------------------------- rendering
def render():
    spec = {"captions": [], "cards": []}
    jobs = []
    for i, (kind, d) in enumerate(segments):
        if kind == "clip":
            cap = os.path.join(WORK, f"cap{i:02d}.png")
            spec["captions"].append({"path": cap, "title": d["title"], "sub": d["sub"]})
            jobs.append((i, kind, d, cap))
        else:
            bg = frame(d["bg"], os.path.join(WORK, f"bg{i:02d}.png"))
            png = os.path.join(WORK, f"card{i:02d}.png")
            spec["cards"].append({"path": png, "bg": bg, "lines": [[t, s, list(c)] for t, s, c in d["lines"]], "kicker": d["kicker"]})
            jobs.append((i, kind, d, png))
    json.dump(spec, open(os.path.join(WORK, "spec.json"), "w"))
    for c in spec["captions"]:
        cards.caption(c["path"], c["title"], c.get("sub", ""))
    for c in spec["cards"]:
        cards.card(c["path"], c["bg"], [(t, s, tuple(col)) for t, s, col in c["lines"]], c.get("kicker"))

    parts = []
    for i, kind, d, png in jobs:
        out = os.path.join(WORK, f"seg{i:02d}.mp4")
        if kind == "clip":
            src = d["end"] - d["start"]
            dur = src / d["speed"]
            sp = d["speed"]
            vf = (f"[0:v]setpts=(PTS-STARTPTS)/{sp},scale=1664:936:flags=lanczos,"
                  f"pad=1920:1080:128:18:color=0x182216[g];[g][2:v]overlay=0:0[o];"
                  f"[o]fade=in:st=0:d=0.25,fade=out:st={dur - 0.3:.2f}:d=0.3,fps=30[v];"
                  f"[1:a]{'atempo=' + str(sp) + ',' if sp != 1 else ''}"
                  f"afade=in:st=0:d=0.2,afade=out:st={dur - 0.3:.2f}:d=0.3[a]")
            run(["-ss", f"{d['start']:.2f}", "-t", f"{src:.2f}", "-i", VIDEO,
                 "-ss", f"{d['start']:.2f}", "-t", f"{src:.2f}", "-i", AUDIO,
                 "-loop", "1", "-t", f"{dur:.2f}", "-i", png,
                 "-filter_complex", vf, "-map", "[v]", "-map", "[a]", "-t", f"{dur:.2f}",
                 "-c:v", "libx264", "-preset", "medium", "-crf", "18", "-pix_fmt", "yuv420p", "-r", "30",
                 "-c:a", "aac", "-b:a", "192k", "-ar", "48000", "-ac", "2", out])
        else:
            dur = d["seconds"]
            vf = (f"[0:v]fps=30,format=yuv420p,fade=in:st=0:d=0.4,fade=out:st={dur - 0.4:.2f}:d=0.4[v];"
                  f"[1:a]volume=0.8,afade=in:st=0:d=0.4,afade=out:st={dur - 0.6:.2f}:d=0.6[a]")
            run(["-loop", "1", "-t", f"{dur:.2f}", "-i", png,
                 "-ss", f"{d['audio']:.2f}", "-t", f"{dur:.2f}", "-i", AUDIO,
                 "-filter_complex", vf, "-map", "[v]", "-map", "[a]", "-t", f"{dur:.2f}",
                 "-c:v", "libx264", "-preset", "medium", "-crf", "18", "-pix_fmt", "yuv420p", "-r", "30",
                 "-c:a", "aac", "-b:a", "192k", "-ar", "48000", "-ac", "2", out])
        parts.append(out)
        print("segment", i, kind, f"{dur:.1f}s")

    bed = build_bed(os.path.join(WORK, "bed.wav")) if has("music_muted") and "--no-music" not in sys.argv else None

    lst = os.path.join(WORK, "parts.txt")
    with open(lst, "w") as f:
        for p in parts:
            f.write(f"file '{os.path.abspath(p)}'\n")
    joined = os.path.join(WORK, "joined.mp4")
    run(["-f", "concat", "-safe", "0", "-i", lst, "-c", "copy", joined])
    if bed:
        run(["-i", joined, "-i", bed, "-filter_complex",
             "[0:a][1:a]amix=inputs=2:duration=first:normalize=0,loudnorm=I=-16:TP=-1.5:LRA=11[a]",
             "-map", "0:v", "-map", "[a]", "-c:v", "copy", "-c:a", "aac", "-b:a", "192k",
             "-ar", "48000", "-movflags", "+faststart", OUT])
    else:
        run(["-i", joined, "-c:v", "copy", "-af", "loudnorm=I=-16:TP=-1.5:LRA=11", "-c:a", "aac", "-b:a", "192k",
             "-ar", "48000", "-movflags", "+faststart", OUT])
    print("wrote", OUT)


if __name__ == "__main__":
    build_plan()
    for kind, d in segments:
        print(kind, {k: (round(v, 2) if isinstance(v, float) else v) for k, v in d.items() if k != "lines"})
    if "--plan" not in sys.argv:
        render()
