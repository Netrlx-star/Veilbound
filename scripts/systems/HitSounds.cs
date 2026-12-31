using Godot;
using System.Collections.Generic;
using static Veilbound.Systems.SoundSynth;

namespace Veilbound.Systems;

/// <summary>
/// Hits in layers (a body by weight, a material by enemy, a fall when it dies) and the sounds of events that used to be
/// silent or borrowed another event's recording. Levels are the loudest 50 ms in dBFS. A light hit is about -18 in all;
/// a tick is 12 dB under it, a heavy hit 3 over it, a kill 2, being hurt 5. Only cues may rise or ring above 1 kHz.
/// </summary>
public partial class AudioManager
{
    private const int Takes = 4;   // recordings of a sound that is heard all the time

    private void BuildHitSfx()
    {
        // ── Body, by weight ──
        Sound(SfxType.HitTick, 1, 0.035f, -30f, Hiss(1700f, 1300f, 1f, 90f, 1.5f));
        Sound(SfxType.HitLight, Takes, 0.09f, -20f,
            Tone(230f, 95f, 1f, 30f) with { Drop = 45f }, Hiss(2300f, 1500f, 0.5f, 85f));
        Sound(SfxType.HitMedium, Takes, 0.14f, -18.8f,
            Tone(200f, 72f, 1f, 20f) with { Drop = 34f, Drive = 1.2f }, Hiss(620f, 320f, 0.5f, 28f), Hiss(2100f, 1400f, 0.45f, 80f));
        Sound(SfxType.HitHeavy, Takes, 0.23f, -16.5f,
            Tone(165f, 46f, 1f, 16f) with { Drop = 26f, Tail = 0.35f, TailDecay = 9f, Drive = 1.8f },
            Hiss(820f, 260f, 0.6f, 20f), Hiss(2500f, 1500f, 0.45f, 70f));

        // ── Material, by enemy ──
        Sound(SfxType.MatFlesh, Takes, 0.08f, -22.5f, Hiss(760f, 380f, 1f, 34f, 0.8f), Tone(150f, 92f, 0.4f, 34f));
        Sound(SfxType.MatSlime, Takes, 0.13f, -22.5f, Hiss(460f, 240f, 1f, 20f, 3f, 34f), Tone(290f, 120f, 0.7f, 20f) with { Drop = 24f });
        Sound(SfxType.MatWings, Takes, 0.08f, -22.5f, Hiss(3300f, 2400f, 1f, 26f, 1f, 62f));
        Sound(SfxType.MatStone, Takes, 0.10f, -22.5f, [Hiss(1500f, 850f, 1f, 52f, 1.4f), .. Ring(540f, 0.7f, 42f, 0f, 1f, 1.52f, 2.31f)]);
        Sound(SfxType.MatShell, Takes, 0.09f, -22.5f, Hiss(2100f, 1500f, 1f, 80f, 2f), Hiss(1600f, 1150f, 0.8f, 70f, 2f, delay: 0.020f));
        Sound(SfxType.MatMetal, Takes, 0.19f, -22.5f, [Hiss(2300f, 1500f, 0.7f, 60f), .. Ring(430f, 1f, 15f, 0f, 1f, 2.76f, 5.40f)]);

        // ── Fall ──
        Sound(SfxType.KillWet, Takes, 0.26f, -16f,
            Hiss(640f, 210f, 1f, 13f) with { Crackle = 90f }, Tone(180f, 52f, 0.9f, 12f) with { Drop = 16f });
        Sound(SfxType.KillHeavy, Takes, 0.32f, -16f,
            Tone(140f, 42f, 1f, 11f) with { Drop = 18f, Drive = 1.4f }, Hiss(480f, 190f, 0.6f, 14f), Tone(78f, 46f, 0.9f, 15f, delay: 0.10f));
        Sound(SfxType.KillBrittle, Takes, 0.28f, -16f,
            Hiss(2300f, 1100f, 1f, 13f) with { Crackle = 150f }, Hiss(760f, 420f, 0.7f, 18f), Tone(120f, 60f, 0.5f, 18f));

        // ── Impacts without a victim ──
        Sound(SfxType.WallHit, Takes, 0.07f, -27f, Hiss(1300f, 760f, 1f, 58f, 1.2f));
        Sound(SfxType.PotBreak, Takes, 0.22f, -20f, [Hiss(2100f, 900f, 1f, 20f) with { Crackle = 130f }, .. Ring(690f, 0.8f, 16f, 0f, 1f, 1.71f, 2.43f)]);
        Sound(SfxType.RockBreak, Takes, 0.30f, -18f, Hiss(720f, 300f, 1f, 12f) with { Crackle = 80f }, Tone(115f, 48f, 0.9f, 14f) with { Drop = 14f });
        Sound(SfxType.OrbPop, 1, 0.09f, -23f, Tone(560f, 290f, 1f, 36f), Hiss(1500f, 900f, 0.5f, 50f));
        Sound(SfxType.WebBreak, 1, 0.12f, -24f, Hiss(2500f, 1500f, 1f, 24f) with { Crackle = 260f });
        Sound(SfxType.EggBreak, 1, 0.15f, -21f, Hiss(1200f, 700f, 1f, 50f, 1.5f), Hiss(420f, 230f, 0.9f, 20f, 2f, delay: 0.022f));
        Sound(SfxType.ShellBreak, 1, 0.24f, -19f, [Hiss(1900f, 800f, 1f, 18f) with { Crackle = 150f }, Tone(150f, 70f, 0.6f, 18f), .. Ring(470f, 0.5f, 18f, 0f, 1f, 1.62f)]);
        Sound(SfxType.EggLay, 1, 0.18f, -22f, Hiss(380f, 260f, 1f, 14f, 3f, 22f), Tone(170f, 105f, 0.6f, 14f));

        // ── The hero ──
        Sound(SfxType.WardBreak, 1, 0.28f, -14.5f, [Hiss(3300f, 1200f, 1f, 19f) with { Crackle = 170f }, Tone(150f, 80f, 0.9f, 9f), .. Ring(520f, 0.7f, 10f, 0f, 1f, 1.83f)]);
        Sound(SfxType.CoinHit, 1, 0.20f, -14.5f, Tone(140f, 64f, 1f, 20f), Hiss(1300f, 1150f, 1f, 70f, 4f), Hiss(1080f, 960f, 0.9f, 70f, 4f, delay: 0.036f), Hiss(900f, 800f, 0.8f, 60f, 4f, delay: 0.076f));
        Sound(SfxType.BombPlace, 1, 0.10f, -23f, Tone(190f, 112f, 1f, 32f, WaveType.Triangle), Hiss(900f, 700f, 0.4f, 60f));
        Sound(SfxType.BombFuse, 1, 0.04f, -31f, Hiss(3700f, 2900f, 1f, 70f, 1.5f));
        Sound(SfxType.NotPossible, 1, 0.14f, -23f, Tone(196f, 185f, 1f, 34f, WaveType.Triangle), Tone(156f, 147f, 1f, 30f, WaveType.Triangle, 0.06f));
        Sound(SfxType.Bell, 1, 0.80f, -23f, Ring(311f, 1f, 4.5f, 0f, 1f, 2.0f, 2.4f, 3.0f));
        Sound(SfxType.Bellshatter, 1, 0.55f, -13.5f, [Tone(120f, 48f, 0.9f, 9f), Hiss(2400f, 1000f, 0.9f, 9f) with { Crackle = 110f }, .. Ring(233f, 1f, 7f, 0f, 1f, 2.0f, 2.4f, 3.0f)]);
        Sound(SfxType.Horn, 1, 0.75f, -21f, new Layer(WaveType.Square, 98f, 92.5f, 0.7f, 2f, Attack: 0.09f), new Layer(WaveType.Triangle, 146.8f, 138.6f, 1f, 2f, Attack: 0.09f));
        Sound(SfxType.Fireball, 1, 0.38f, -15.5f, Hiss(560f, 200f, 1f, 9f, 0.8f), Tone(98f, 40f, 0.8f, 9f) with { Drop = 10f }, Hiss(2600f, 1700f, 0.35f, 11f) with { Crackle = 90f });
        Sound(SfxType.Censer, 1, 0.32f, -19.5f, Hiss(900f, 420f, 1f, 11f, 1f, 42f), Tone(130f, 62f, 0.5f, 12f));

        // ── Enemies and bosses ──
        Sound(SfxType.SlimeLeap, 1, 0.12f, -26f, Hiss(520f, 340f, 1f, 22f, 3f), Tone(240f, 165f, 0.5f, 24f));
        Sound(SfxType.SlimeLand, 1, 0.13f, -24f, Hiss(400f, 200f, 1f, 24f, 2f), Tone(150f, 68f, 0.8f, 22f));
        Sound(SfxType.ChargerWarn, 1, 0.34f, -17.5f, Hiss(420f, 900f, 1f, 2.5f, 1.6f, 15f), Tone(105f, 200f, 0.6f, 2f, WaveType.Square));
        Sound(SfxType.ShooterWarn, 1, 0.24f, -23f, Hiss(700f, 1500f, 1f, 5f, 2.5f, attack: 0.08f), Tone(210f, 330f, 0.5f, 5f, WaveType.Triangle));
        // The Weaver's empty skin: a dry rattle that rises, with a hollow tone under it
        Sound(SfxType.WarnHusk, 1, 0.40f, -16f, Hiss(900f, 2100f, 1f, 3f, 2f, 26f, attack: 0.05f), Tone(330f, 495f, 0.9f, 3f, WaveType.Triangle), Tone(495f, 742f, 0.5f, 3f, WaveType.Triangle, 0.12f));
        // The Goliath's slab: stone grinding out of the floor, then a held breath
        Sound(SfxType.WarnHeave, 1, 0.50f, -16f, [Hiss(420f, 900f, 1f, 4f, 1.4f, 22f, attack: 0.04f), Tone(98f, 165f, 0.9f, 3f, WaveType.Triangle), .. Ring(262f, 0.4f, 7f, 0.05f, 1f, 1.52f)]);
        // The Grave Guard: iron dragged up from the ground, then the flat of a spade
        Sound(SfxType.GuardWarn, 1, 0.42f, -17.5f, [Hiss(620f, 1250f, 1f, 3f, 2.2f, 34f, attack: 0.10f), .. Ring(196f, 0.6f, 5f, 0.03f, 1f, 1.52f, 2.41f)]);
        Sound(SfxType.GuardBlow, 1, 0.34f, -16.5f, [Tone(112f, 44f, 1f, 13f) with { Drop = 18f, Drive = 1.4f }, Hiss(760f, 300f, 0.7f, 20f), .. Ring(311f, 0.35f, 13f, 0f, 1f, 1.83f, 2.76f)]);
        Sound(SfxType.EnemyDash, 1, 0.22f, -21f, Hiss(860f, 460f, 1f, 10f), Tone(125f, 80f, 0.5f, 12f));
        Sound(SfxType.ChargerCrash, 1, 0.26f, -17.5f, Tone(120f, 44f, 1f, 14f) with { Drop = 20f, Drive = 1.5f }, Hiss(900f, 330f, 0.7f, 18f));
        Sound(SfxType.BossRush, 1, 0.26f, -17f, Hiss(700f, 330f, 1f, 8f, 0.8f), Tone(100f, 56f, 0.7f, 9f));
        Sound(SfxType.BossImpact, 1, 0.48f, -13.5f, Tone(98f, 44f, 1f, 7f) with { Drop = 12f, Drive = 1.4f }, Hiss(420f, 130f, 0.6f, 11f), Hiss(1200f, 700f, 0.4f, 40f));
        Sound(SfxType.BossBurst, 1, 0.32f, -17f, Hiss(1000f, 330f, 1f, 11f), Tone(130f, 52f, 0.7f, 12f));
        // The Goliath: a heavy swing that ends in stone; a short, dull burst of fire
        Sound(SfxType.StoneSwing, 1, 0.34f, -15f, Hiss(520f, 260f, 0.7f, 14f, 0.8f, attack: 0.02f), Tone(128f, 46f, 1f, 13f, delay: 0.035f) with { Drop = 18f, Drive = 1.6f }, Hiss(980f, 420f, 0.7f, 24f, 1.2f, delay: 0.035f) with { Crackle = 110f });
        Sound(SfxType.CinderBlast, 3, 0.22f, -19f, Hiss(620f, 210f, 1f, 17f, 0.8f), Tone(112f, 48f, 0.7f, 18f) with { Drop = 20f }, Hiss(1700f, 1100f, 0.3f, 26f) with { Crackle = 120f });
        // The Weaver: a low plucked string; three thin, dry stings
        Sound(SfxType.SilkSnap, 1, 0.55f, -16f, [Hiss(1500f, 900f, 0.5f, 90f), .. Ring(92.5f, 1f, 6f, 0f, 1f, 2.0f, 3.01f, 4.03f, 5.06f)]);
        Sound(SfxType.NeedleSting, 1, 0.16f, -25f, Hiss(1900f, 1500f, 1f, 75f, 3f), Hiss(1780f, 1400f, 0.9f, 75f, 3f, delay: 0.032f), Hiss(1660f, 1300f, 0.8f, 75f, 3f, delay: 0.064f));
        // The Sovereign: a blade much larger than the hero's; stone cracks and metal rings on; one large wing beat
        Sound(SfxType.GreatBlade, 1, 0.36f, -16f, [Hiss(760f, 250f, 1f, 11f, 1f, attack: 0.012f), Tone(105f, 52f, 0.7f, 12f), .. Ring(236f, 0.35f, 11f, 0.02f, 1f, 2.76f)]);
        Sound(SfxType.WallCrash, 1, 0.70f, -16f, [Tone(118f, 42f, 1f, 11f) with { Drop = 16f, Drive = 1.6f }, Hiss(900f, 320f, 0.9f, 13f) with { Crackle = 90f }, .. Ring(139f, 0.55f, 7f, 0.02f, 1f, 1.52f, 2.76f)]);
        Sound(SfxType.WingBeat, 1, 0.42f, -17f, Hiss(480f, 170f, 1f, 9f, 0.9f, attack: 0.05f), Tone(84f, 42f, 0.8f, 9f));
        // Bullet patterns: soft, one each
        Sound(SfxType.BurstFan, 3, 0.12f, -27f, Hiss(880f, 480f, 1f, 30f, 1.4f), Tone(210f, 130f, 0.5f, 32f));
        Sound(SfxType.BurstRing, 3, 0.24f, -27f, Tone(196f, 118f, 1f, 14f, WaveType.Triangle), Hiss(520f, 300f, 0.6f, 15f, 1.2f, attack: 0.015f));
        Sound(SfxType.BurstSpiral, 3, 0.07f, -29f, Tone(330f, 240f, 1f, 48f, WaveType.Triangle), Hiss(1200f, 800f, 0.4f, 60f, 2f));
        Sound(SfxType.BossCrack, 4, 0.20f, -18f, Hiss(1500f, 520f, 1f, 22f) with { Crackle = 170f }, Tone(140f, 58f, 0.7f, 22f) with { Drop = 24f });

        // ── Rooms and the run ──
        Sound(SfxType.DoorClose, 1, 0.24f, -20f, Tone(115f, 56f, 1f, 18f) with { Drop = 22f }, Hiss(560f, 260f, 0.6f, 20f), Hiss(1500f, 1000f, 0.35f, 60f, 2f, delay: 0.07f));
        Sound(SfxType.DoorOpen, 1, 0.26f, -23f, Hiss(520f, 420f, 1f, 7f, 1.2f) with { Crackle = 70f }, Tone(92f, 78f, 0.5f, 9f));
        Sound(SfxType.NextFloor, 1, 0.75f, -17f, Tone(330f, 110f, 0.8f, 3.5f), Hiss(900f, 240f, 0.8f, 4f, 1.4f, attack: 0.05f), Tone(74f, 44f, 0.9f, 8f, delay: 0.40f));
        // One low bell in the key of the music, after it has sunk (MusicDirector)
        Sound(SfxType.Defeat, 1, 2.60f, -15.5f, [Tone(73.4f, 73f, 0.9f, 1.3f), .. Ring(146.8f, 1f, 1.5f, 0f, 1f, 1.19f, 1.5f, 2.0f, 2.74f), Hiss(420f, 260f, 0.25f, 30f)]);
        Sound(SfxType.RoomSwell, 1, 0.34f, -22f, Hiss(520f, 480f, 1f, 3f, 1.4f, attack: 0.24f), new Layer(WaveType.Sine, 146.8f, 146.8f, 0.8f, 3f, Attack: 0.24f));
        Sound(SfxType.Heartbeat, 1, 0.42f, -21f, Tone(62f, 46f, 1f, 20f) with { Drop = 25f }, Tone(56f, 42f, 0.75f, 22f, delay: 0.19f) with { Drop = 25f });

        // ── Pickups ──
        Sound(SfxType.HeartPickup, 1, 0.34f, -20f, new Layer(WaveType.Sine, 293.7f, 293.7f, 1f, 7f, Attack: 0.05f), new Layer(WaveType.Triangle, 440f, 440f, 0.5f, 9f, Attack: 0.07f));
        Sound(SfxType.BombPickup, 1, 0.15f, -20f, Tone(150f, 84f, 1f, 24f) with { Drop = 26f }, Hiss(620f, 420f, 0.45f, 50f));
        Sound(SfxType.KeyPickup, 1, 0.16f, -23f, [Hiss(1900f, 1700f, 0.8f, 80f, 3f), Hiss(1500f, 1350f, 0.8f, 70f, 3f, delay: 0.05f), .. Ring(620f, 0.6f, 26f, 0.05f, 1f, 1.83f, 2.61f)]);
    }

    private readonly HitCrowd _crowd = new();
    private int _bodyVoice = -1;

    /// <summary>A hit on an enemy: click and body by weight, the enemy's material, and its fall. Dull: it stands its ground.</summary>
    public void PlayHit(HitWeight weight, HitMaterial material, bool killed, bool dull = false)
    {
        var heard = _crowd.Hit((long)Time.GetTicksMsec(), weight, material, killed);
        if (heard.Body)
        {
            var type = weight switch
            {
                HitWeight.Heavy => SfxType.HitHeavy, HitWeight.Medium => SfxType.HitMedium,
                HitWeight.Light => SfxType.HitLight, _ => SfxType.HitTick
            };
            // A stronger hit in the same moment takes the place of the weaker one's body
            if (heard.ReplacesBody && _bodyVoice >= 0 && _voiceType[_bodyVoice] is SfxType.HitLight or SfxType.HitMedium)
            {
                _sfxPool[_bodyVoice].Stop();
                _voices.Release(_bodyVoice);
            }
            int voice = PlayVoice(type, 0.03f, 0f, dull ? 0.78f : 1f);
            if (weight != HitWeight.Tick) _bodyVoice = voice;
        }
        if (heard.Material)
            PlayVoice(SfxType.MatFlesh + (int)material, 0.03f, weight == HitWeight.Heavy ? 2.5f : weight == HitWeight.Medium ? 0.8f : 0f);
        if (heard.Kill)
            PlayVoice(material switch
            {
                HitMaterial.Slime => SfxType.KillWet,
                HitMaterial.Flesh => SfxType.KillHeavy,
                _ => SfxType.KillBrittle
            }, 0.03f, 0f);
    }
}
