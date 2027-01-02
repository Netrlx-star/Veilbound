using Godot;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Veilbound.Systems;

/// <summary>What the music answers to. From Falling on, the run is over.</summary>
public enum Mood { Menu, Walk, Shop, Fight, LastFoe, Boss, BossShift, Falling, Silence, After, Victory }

/// <summary>
/// Conducts the music: looks at the game every frame, decides which of the five parts are heard, and lets each part change
/// between the two pieces from time to time. One player per part and piece, all started in the same frame, so they stay in
/// step; only their volumes move. Works in real time and also while the game is paused. Its choices come from a generator of its own.
/// </summary>
public partial class MusicDirector : Node
{
    private const int Parts = MusicMaker.Parts, Pieces = MusicMaker.Pieces;
    private const float FadeIn = 0.4f, FadeOut = 2.5f, Cut = 0.15f, Change = 1.5f, Hold = 0.6f, FallTime = 0.7f, SilentFor = 3f;
    private const float Clear = 20000f, Dull = 700f;
    private const float Loud = 0.8f;   // 2 dB below the sample the user heard: room for the warnings
    private const int ManyFoes = 3;

    /// <summary>The player of the old drone, which sounds until the parts are ready.</summary>
    public AudioStreamPlayer Drone { get; set; }

    private readonly RandomNumberGenerator _dice = new();
    private readonly AudioStreamPlayer[] _players = new AudioStreamPlayer[Parts * Pieces];
    private readonly AudioStreamPlayer[] _places = new AudioStreamPlayer[MusicMaker.Places];
    private readonly float[] _gain = new float[Parts], _blend = new float[Parts], _placeGain = new float[MusicMaker.Places];
    private readonly int[] _piece = new int[Parts];
    private float _droneGain = 1f, _droneVolume;

    private readonly ConcurrentQueue<(int index, byte[] pcm)> _made = new();
    private Thread _maker;
    private volatile bool _stop;
    private int _missing = Parts * Pieces;
    private bool _playing;

    private double _now, _pendingSince = -1, _lastChange, _quietSince, _fallAt = -1, _endedAt = -1, _duckUntil = -1;
    private Mood _mood = Mood.Menu;
    private bool _between = true, _dead, _over, _won, _bellRung, _newRoom, _drumsCut;
    private int _lastPart = -1, _bar, _foesAtStart;
    private float _dull, _duck;
    private readonly HashSet<(int floor, int x, int y)> _seen = new();
    private ulong _ticks;

    private static readonly bool Headless = DisplayServer.GetName() == "headless";

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        _dice.Randomize();
        for (int i = 0; i < _players.Length; i++) AddChild(_players[i] = new AudioStreamPlayer { Name = $"Part{i % Parts}_{i / Parts}", Bus = SoundMix.Score, VolumeDb = -80f });
        for (int i = 0; i < _places.Length; i++) AddChild(_places[i] = new AudioStreamPlayer { Name = $"Place{i}", Bus = SoundMix.Bed, VolumeDb = -80f });
        if (Drone != null) _droneVolume = Drone.VolumeDb;
        GameEvents.RunStarted += OnRunStarted;
        GameEvents.RoomEntered += OnRoomEntered;
        GameEvents.PlayerDamaged += OnPlayerDamaged;
        GameEvents.RunEnded += OnRunEnded;
        GameEvents.DuelEnded += OnDuelEnded;
        _ticks = Time.GetTicksUsec();
        if (!Headless) StartMaking();   // 58 test suites would each calculate the music while they measure time
    }

    public override void _ExitTree()
    {
        GameEvents.RunStarted -= OnRunStarted;
        GameEvents.RoomEntered -= OnRoomEntered;
        GameEvents.PlayerDamaged -= OnPlayerDamaged;
        GameEvents.RunEnded -= OnRunEnded;
        GameEvents.DuelEnded -= OnDuelEnded;
        _stop = true;
        _maker?.Join(1000);
        foreach (var p in _players.Concat(_places))
        {
            p.Stop();
            var stream = p.Stream;
            p.Stream = null;
            stream?.Dispose();
        }
    }

    // ── Making the loops ──

    private void StartMaking()
    {
        if (_maker != null) return;
        _maker = new Thread(() =>
        {
            for (int i = 0; i < Parts * Pieces + MusicMaker.Places && !_stop; i++)
            {
                var pcm = i < Parts * Pieces ? MusicMaker.Part(i % Parts, i / Parts, () => _stop) : MusicMaker.Place(i - Parts * Pieces, () => _stop);
                if (pcm != null) _made.Enqueue((i, pcm));
            }
        }) { IsBackground = true, Priority = ThreadPriority.Lowest, Name = "Music" };
        _maker.Start();
    }

    private void TakeFinished()
    {
        if (!_made.TryDequeue(out var loop)) return;   // one a frame
        bool stereo = loop.index < _players.Length;
        var wav = new AudioStreamWav
        {
            Data = loop.pcm, Format = AudioStreamWav.FormatEnum.Format16Bits, MixRate = MusicMaker.Rate, Stereo = stereo,
            LoopMode = AudioStreamWav.LoopModeEnum.Forward, LoopBegin = 0, LoopEnd = loop.pcm.Length / (stereo ? 4 : 2)
        };
        if (stereo)
        {
            _players[loop.index].Stream = wav;
            _missing--;
            if (_debugLoops != null) _debugLoops[loop.index] = loop.pcm;
        }
        else _places[loop.index - _players.Length].Stream = wav;
    }

    /// <summary>All parts from bar 1, in one frame: that keeps them in step (measured, see the plan of phase 5).</summary>
    private void StartAll()
    {
        Array.Clear(_gain);
        foreach (var p in _players) { p.PitchScale = 1f; p.VolumeDb = -80f; }
        AudioServer.Lock();   // no mix between the first and the last
        try { foreach (var p in _players) p.Play(); }
        finally { AudioServer.Unlock(); }
        _playing = true;
    }

    private void StopAll()
    {
        foreach (var p in _players) p.Stop();
        Array.Clear(_gain);
        _playing = false;
    }

    // ── What the game says ──

    private void OnRunStarted(CharacterDef hero, DifficultyMode mode, bool continued)
    {
        Living();
        _between = true;   // the old scene is still there until the first room of the new one
        _seen.Clear();
    }

    private void OnRoomEntered(int x, int y, int type)
    {
        Living();   // whoever enters a room is alive: a death or an end that came while the old scene faded out is over
        _between = false;
        _quietSince = _now;
        _foesAtStart = RoomManager.Instance?.CurrentRoom?.EnemiesRemaining ?? 0;
        _newRoom |= _seen.Add((GameManager.Instance?.CurrentFloor ?? 0, x, y));
    }

    private void OnPlayerDamaged(int lost, bool died)
    {
        if (!died || _dead || _between) return;
        _dead = true;
        _fallAt = _now;
    }

    private void OnRunEnded(bool victory, int floor)
    {
        if (_over || _between) return;
        _over = true;
        _won = victory && !_dead;
        _endedAt = _now;
        if (_won) Duck(2.0f);
        else if (!_dead) _fallAt = _now;
    }

    private void OnDuelEnded(bool won) => OnRunEnded(won, 0);

    private void Living()
    {
        _dead = _over = _won = _bellRung = false;
        _fallAt = _endedAt = -1;
    }

    /// <summary>Lowers the music by 6 dB for a fanfare.</summary>
    public void Duck(float seconds) => _duckUntil = Math.Max(_duckUntil, _now + seconds);

    private static Room CurrentRoom()
    {
        var rooms = RoomManager.Instance;
        return rooms != null && IsInstanceValid(rooms) && rooms.CurrentRoom is { } room && IsInstanceValid(room) ? room : null;
    }

    private Mood Look()
    {
        var room = CurrentRoom();
        if (room == null && (_over || _dead)) { Living(); _between = true; }   // back in the menu
        if (_won) return Mood.Victory;
        if (_over || _dead)
            return _now - _fallAt < FallTime ? Mood.Falling : _over && _now - _endedAt >= SilentFor ? Mood.After : Mood.Silence;
        if (room == null || _between || GameManager.Instance?.IsRunActive != true) return Mood.Menu;
        if (Bosses.BossFinale.Playing) return Mood.Silence;
        if (room.IsCleared) return room.RoomType == 4 ? Mood.Shop : Mood.Walk;
        if (room.RoomType == 2) return Bosses.SpineBoss.Active is { } boss && IsInstanceValid(boss) && boss.InTransition ? Mood.BossShift : Mood.Boss;
        return _foesAtStart >= ManyFoes && room.EnemiesRemaining <= 1 ? Mood.LastFoe : Mood.Fight;
    }

    /// <summary>How loud each part is: strings, harp, pulse, drums, heavy strokes.</summary>
    private static float[] Wanted(Mood mood) => mood switch
    {
        Mood.Menu or Mood.Walk or Mood.Victory => [1f, 1f, 0f, 0f, 0f],
        Mood.Shop => [0.45f, 1.25f, 0f, 0f, 0f],
        Mood.Fight => [0.9f, 0f, 1f, 1f, 0f],
        Mood.LastFoe => [0.9f, 0f, 1f, 0f, 0f],
        Mood.Boss => [0.8f, 0f, 1f, 1f, 1f],
        Mood.BossShift => [0.8f, 0f, 0f, 0f, 0f],
        Mood.After => [1f, 0f, 0f, 0f, 0f],
        _ => [0f, 0f, 0f, 0f, 0f],
    };

    private static bool Quiet(Mood m) => m is Mood.Menu or Mood.Walk or Mood.Shop;
    private static bool Fighting(Mood m) => m is Mood.Fight or Mood.LastFoe;

    // ── Every frame ──

    public override void _Process(double delta)
    {
        ulong ticks = Time.GetTicksUsec();   // real time: slow motion must not stretch the music
        float seconds = Mathf.Min(0.1f, (ticks - _ticks) / 1e6f);
        _ticks = ticks;
        if (!_debugHeld) Step(seconds);
    }

    private void Step(float seconds)
    {
        _now += seconds;
        TakeFinished();
        var before = _mood;
        var next = Look();
        ChangeForNewRoom(next);
        Follow(next);
        if (before == Mood.Falling && _mood is not (Mood.Falling or Mood.Silence) && _playing) StopAll();   // a new run: from bar 1, not back up
        ChangeWithTime();

        if (_mood == Mood.Silence && _playing) StopAll();
        if (_mood is not (Mood.Falling or Mood.Silence) && !_playing && _missing == 0) StartAll();
        if (_dead && !_bellRung && _now - _fallAt >= FallTime)
        {
            _bellRung = true;
            AudioManager.Instance?.PlaySfx(SfxType.Defeat, 0f);
        }
        MoveParts(seconds);
        MovePlaces(seconds);
        MoveBus(seconds);
    }

    /// <summary>The mood follows the game at once, except into a quiet room: a step through the shop must not make the music pump.</summary>
    private void Follow(Mood next)
    {
        if (next == _mood) { _pendingSince = -1; _drumsCut = false; return; }
        if (next is Mood.Walk or Mood.Shop && _mood is Mood.Walk or Mood.Shop or Mood.Fight or Mood.LastFoe or Mood.Boss or Mood.BossShift)
        {
            if (_pendingSince < 0) { _pendingSince = _now; _drumsCut = Fighting(_mood); }   // the room is won: the drums stop now
            if (_now - _pendingSince < Hold) return;
        }
        _pendingSince = -1;
        if (!Quiet(_mood) || !Quiet(next)) _quietSince = _now;
        _mood = next;
    }

    private void ChangeForNewRoom(Mood next)
    {
        if (!_newRoom) return;
        _newRoom = false;
        float[] before = Wanted(_mood), after = Wanted(next);
        ChangeOne(Enumerable.Range(0, Parts).Where(p => before[p] > 0f && after[p] > 0f));
    }

    private void ChangeWithTime()
    {
        int bar = (int)((_playing && !_debugHeld ? _players[0].GetPlaybackPosition() : _now) / MusicMaker.Bar);
        bool newBar = bar != _bar;
        _bar = bar;
        if (!newBar || _now - _lastChange < 2f * MusicMaker.Round || _mood >= Mood.Falling) return;
        ChangeOne(Enumerable.Range(0, Parts).Where(p => _gain[p] > 0f && Wanted(_mood)[p] > 0f));
    }

    /// <summary>One of these parts goes over to the other piece, never the same twice in a row.</summary>
    private void ChangeOne(IEnumerable<int> parts)
    {
        var open = parts.Where(p => p != _lastPart).ToArray();
        if (open.Length == 0) return;
        _lastChange = _now;
        _lastPart = open[_dice.RandiRange(0, open.Length - 1)];
        _piece[_lastPart] = 1 - _piece[_lastPart];
    }

    private bool HarpRests => Quiet(_mood) && (_now - _quietSince) % (4f * MusicMaker.Round) >= 3f * MusicMaker.Round;

    private void MoveParts(float seconds)
    {
        var wanted = Wanted(_mood);
        if (_drumsCut) wanted[MusicMaker.Drums] = 0f;
        if (HarpRests) wanted[MusicMaker.Harp] = 0f;
        float fall = _mood == Mood.Falling ? Mathf.Clamp((float)(_now - _fallAt) / FallTime, 0f, 1f) : 0f;
        if (_mood == Mood.Falling) _gain.CopyTo(wanted, 0);   // they sink together

        for (int p = 0; p < Parts; p++)
        {
            if (_gain[p] <= 0f && wanted[p] > 0f) _blend[p] = _piece[p] = _dice.RandiRange(0, 1);   // a part that was silent picks anew
            bool cut = _mood == Mood.BossShift || (_drumsCut && p == MusicMaker.Drums);
            float time = wanted[p] > _gain[p] ? (_mood == Mood.After ? 2f : FadeIn) : cut ? Cut : FadeOut;
            _gain[p] = Mathf.MoveToward(_gain[p], wanted[p], seconds / time);
            _blend[p] = Mathf.MoveToward(_blend[p], _piece[p], seconds / Change);
            if (!_playing) continue;
            float loud = Loud * _gain[p] * (1f - fall);
            Set(_players[p], loud * Mathf.Cos(_blend[p] * Mathf.Pi / 2f), 1f - 0.45f * fall);
            Set(_players[p + Parts], loud * Mathf.Sin(_blend[p] * Mathf.Pi / 2f), 1f - 0.45f * fall);
        }

        if (Drone == null || !Drone.Playing) return;
        bool silent = _mood is Mood.Falling or Mood.Silence;
        _droneGain = Mathf.MoveToward(_droneGain, silent || _playing ? 0f : 1f, seconds / (silent ? FallTime : Change));
        SetVolume(Drone, _droneVolume + Db(_droneGain));
        if (_playing && _droneGain <= 0f) Drone.Stop();
    }

    private void MovePlaces(float seconds)
    {
        int here = _mood is Mood.Walk or Mood.Shop or Mood.Fight or Mood.LastFoe && CurrentRoom() is { } room ? (int)room.Theme : -1;
        for (int i = 0; i < _places.Length; i++)
        {
            _placeGain[i] = Mathf.MoveToward(_placeGain[i], i == here ? 1f : 0f, seconds);
            var p = _places[i];
            if (p.Stream == null) continue;
            if (_placeGain[i] > 0f && !p.Playing) p.Play();
            Set(p, _placeGain[i], 1f);
            if (_placeGain[i] <= 0f && p.Playing) p.Stop();
        }
    }

    /// <summary>Dulls the music while the game is paused or the hero is nearly dead, and lowers it under a fanfare.</summary>
    private void MoveBus(float seconds)
    {
        bool run = _mood is not Mood.Menu and < Mood.Falling;
        bool dull = run && (GetTree().Paused || UI.HudSkin.InDanger(Player.PlayerController.Instance));
        int bus = AudioServer.GetBusIndex(Names.ScoreBus);
        float before = _dull;
        if (_mood != Mood.Falling) _dull = Mathf.MoveToward(_dull, dull ? 1f : 0f, seconds / 0.4f);   // it sinks as dull as it was
        if (_dull != before && AudioServer.GetBusEffect(bus, 0) is AudioEffectFilter filter)
        {
            filter.CutoffHz = Clear * Mathf.Pow(Dull / Clear, _dull);
            AudioServer.SetBusEffectEnabled(bus, 0, _dull > 0f);
        }
        float duck = Mathf.MoveToward(_duck, _now < _duckUntil ? 1f : 0f, seconds / (_now < _duckUntil ? 0.12f : 0.5f));
        if (duck != _duck) AudioServer.SetBusVolumeDb(bus, -6f * (_duck = duck));
    }

    private static float Db(float gain) => gain <= 0.0001f ? -80f : Mathf.LinearToDb(gain);

    private static void Set(AudioStreamPlayer player, float gain, float pitch)
    {
        SetVolume(player, Db(gain));
        if (player.PitchScale != pitch) player.PitchScale = pitch;
    }

    /// <summary>
    /// The only way to change the volume of a sound that plays. Godot 4.7 gives it a new volume record and deletes the old one at
    /// the end of the next frame, without asking whether the sound thread is still copying it: on a busy PC that crashed the game.
    /// Under the lock that thread is never inside. A new Bus for a sound that plays, or a 2D sound player, would need the same.
    /// Godot issue 124217, still open in 4.8; see docs/sound-crash.md.
    /// </summary>
    private static void SetVolume(AudioStreamPlayer player, float db)
    {
        if (player.VolumeDb == db) return;
        AudioServer.Lock();
        try { player.VolumeDb = db; }
        finally { AudioServer.Unlock(); }
    }

    // ── For the tests ──

    private bool _debugHeld;

    /// <summary>Calculates the loops also without a window.</summary>
    public void DebugMake() { _debugLoops = new byte[Parts * Pieces][]; StartMaking(); }
    private byte[][] _debugLoops;
    public bool DebugReady() => _missing == 0 && _made.IsEmpty && _maker?.IsAlive == false;
    public void DebugSeed(long seed) => _dice.Seed = (ulong)seed;
    /// <summary>Stops the clock; <see cref="DebugStep"/> moves it on.</summary>
    public void DebugHold(bool held) => _debugHeld = held;
    public void DebugStep(float seconds) { for (float t = 0f; t < seconds - 0.0001f; t += 1f / 60f) Step(1f / 60f); }
    /// <summary>Holds the lock of the sound thread from another thread, as long as if it were mixing.</summary>
    public void DebugMix(int ms)
    {
        using var mixing = new ManualResetEventSlim();
        new Thread(() => { AudioServer.Lock(); mixing.Set(); Thread.Sleep(ms); AudioServer.Unlock(); }) { IsBackground = true }.Start();
        mixing.Wait();
    }
    public string DebugMood() => _mood.ToString();
    public float[] DebugGains() => (float[])_gain.Clone();
    public int[] DebugPieces() => (int[])_piece.Clone();
    public float DebugDull() => _dull;
    public float DebugDuck() => _duck;
    public float[] DebugPlaces() => (float[])_placeGain.Clone();
    public bool DebugPlaying() => _playing;
    public float DebugRound() => MusicMaker.Round;
    /// <summary>
    /// How far each warning stands out from the boss music, in dB: in the octave where it stands out most, against the loudest
    /// 50 ms of any mixture in that octave. Default sliders, and the music steps back 6 dB for a warning.
    /// </summary>
    public Godot.Collections.Dictionary DebugWarningsOverBossMusic()
    {
        float[] octaves = [62.5f, 125f, 250f, 500f, 1000f, 2000f, 4000f];
        var bed = BossMusicBed(octaves);
        var over = new Godot.Collections.Dictionary();
        foreach (var type in Enum.GetValues<SfxType>().Where(t => SoundMix.Of(t).Priority == SoundMix.Cue))
        {
            var cue = AudioManager.Instance.DebugSamples(type);
            float best = octaves.Select((hz, o) => SoundSynth.LoudestRms(SoundSynth.Octave(cue, hz, SoundSynth.SampleRate)) * 0.8f / (bed[o] * 0.7f)).Max();
            over[type.ToString()] = Mathf.LinearToDb(best) + 6f;
        }
        return over;
    }

    /// <summary>The same for the warnings of attacks against the music and one blow of a boss together: the worst of them for each blow.</summary>
    public Godot.Collections.Dictionary DebugWarningsOverBlows(string[] blows)
    {
        float[] octaves = [62.5f, 125f, 250f, 500f, 1000f, 2000f, 4000f];
        var bed = BossMusicBed(octaves);
        float[] Loudness(SfxType t) { var s = AudioManager.Instance.DebugSamples(t); return octaves.Select(hz => 0.8f * SoundSynth.LoudestRms(SoundSynth.Octave(s, hz, SoundSynth.SampleRate))).ToArray(); }
        var cues = Enum.GetValues<SfxType>().Where(t => t is >= SfxType.WarnBlade and <= SfxType.GoldCue).Select(Loudness).ToArray();
        var worst = new Godot.Collections.Dictionary();
        foreach (var name in blows)
        {
            var blow = Loudness(Enum.Parse<SfxType>(name));
            // Under a cue the music steps back 6 dB, the bosses 4 dB
            worst[name] = cues.Min(cue => Mathf.LinearToDb(octaves.Select((_, o) => cue[o] / Mathf.Sqrt(Mathf.Pow(bed[o] * 0.35f, 2f) + Mathf.Pow(blow[o] * 0.63f, 2f))).Max()));
        }
        return worst;
    }

    /// <summary>The loudest 50 ms of any mixture of the boss music, per octave.</summary>
    private float[] BossMusicBed(float[] octaves)
    {
        var bed = new float[octaves.Length];
        var gains = Wanted(Mood.Boss);
        Parallel.For(0, 32, choice =>
        {
            if ((choice >> MusicMaker.Harp & 1) != 0) return;   // not heard under a boss
            var mix = new float[(int)(MusicMaker.Round * MusicMaker.Rate)];
            for (int p = 0; p < Parts; p++)
            {
                if (gains[p] <= 0f) continue;
                var pcm = _debugLoops[p + Parts * (choice >> p & 1)];
                for (int i = 0; i < mix.Length; i++) mix[i] += Loud * gains[p] * (BitConverter.ToInt16(pcm, i * 4) + BitConverter.ToInt16(pcm, i * 4 + 2)) / 65536f;
            }
            for (int o = 0; o < octaves.Length; o++)
            {
                float loudest = SoundSynth.LoudestRms(SoundSynth.Octave(mix, octaves[o], MusicMaker.Rate), MusicMaker.Rate);
                lock (bed) bed[o] = Math.Max(bed[o], loudest);
            }
        });
        return bed;
    }

    /// <summary>Position of every part at one moment: locked, or the sound thread moves on between two of them.</summary>
    public float[] DebugPositions()
    {
        AudioServer.Lock();
        try { return _players.Select(p => p.GetPlaybackPosition()).ToArray(); }
        finally { AudioServer.Unlock(); }
    }
    /// <summary>A loop's 16-bit data: 0 to 9 the parts (stereo, slow then driven), from 10 on the places (one channel).</summary>
    public byte[] DebugLoop(int index) => ((AudioStreamWav)(index < _players.Length ? _players[index] : _places[index - _players.Length]).Stream)?.Data;
}
