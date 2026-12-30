# The rare crash of December 2026

Three programs in which bots played the game ended in the middle of a floor: exit 139, no message. It took about 1,000 minutes of play for one crash.
Cause: a mistake in Godot 4.7.2. The game now avoids it (`MusicDirector.SetVolume`).

## What was known

- 26 December 17:30 and 18:47, 30 December 17:31. The same seeds then ran through.
- Windows' log had the same entry each time: access violation (c0000005) at `Godot_v4.7.2-stable_mono_win64.exe` + `3ECBA6C`. That is the code that copies a name (`StringName`). For 26 December only
  the last four digits can be compared, because Windows had been started again since.
- The entries had no "Stack:" line. .NET writes one for every thread it knows, so the crash was in a thread that belongs to Godot alone. The sound thread is the only one of those that copies names.

## Cause

All of this is in Godot's `servers/audio/audio_server.cpp`.

1. The sound thread mixes in steps of 512 samples. In each step it copies a record for every sound that plays: its volumes and the names of its buses (`_mix_step`).
2. A new volume for a playing sound means a new record. The old one is put aside (`set_playback_bus_volumes_linear`).
3. At the end of the next frame the game's main thread deletes the old record (`_cleanup_lists`). Nothing checks whether the sound thread is still copying it.
4. Normally the copy takes far less than a microsecond. But if Windows takes the processor away from the sound thread in the middle, and a frame or two go by, it goes on with a name that no longer exists.

The game set the volume of its background drone in every frame, even when it had not changed. So there was always an old record to delete.

## Fix

`SetVolume` changes a volume only if it is different, and only under `AudioServer.Lock()`. The sound thread holds that lock while it mixes, so it is never in the middle of a copy
when a record is replaced, and one frame later nobody can still have the old one. The game waits for the end of a mix: 99.9% of the time at most 0.37 ms, the longest wait
was 0.5 ms (measured with the silent sound driver of the tests).

The same mistake would come back with a tween on a volume, a 2D or 3D sound player, or a new bus for a sound that plays. `test_music` watches the first two.

## Proof

| Check | Without the fix | With the fix |
| --- | --- | --- |
| The stress program below and its longer first version: 200 sounds, nothing paused, 20 programs side by side for 50 s | 29 of 32 crashed after 3 to 41 s | 0 of 28 |
| The whole game played by bots, sound mixed about 7 times as often, nothing paused, 6 to 7 minutes | 2 of 24 crashed | 0 of 8 |
| The whole game, sound thread paused for 30 ms in the middle of a copy, up to 70 s | 6 of 10 crashed; 61 records deleted during 6,148 pauses | 0 of 6 crashed; none deleted during 5,258 pauses |

Every crash was at the instruction named above, in the sound thread, and Windows wrote the same entry as in December. In the second row 8 old and 8 new programs filled deleted memory with
garbage, so that reading it is noticed. What is missing: the three crashes of December left no picture of the memory, so only place, thread and log entry can be compared.

It depends on how often the sound is mixed: at the normal rate (44.1 kHz) only 1 of 12 stress programs crashed within 60 s, at 192 kHz none of 20. So a quiet run proves nothing: 24 old games
also ran through for 4 to 7 minutes each.

## Known at Godot

The mistake is Godot issue [124217](https://github.com/godotengine/godot/issues/124217), reported on 6 October 2026 and still open on 30 December; version 4.8 has it too. The report was found only
after the cause, the fix and the proof on this page were done, so the two confirm each other. One comment there describes the same program file (4.7.2, .NET, Windows) crashing at the same
address with the same chain of calls, in a game that also set volumes in every frame.

Other projects take the lock of the sound thread once in every frame and report no crash with it. This game takes it only when a volume changes, so nothing waits while the music stays as it is.
That is enough as long as every change goes through `SetVolume`. A new report isn't needed.

## Check a new version of Godot

The lock can go once issue 124217 is closed and this check passes with the new version. Put these four files into an empty folder outside this project, set the version in
`race.csproj`, build with `dotnet build`, and start about ten programs with `MODE=volume` and ten with `MODE=lock` side by side:

```
<godot console exe> --headless --fixed-fps 60 --path .
```

If some of the first ten end with exit 139 and none of the others, the mistake is still there. Don't add `AudioServer.GetTimeSinceLastMix()`: it takes the same lock, and that hides the crash.

`M.cs`

```csharp
using System;
using System.Linq;
using System.Runtime.InteropServices;
using Godot;

public unsafe partial class M : Node
{
    // Where Godot's Windows build takes its memory from
    [DllImport("msvcrt", CallingConvention = CallingConvention.Cdecl)] private static extern void* malloc(nint size);
    [DllImport("msvcrt", CallingConvention = CallingConvention.Cdecl)] private static extern void free(void* block);

    private readonly bool _lock = System.Environment.GetEnvironmentVariable("MODE") == "lock";
    private readonly void*[] _memory = new void*[1000];
    private AudioStreamPlayer[] _players;
    private long _frames;

    public override void _Ready()
    {
        var silent = new AudioStreamPolyphonic();
        _players = Enumerable.Range(0, 200).Select(_ => new AudioStreamPlayer { Stream = silent }).ToArray();
        foreach (var p in _players) { AddChild(p); p.Play(); }
    }

    public override void _Process(double delta)
    {
        // Fills memory that was given back with garbage. 248 bytes is the size of the record that holds a volume
        for (int i = 0; i < _memory.Length; i++) { _memory[i] = malloc(248); new Span<float>(_memory[i], 62).Fill(1f); }
        foreach (var block in _memory) free(block);

        if (_lock) AudioServer.Lock();
        foreach (var p in _players) p.VolumeDb = -20f - _frames % 2;
        if (_lock) AudioServer.Unlock();
        _frames++;

        if (Time.GetTicksMsec() < 50_000) return;
        GD.Print($"OK, {_frames} frames");
        GetTree().Quit();
    }
}
```

`race.csproj`

```xml
<Project Sdk="Godot.NET.Sdk/4.7.2">
  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
    <EnableDynamicLoading>true</EnableDynamicLoading>
    <AllowUnsafeBlocks>true</AllowUnsafeBlocks>
    <Optimize>true</Optimize>
  </PropertyGroup>
</Project>
```

`project.godot`

```ini
config_version=5

[application]
config/name="race"
run/main_scene="res://m.tscn"
config/features=PackedStringArray("4.7", "C#", "GL Compatibility")

[audio]
driver/mix_rate=1920000

[dotnet]
project/assembly_name="race"

[rendering]
renderer/rendering_method="gl_compatibility"
```

`m.tscn`

```ini
[gd_scene load_steps=2 format=3]
[ext_resource type="Script" path="res://M.cs" id="1"]
[node name="M" type="Node"]
script = ExtResource("1")
```
