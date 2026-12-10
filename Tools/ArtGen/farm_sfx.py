"""Synthesises the small 8-bit style sound effects used by the Farm levels."""
import math, os, random, struct, sys, wave

RATE = 22050
OUT = sys.argv[1] if len(sys.argv) > 1 else '.'


def write(name, samples):
    path = os.path.join(OUT, name + '.wav')
    with wave.open(path, 'wb') as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(RATE)
        w.writeframes(b''.join(struct.pack('<h', int(max(-1, min(1, s)) * 30000)) for s in samples))


def tone(freq, dur, vol=0.5, wave_='square', attack=0.005, release=0.06, slide=0.0):
    n = int(dur * RATE)
    out, ph = [], 0.0
    for i in range(n):
        t = i / RATE
        f = freq + slide * t
        ph += f / RATE
        if wave_ == 'square':
            v = 1.0 if (ph % 1) < 0.5 else -1.0
        elif wave_ == 'tri':
            v = 4 * abs((ph % 1) - 0.5) - 1
        else:
            v = math.sin(ph * 2 * math.pi)
        env = min(1, t / attack) * min(1, (dur - t) / release)
        out.append(v * vol * env)
    return out


def noise(dur, vol=0.5, lowpass=0.3):
    n = int(dur * RATE)
    out, prev = [], 0.0
    r = random.Random(7)
    for i in range(n):
        t = i / RATE
        prev = prev + lowpass * (r.uniform(-1, 1) - prev)
        out.append(prev * vol * min(1, (dur - t) / 0.05) * min(1, t / 0.003))
    return out


def seq(*parts):
    out = []
    for p in parts:
        out += p
    return out


def silence(d):
    return [0.0] * int(d * RATE)


if __name__ == '__main__':
    os.makedirs(OUT, exist_ok=True)
    write('sfx_harvest', seq(tone(660, 0.06, 0.3), tone(880, 0.06, 0.3), tone(1320, 0.14, 0.3, release=0.1)))
    write('sfx_plant', seq(noise(0.05, 0.8, 0.15), tone(180, 0.09, 0.45, 'sine', slide=-600)))
    write('sfx_pop', tone(520, 0.08, 0.35, 'tri', slide=2400))
    write('sfx_munch', seq(noise(0.04, 0.5, 0.5), silence(0.03), noise(0.04, 0.5, 0.5)))
    write('sfx_hurt', tone(140, 0.35, 0.4, 'square', slide=-180, release=0.2))
    write('sfx_correct', seq(tone(784, 0.08, 0.3), tone(988, 0.08, 0.3), tone(1175, 0.08, 0.3), tone(1568, 0.22, 0.3, release=0.15)))
    write('sfx_wrong', seq(tone(220, 0.14, 0.35), tone(165, 0.3, 0.35, release=0.2)))
    write('sfx_wave', seq(tone(392, 0.18, 0.35, 'tri'), tone(523, 0.32, 0.35, 'tri', release=0.2)))
    write('sfx_shoot', tone(900, 0.07, 0.18, 'tri', slide=-5000))
    write('sfx_click', tone(1200, 0.03, 0.2, 'square', release=0.02))
    write('sfx_win', seq(tone(523, 0.1, 0.3), tone(659, 0.1, 0.3), tone(784, 0.1, 0.3), tone(1047, 0.35, 0.3, release=0.25)))
    print('sfx written to', OUT)
