"""Build script for Phase 1: Orangutan SFX (Jungle Revenge / Project Rimba)."""
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
SFX_SCRIPTS = ROOT / '.agents' / 'skills' / 'sound-effects' / 'scripts'
sys.path.insert(0, str(SFX_SCRIPTS))

from sfxkit import (  # noqa: E402
    bp,
    call,
    crack,
    decay,
    fm,
    hp,
    lp,
    modal,
    noise,
    rumble,
    save,
    sound,
    thump,
    tone,
    whoosh,
)


def main() -> None:
    voices = {
        'rimba_fast': {
            'kind': 'human',
            'size': 1.38,
            'pitch': 108,
            'range': 6,
            'rate': 8.8,
            'breath': 0.24,
            'rough': 0.72,
        },
        'rimba_roar': {
            'kind': 'human',
            'size': 1.45,
            'pitch': 96,
            'range': 9,
            'rate': 3.5,
            'breath': 0.30,
            'rough': 0.88,
        },
    }

    style = {
        'space': {'size': 0.45, 'decay': 0.28, 'mix': 0.08},
        'tilt_db': -0.5,
    }

    level = {
        'mode': 'match',
        'ceiling_dbtp': -1.0,
        'limit_db': 6.0,
        'target_lufs': -14.0,
    }

    sounds = [
        sound(
            'ou_step',
            'foley',
            'Soft jungle dirt and moss paw step: muted low thump over textured leaf-dirt scuff.',
            [
                thump(0.0, 115, 52, 0.065, gain=-8.0, glide=0.03),
                noise(0.0, 0.065, 'pink', env=decay(0.065, 0.004), filt=bp(700, q=0.9), gain=10.0),
                noise(0.002, 0.045, 'pink', env=decay(0.045, 0.003), filt=bp(2400, q=1.4), gain=3.0),
            ],
            variants=5,
            vary={'pitch_cents': 45, 'time_pct': 6, 'gain_db': 1.2},
            trim_db=-8.0,
        ),
        sound(
            'ou_climb',
            'foley',
            'Tree bark grip and climb: dry hardwood modal tap, rough bark scrape, light paw pat.',
            [
                modal(0.0, 0.09, 260, t_d=3.0, modes=5, hardness=0.55, gain=-4.0),
                noise(0.004, 0.065, 'pink', env=decay(0.065, 0.004), filt=bp(1500, q=1.1), gain=11.0),
                thump(0.0, 120, 60, 0.06, gain=-11.0, glide=0.03),
            ],
            variants=4,
            vary={'pitch_cents': 40, 'time_pct': 6, 'gain_db': 1.0},
            trim_db=-6.0,
        ),
        sound(
            'ou_jump',
            'foley',
            'Springy ape leap: upward paw push tone, rising air whoosh, faint dirt push.',
            [
                tone(
                    0.0,
                    0.11,
                    [[0.0, 95, 'exp'], [0.09, 195]],
                    wave='sine',
                    env=decay(0.11, 0.003),
                    gain=0.0,
                ),
                whoosh(0.01, 0.14, 240, 1100, gain=4.0, q=1.4, color='pink', peak=0.45),
                crack(0.0, gain=-14.0, cutoff=1800, length=0.012),
            ],
            variants=4,
            vary={'pitch_cents': 30, 'time_pct': 5, 'gain_db': 0.8},
            trim_db=-2.0,
        ),
        sound(
            'ou_double_jump',
            'magic',
            'Hornbill Air Jump (Sayap Enggang): double wing-flap air whooshes and airy D5->A5 lift.',
            [
                whoosh(0.0, 0.14, 320, 1700, gain=4.0, q=1.5, color='pink', peak=0.45),
                whoosh(0.045, 0.16, 360, 1550, gain=2.0, q=1.4, color='pink', peak=0.4),
                fm(
                    0.01,
                    0.24,
                    [[0.0, 587.33, 'exp'], [0.16, 880.0]],
                    ratio=2.0,
                    index=[[0.0, 0.9, 'db'], [0.22, 0.15]],
                    env=decay(0.24, 0.008),
                    gain=-5.0,
                ),
            ],
            variants=3,
            vary={'pitch_cents': 20, 'time_pct': 4, 'gain_db': 0.8},
            trim_db=-1.0,
        ),
        sound(
            'ou_land',
            'impact',
            'Heavy ape landing: weighty thump, low soil rumble, textured dirt/grass thud.',
            [
                thump(0.0, 130, 44, 0.16, gain=-1.0, glide=0.065),
                rumble(0.0, 180, 0.15, gain=-5.0, attack=0.004),
                noise(0.0, 0.11, 'pink', env=decay(0.11, 0.003), filt=lp(1200), gain=11.0),
                noise(0.0, 0.04, 'white', env=decay(0.04, 0.002), filt=bp(1800, q=1.2), gain=0.0),
            ],
            variants=4,
            vary={'pitch_cents': 35, 'time_pct': 6, 'gain_db': 1.0},
            trim_db=-3.0,
            peak_at=0.008,
        ),
        sound(
            'ou_dash',
            'foley',
            'Fast ferocious dash: muscular push thump and aggressive dual-band wind tear.',
            [
                thump(0.0, 145, 55, 0.11, gain=-2.0, glide=0.05),
                whoosh(0.0, 0.20, 260, 1850, gain=9.0, q=1.7, color='pink', peak=0.35),
                whoosh(0.01, 0.16, 900, 3200, gain=-2.0, q=2.0, color='white', peak=0.35),
            ],
            chain={'saturation': {'drive': 0.2, 'mix': 0.5}},
            variants=4,
            vary={'pitch_cents': 30, 'time_pct': 5, 'gain_db': 0.8},
            trim_db=-1.0,
        ),
        sound(
            'ou_swipe',
            'impact',
            'Fast claw slash (Combo 1 & 2): crisp air arc, sharp claw rip, light arm weight.',
            [
                whoosh(0.0, 0.14, 420, 2400, gain=10.0, q=1.8, color='pink', peak=0.38),
                noise(
                    0.0,
                    0.11,
                    'white',
                    env=decay(0.11, 0.008),
                    filt={
                        'type': 'bandpass',
                        'cutoff': [[0.0, 1600, 'exp'], [0.05, 4200, 'exp'], [0.11, 1400]],
                        'q': 2.2,
                    },
                    gain=2.0,
                ),
                thump(0.0, 160, 75, 0.08, gain=-9.0, glide=0.04),
            ],
            variants=4,
            vary={'pitch_cents': 40, 'time_pct': 6, 'gain_db': 0.8},
            trim_db=-2.0,
        ),
        sound(
            'ou_swipe_heavy',
            'impact',
            'Savage Combo 3 finisher / Dash-Strike slash: wide deep whoosh, claw snap, exertion grunt.',
            [
                whoosh(0.0, 0.22, 220, 1750, gain=11.0, q=1.4, color='pink', peak=0.38),
                crack(0.03, gain=-4.0, cutoff=2400, length=0.012),
                call('rimba_fast', 'attack', start=0.0, gain=-4.0),
                thump(0.01, 155, 58, 0.14, gain=-3.0, glide=0.06),
            ],
            chain={'saturation': {'drive': 0.28, 'mix': 0.6}},
            variants=3,
            vary={'pitch_cents': 25, 'time_pct': 5, 'gain_db': 0.8},
            trim_db=0.0,
        ),
        sound(
            'ou_hit',
            'impact',
            'Punchy normal claw impact: contact crack, meaty flesh slap, upper claw tear, tight thump.',
            [
                crack(0.0, gain=-5.5, cutoff=2100, length=0.010),
                noise(0.0, 0.085, 'pink', env=decay(0.085, 0.002), filt=bp(900, q=0.85), gain=16.0),
                noise(0.0, 0.045, 'white', env=decay(0.045, 0.002), filt=bp(2400, q=1.5), gain=6.0),
                thump(0.0, 165, 54, 0.14, gain=-1.0, glide=0.05),
            ],
            chain={
                'saturation': {'drive': 0.35, 'mix': 0.65},
                'compressor': {'threshold_db': -16, 'ratio': 3.5, 'attack_ms': 4, 'release_ms': 70},
            },
            variants=4,
            vary={'pitch_cents': 35, 'time_pct': 5, 'gain_db': 0.8},
            trim_db=0.0,
            peak_at=0.005,
        ),
        sound(
            'ou_hit_heavy',
            'impact',
            'Heavy Finisher / Momentum Strike impact: double crack, deep bone thump, low rumble, tearing crunch.',
            [
                crack(0.0, gain=-2.0, cutoff=2400, length=0.012),
                crack(0.014, gain=-6.0, cutoff=1500, length=0.018),
                thump(0.0, 175, 38, 0.28, gain=1.0, glide=0.08),
                rumble(0.0, 160, 0.26, gain=0.0, attack=0.004),
                noise(0.0, 0.14, 'pink', env=decay(0.14, 0.003), filt=bp(850, q=0.8), gain=15.0),
                noise(0.004, 0.06, 'white', env=decay(0.06, 0.003), filt=bp(2600, q=1.4), gain=6.0),
            ],
            chain={
                'saturation': {'drive': 0.45, 'mix': 0.75},
                'room': {'size': 0.7, 'decay': 0.45, 'mix': 0.14},
            },
            variants=3,
            vary={'pitch_cents': 25, 'time_pct': 5, 'gain_db': 0.8},
            trim_db=2.0,
            peak_at=0.006,
        ),
        sound(
            'ou_pogo',
            'impact',
            'Pogo / Parry deflect bounce: crisp contact snap, bright deflect ring, elastic upward spring.',
            [
                crack(0.0, gain=-6.0, cutoff=2800, length=0.008),
                modal(
                    0.0,
                    0.19,
                    520,
                    t_d=28.0,
                    hardness=0.85,
                    gain=-3.0,
                    ratios=[1.0, 1.5, 2.02, 2.76, 3.51, 4.4],
                ),
                tone(
                    0.0,
                    0.13,
                    [[0.0, 210, 'exp'], [0.06, 540, 'exp'], [0.13, 660]],
                    wave='triangle',
                    env=decay(0.13, 0.003),
                    gain=-3.0,
                ),
            ],
            chain={'saturation': {'drive': 0.22, 'mix': 0.5}},
            variants=4,
            vary={'pitch_cents': 25, 'time_pct': 5, 'gain_db': 0.8},
            trim_db=0.0,
            peak_at=0.005,
        ),
        sound(
            'ou_grapple',
            'foley',
            'Vine Grapple whip & branch latch: fast vine whip, crack, canopy wood knock and taut pull.',
            [
                whoosh(0.0, 0.08, 480, 2600, gain=8.0, q=2.0, color='pink', peak=0.35),
                crack(0.018, gain=-5.0, cutoff=2600, length=0.009),
                modal(0.020, 0.11, 230, t_d=3.5, modes=5, hardness=0.72, gain=1.0),
                thump(0.020, 160, 95, 0.08, gain=-5.0, glide=0.04),
            ],
            variants=4,
            vary={'pitch_cents': 30, 'gain_db': 0.8},
            trim_db=-1.0,
            peak_at=0.022,
        ),
        sound(
            'ou_roar',
            'voice',
            'Auman Rimba (Q): Borneo male orangutan throat-sac roar, rough chest growl and shockwave.',
            [
                call('rimba_roar', 'attack', start=0.0, gain=2.0),
                tone(
                    0.02,
                    0.58,
                    [[0.0, 118, 'exp'], [0.12, 132, 'exp'], [0.58, 68]],
                    wave='saw',
                    filt=lp(340, q=1.4),
                    tremolo={'rate_hz': 54, 'depth': 0.65},
                    env=[[0.0, 0.0, 'cos'], [0.06, 1.0], [0.42, 0.8, 'db'], [0.58, 0.0]],
                    gain=-4.0,
                ),
                thump(0.0, 155, 42, 0.42, gain=1.0, glide=0.14),
                whoosh(0.0, 0.48, 180, 1300, gain=8.0, q=1.1, color='pink', peak=0.22),
            ],
            chain={
                'saturation': {'drive': 0.38, 'mix': 0.7},
                'room': {'size': 1.15, 'decay': 0.85, 'mix': 0.22},
            },
            variants=3,
            vary={'pitch_cents': 20, 'time_pct': 4, 'gain_db': 0.8},
            trim_db=2.0,
        ),
        sound(
            'ou_heal',
            'magic',
            'Jungle Spirit Heal / Extinguish Burn (E): rising D-major organic chimes and cooling mist.',
            [
                fm(
                    0.0,
                    0.22,
                    293.66,
                    ratio=2.0,
                    index=[[0.0, 0.9, 'db'], [0.20, 0.2]],
                    env=decay(0.22, 0.004),
                    gain=-4.0,
                ),
                fm(
                    0.06,
                    0.24,
                    440.0,
                    ratio=2.0,
                    index=[[0.0, 0.9, 'db'], [0.22, 0.2]],
                    env=decay(0.24, 0.004),
                    gain=-4.0,
                ),
                fm(
                    0.12,
                    0.26,
                    587.33,
                    ratio=2.0,
                    index=[[0.0, 0.9, 'db'], [0.24, 0.2]],
                    env=decay(0.26, 0.004),
                    gain=-3.0,
                ),
                fm(
                    0.18,
                    0.34,
                    739.99,
                    ratio=2.0,
                    index=[[0.0, 0.8, 'db'], [0.30, 0.15]],
                    env=decay(0.34, 0.005),
                    gain=-2.0,
                ),
                noise(
                    0.02,
                    0.42,
                    'pink',
                    env=[[0.0, 0.0, 'cos'], [0.12, 1.0, 'cos'], [0.42, 0.0]],
                    filt={
                        'type': 'bandpass',
                        'cutoff': [[0.0, 900, 'exp'], [0.22, 2400, 'exp'], [0.42, 1400]],
                        'q': 1.2,
                    },
                    gain=3.0,
                ),
            ],
            chain={'room': {'size': 0.85, 'decay': 0.65, 'mix': 0.18}},
            variants=3,
            vary={'pitch_cents': 15, 'time_pct': 4, 'gain_db': 0.8},
            trim_db=-1.0,
        ),
        sound(
            'ou_hurt',
            'voice',
            'Orangutan Hurt: pained ape yelp/grunt layered over dull body impact.',
            [
                call('rimba_fast', 'hurt', start=0.01, gain=1.0),
                thump(0.0, 135, 50, 0.13, gain=1.0, glide=0.05),
                noise(0.0, 0.08, 'pink', env=decay(0.08, 0.003), filt=lp(900), gain=5.0),
            ],
            variants=4,
            vary={'pitch_cents': 30, 'time_pct': 5, 'gain_db': 0.8},
            trim_db=1.0,
        ),
        sound(
            'ou_death',
            'voice',
            'Orangutan KO / Fall: deep defeated groan followed by heavy jungle floor collapse.',
            [
                call('rimba_roar', 'death', start=0.0, gain=1.0),
                thump(0.32, 115, 36, 0.28, gain=2.0, glide=0.09),
                rumble(0.32, 140, 0.30, gain=1.0, attack=0.008),
            ],
            chain={'room': {'size': 0.8, 'decay': 0.6, 'mix': 0.16}},
            variants=2,
            vary={'pitch_cents': 20, 'time_pct': 5, 'gain_db': 0.8},
            trim_db=1.0,
        ),
    ]

    flows = [
        {'name': '3-Hit Combo', 'sounds': ['ou_swipe', 'ou_hit', 'ou_swipe', 'ou_hit', 'ou_swipe_heavy', 'ou_hit_heavy'], 'gap': -0.06},
        {'name': 'Grapple -> Momentum Strike', 'sounds': ['ou_grapple', 'ou_swipe_heavy', 'ou_hit_heavy'], 'gap': 0.08},
        {'name': 'Jump -> Double Jump -> Pogo -> Land', 'sounds': ['ou_jump', 'ou_double_jump', 'ou_pogo', 'ou_land'], 'gap': 0.18},
        {'name': 'Dash -> Dash Strike', 'sounds': ['ou_dash', 'ou_swipe_heavy', 'ou_hit'], 'gap': -0.05},
        {'name': 'Hurt -> Auman Rimba -> Heal', 'sounds': ['ou_hurt', 'ou_roar', 'ou_heal'], 'gap': 0.22},
        {'name': 'Run & Tree Climb', 'sounds': ['ou_step', 'ou_step', 'ou_climb', 'ou_climb'], 'gap': 0.16},
    ]

    out_path = Path(__file__).resolve().parent / 'project.json'
    save(
        out_path,
        'Jungle Revenge - Phase 1: Orangutan SFX',
        sounds,
        variants=4,
        voices=voices,
        style=style,
        level=level,
        flows=flows,
        notes='Phase 1 Orangutan sound set for Jungle Revenge (Borneo rainforest, Neon White BGM D-minor/pentatonic).',
    )
    print(f'Wrote {out_path} ({len(sounds)} sounds, {len(flows)} flows)')


if __name__ == '__main__':
    main()
