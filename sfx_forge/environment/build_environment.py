"""Build script for Phase 3: Environment & UI SFX (Jungle Revenge / Project Rimba)."""
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
SFX_SCRIPTS = ROOT / '.agents' / 'skills' / 'sound-effects' / 'scripts'
sys.path.insert(0, str(SFX_SCRIPTS))

from sfxkit import (  # noqa: E402
    bp,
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
            'env_wood_break',
            'impact',
            'Shattering crates, doors, windows and barricades: splinter crack, hollow break, plank debris knocks.',
            [
                crack(0.0, gain=-6.0, cutoff=2300, length=0.010),
                modal(0.0, 0.14, 210, t_d=3.5, modes=5, hardness=0.75, gain=-1.0),
                modal(0.04, 0.10, 260, t_d=3.2, modes=4, hardness=0.72, gain=-4.0),
                modal(0.09, 0.10, 195, t_d=3.0, modes=4, hardness=0.68, gain=-6.0),
                thump(0.0, 130, 50, 0.13, gain=-2.0, glide=0.05),
                noise(0.0, 0.12, 'pink', env=decay(0.12, 0.003), filt=bp(950, q=1.0), gain=13.0),
            ],
            chain={'saturation': {'drive': 0.32, 'mix': 0.65}},
            variants=4,
            vary={'pitch_cents': 35, 'time_pct': 5, 'gain_db': 0.8},
            trim_db=1.0,
            peak_at=0.005,
            crackle=True,
        ),
        sound(
            'env_bridge_creak',
            'foley',
            'Strained timber creak warning when player steps on crumbling bridge.',
            [
                tone(
                    0.0,
                    0.34,
                    [[0.0, 225, 'exp'], [0.22, 165, 'exp'], [0.34, 130]],
                    wave='saw',
                    env=decay(0.34, 0.015),
                    filt=bp(380, q=2.5),
                    tremolo={'rate_hz': 36, 'depth': 0.65},
                    gain=2.0,
                ),
                modal(0.02, 0.12, 195, t_d=3.2, modes=5, hardness=0.55, gain=-3.0),
                noise(0.0, 0.24, 'pink', env=decay(0.24, 0.015), filt=bp(1400, q=1.6), gain=4.0),
            ],
            variants=3,
            vary={'pitch_cents': 30, 'time_pct': 5, 'gain_db': 0.8},
            trim_db=-2.0,
        ),
        sound(
            'env_bridge_collapse',
            'impact',
            'Crumbling wooden bridge collapsing: sharp snap, cascading plank breaks, heavy drop, rumble.',
            [
                crack(0.0, gain=-4.0, cutoff=2400, length=0.012),
                modal(0.0, 0.12, 190, t_d=3.2, modes=5, hardness=0.8, gain=1.0),
                modal(0.055, 0.12, 245, t_d=3.2, modes=5, hardness=0.78, gain=-1.0),
                modal(0.115, 0.14, 165, t_d=3.0, modes=5, hardness=0.75, gain=-3.0),
                thump(0.0, 145, 42, 0.22, gain=-1.0, glide=0.07),
                rumble(0.02, 180, 0.28, gain=-1.0, attack=0.008),
                noise(0.0, 0.16, 'pink', env=decay(0.16, 0.004), filt=bp(900, q=0.9), gain=13.0),
            ],
            chain={'saturation': {'drive': 0.25, 'mix': 0.5}},
            variants=3,
            vary={'pitch_cents': 30, 'time_pct': 5, 'gain_db': 0.8},
            trim_db=1.0,
            peak_at=0.006,
            crackle=True,
        ),
        sound(
            'env_log_crash',
            'impact',
            'Heavy log bundle crane landing & pushable log slam: deep weight, hollow timber impact, earth rumble.',
            [
                thump(0.0, 150, 36, 0.30, gain=0.0, glide=0.09),
                modal(0.0, 0.22, 135, t_d=4.0, modes=5, hardness=0.75, gain=1.0),
                rumble(0.0, 175, 0.32, gain=0.0, attack=0.006),
                noise(0.0, 0.16, 'pink', env=decay(0.16, 0.004), filt=bp(850, q=0.85), gain=15.0),
            ],
            chain={
                'saturation': {'drive': 0.30, 'mix': 0.6},
                'room': {'size': 0.8, 'decay': 0.5, 'mix': 0.14},
            },
            variants=3,
            vary={'pitch_cents': 25, 'time_pct': 5, 'gain_db': 0.8},
            trim_db=2.0,
            peak_at=0.008,
        ),
        sound(
            'env_gate_slam',
            'impact',
            'Heavy timber ambush barricade slamming down: low thud, beam impact, latch clack.',
            [
                thump(0.0, 135, 38, 0.26, gain=0.0, glide=0.08),
                modal(0.0, 0.18, 175, t_d=4.2, modes=5, hardness=0.78, gain=1.0),
                modal(0.045, 0.11, 460, t_d=14.0, modes=4, hardness=0.82, gain=-4.0),
                noise(0.0, 0.12, 'pink', env=decay(0.12, 0.003), filt=bp(820, q=0.9), gain=14.0),
            ],
            chain={'saturation': {'drive': 0.25, 'mix': 0.55}},
            variants=2,
            vary={'pitch_cents': 20, 'time_pct': 4, 'gain_db': 0.8},
            trim_db=1.0,
            peak_at=0.008,
        ),
        sound(
            'env_cage_rescue',
            'magic',
            'Freeing Hornbill or Python from cage: rising D-major Bornean marimba/sape fanfare & uplifting breeze.',
            [
                fm(0.0, 0.22, 587.33, ratio=2.0, index=[[0.0, 0.9, 'db'], [0.20, 0.18]], env=decay(0.22, 0.003), gain=-3.0),
                fm(0.08, 0.24, 739.99, ratio=2.0, index=[[0.0, 0.9, 'db'], [0.22, 0.18]], env=decay(0.24, 0.003), gain=-3.0),
                fm(0.16, 0.26, 880.0, ratio=2.0, index=[[0.0, 0.9, 'db'], [0.24, 0.18]], env=decay(0.26, 0.003), gain=-2.0),
                fm(0.24, 0.45, 1174.66, ratio=2.0, index=[[0.0, 0.8, 'db'], [0.40, 0.12]], env=decay(0.45, 0.004), gain=-1.0),
                whoosh(0.04, 0.42, 420, 2200, gain=4.0, q=1.3, color='pink', peak=0.55),
            ],
            chain={'room': {'size': 0.9, 'decay': 0.7, 'mix': 0.20}},
            variants=2,
            vary={'pitch_cents': 12, 'time_pct': 3, 'gain_db': 0.6},
            trim_db=1.0,
        ),
        sound(
            'env_checkpoint',
            'magic',
            'CheckpointTotem activation / revive: warm woody totem chime + hollow totem knock.',
            [
                modal(0.0, 0.14, 293.66, t_d=6.0, modes=5, hardness=0.45, gain=-3.0),
                fm(0.0, 0.24, 293.66, ratio=2.0, index=[[0.0, 0.7, 'db'], [0.22, 0.15]], env=decay(0.24, 0.004), gain=-3.0),
                fm(0.07, 0.26, 440.0, ratio=2.0, index=[[0.0, 0.7, 'db'], [0.24, 0.15]], env=decay(0.26, 0.004), gain=-3.0),
                fm(0.14, 0.36, 587.33, ratio=2.0, index=[[0.0, 0.65, 'db'], [0.32, 0.12]], env=decay(0.36, 0.004), gain=-2.0),
            ],
            chain={'room': {'size': 0.85, 'decay': 0.65, 'mix': 0.18}},
            variants=3,
            vary={'pitch_cents': 12, 'time_pct': 3, 'gain_db': 0.6},
            trim_db=0.0,
        ),
        sound(
            'env_crate_reward',
            'magic',
            'Short Adrenaline pickup chime from BreakableCrate: two quick bright leaf-drop notes.',
            [
                fm(0.0, 0.14, 880.0, ratio=2.0, index=[[0.0, 0.6, 'db'], [0.12, 0.1]], env=decay(0.14, 0.003), gain=-3.0),
                fm(0.055, 0.22, 1174.66, ratio=2.0, index=[[0.0, 0.6, 'db'], [0.20, 0.1]], env=decay(0.22, 0.003), gain=-2.0),
            ],
            variants=3,
            vary={'pitch_cents': 15, 'time_pct': 4, 'gain_db': 0.6},
            trim_db=-2.0,
        ),
        sound(
            'env_fire_hit',
            'impact',
            'FireChaseWall scorch and BurningBranch overheat: searing flame burst and crackling hiss.',
            [
                thump(0.0, 155, 40, 0.24, gain=1.0, glide=0.075),
                whoosh(0.0, 0.36, 220, 1900, gain=10.0, q=1.2, color='pink', peak=0.18),
                noise(0.0, 0.32, 'white', env=decay(0.32, 0.008), filt=bp(3200, q=1.2), gain=2.0),
            ],
            chain={'saturation': {'drive': 0.35, 'mix': 0.6}},
            variants=3,
            vary={'pitch_cents': 25, 'time_pct': 5, 'gain_db': 0.8},
            trim_db=1.0,
            peak_at=0.008,
            crackle=True,
        ),
        sound(
            'env_saw_hum',
            'ambience',
            'Seamless 2-second circular buzzsaw loop for TrackBuzzsaw.',
            [
                tone(
                    0.0,
                    2.0,
                    120.0,
                    wave='saw',
                    filt=lp(850, q=1.2),
                    tremolo={'rate_hz': 16, 'depth': 0.30},
                    gain=-2.0,
                ),
                fm(0.0, 2.0, 480.0, ratio=1.5, index=1.4, filt=bp(1800, q=1.5), gain=-7.0),
                noise(0.0, 2.0, 'pink', filt=bp(2600, q=1.2), gain=2.0),
            ],
            chain={'saturation': {'drive': 0.35, 'mix': 0.6}},
            use='loop',
            loop={'seconds': 2.0},
            variants=1,
            trim_db=-9.0,
        ),
        sound(
            'ui_click',
            'ui',
            'Immediate hardwood button click: warm oak tap with crisp upward lift.',
            [
                modal(0.0, 0.055, 680, t_d=3.5, modes=4, hardness=0.65, gain=-1.0),
                tone(
                    0.0,
                    0.055,
                    [[0.0, 440, 'exp'], [0.05, 587.33]],
                    wave='triangle',
                    env=decay(0.055, 0.0005),
                    gain=-5.0,
                ),
            ],
            chain={'eq': {'low_cut_hz': 160, 'high_cut_hz': 4500}},
            style=False,
            variants=3,
            vary={'pitch_cents': 18, 'gain_db': 0.5},
            trim_db=-5.0,
        ),
        sound(
            'ui_back',
            'ui',
            'Mirror downward hardwood UI back/close tap.',
            [
                modal(0.0, 0.055, 560, t_d=3.5, modes=4, hardness=0.60, gain=-1.0),
                tone(
                    0.0,
                    0.060,
                    [[0.0, 587.33, 'exp'], [0.055, 440]],
                    wave='triangle',
                    env=decay(0.060, 0.0005),
                    gain=-5.0,
                ),
            ],
            chain={'eq': {'low_cut_hz': 160, 'high_cut_hz': 4500}},
            style=False,
            variants=2,
            vary={'pitch_cents': 15, 'gain_db': 0.5},
            trim_db=-5.0,
        ),
        sound(
            'ui_stage_clear',
            'magic',
            'Triumphant Stage Clear / Ambush Clear Bornean D-major fanfare.',
            [
                fm(0.0, 0.22, 587.33, ratio=2.0, index=[[0.0, 0.8, 'db'], [0.20, 0.15]], env=decay(0.22, 0.003), gain=-3.0),
                fm(0.09, 0.24, 739.99, ratio=2.0, index=[[0.0, 0.8, 'db'], [0.22, 0.15]], env=decay(0.24, 0.003), gain=-3.0),
                fm(0.18, 0.26, 880.0, ratio=2.0, index=[[0.0, 0.8, 'db'], [0.24, 0.15]], env=decay(0.26, 0.003), gain=-2.0),
                fm(0.27, 0.60, 1174.66, ratio=2.0, index=[[0.0, 0.7, 'db'], [0.50, 0.10]], env=decay(0.60, 0.004), gain=0.0),
                tone(0.27, 0.55, 293.66, wave='triangle', env=decay(0.55, 0.015), gain=-7.0),
                tone(0.27, 0.55, 440.0, wave='triangle', env=decay(0.55, 0.015), gain=-8.0),
            ],
            chain={'room': {'size': 1.0, 'decay': 0.85, 'mix': 0.22}},
            style=False,
            variants=2,
            vary={'pitch_cents': 10, 'time_pct': 3, 'gain_db': 0.5},
            trim_db=1.0,
        ),
    ]

    flows = [
        {'name': 'Crate & Bridge', 'sounds': ['env_wood_break', 'env_crate_reward', 'env_bridge_creak', 'env_bridge_collapse'], 'gap': 0.22},
        {'name': 'Totem & Rescue & Barricade', 'sounds': ['env_checkpoint', 'env_wood_break', 'env_cage_rescue', 'env_gate_slam', 'env_log_crash'], 'gap': 0.20},
        {'name': 'UI Click & Back & Stage Clear', 'sounds': ['ui_click', 'ui_back', 'ui_stage_clear'], 'gap': 0.25},
    ]

    out_path = Path(__file__).resolve().parent / 'project.json'
    save(
        out_path,
        'Jungle Revenge - Phase 3: Environment & UI SFX',
        sounds,
        variants=3,
        style=style,
        level=level,
        flows=flows,
        notes='Phase 3 Environment & UI sound set for Jungle Revenge.',
    )
    print(f'Wrote {out_path} ({len(sounds)} sounds, {len(flows)} flows)')


if __name__ == '__main__':
    main()
