using System;
using Godot;

namespace Veilbound;

public static class Later
{
    /// <summary>
    /// Does something after a while, also in a paused game. The only way to give a timer something to do: its connection ends
    /// when it fires. With "Timeout +=" the connection stays, and if the handler belongs to a node, .NET's clean-up takes it out
    /// of that node's list later, from its own thread and without a lock, perhaps while the game uses the list: a crash.
    /// </summary>
    public static void After(this SceneTree tree, double seconds, Action then, bool realTime = false) =>
        tree.CreateTimer(seconds, processAlways: true, processInPhysics: false, ignoreTimeScale: realTime)
            .Connect(SceneTreeTimer.SignalName.Timeout, Callable.From(then), (uint)GodotObject.ConnectFlags.OneShot);
}
