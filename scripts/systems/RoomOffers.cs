using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Veilbound.Systems;

/// <summary>
/// The items on the pedestals of one floor: what waits in which room, where it stands and what was taken. A treasure room has two, and taking
/// one ends the offer. RoomManager draws and shows them.
/// </summary>
public sealed class RoomOffers
{
    private readonly Dictionary<Vector2I, string> _items = new();
    private readonly Dictionary<Vector2I, string> _second = new();
    private readonly Dictionary<Vector2I, Vector2> _places = new();
    private readonly HashSet<Vector2I> _taken = new();
    private readonly HashSet<Vector2I> _shown = new();   // on this visit

    /// <summary>The item of a room, "" if none was drawn.</summary>
    public string this[Vector2I cell]
    {
        get => _items.TryGetValue(cell, out var id) ? id : "";
        set => _items[cell] = value;
    }

    /// <summary>The other item of a room to choose from, "" if it has only one.</summary>
    public string Second(Vector2I cell) => _second.TryGetValue(cell, out var id) ? id : "";
    /// <summary>Slot 0 is a room's own item, slot 1 the other one.</summary>
    public void Put(Vector2I cell, int slot, string id) => (slot == 0 ? _items : _second)[cell] = id;

    public bool Has(Vector2I cell) => _items.ContainsKey(cell);
    public void Take(Vector2I cell) => _taken.Add(cell);
    public bool IsTaken(Vector2I cell) => _taken.Contains(cell);

    public Vector2? PlaceOf(Vector2I cell) => _places.TryGetValue(cell, out var at) ? at : null;
    public void SetPlace(Vector2I cell, Vector2 at) => _places[cell] = at;

    public void NewVisit() => _shown.Clear();
    /// <summary>True once a visit, and never after the item was taken: its pedestal may be set up now.</summary>
    public bool Show(Vector2I cell) => !_taken.Contains(cell) && _shown.Add(cell);

    public void Write(SavedRunData data)
    {
        foreach (var (cell, id) in _items) data.RoomItems[$"{cell.X},{cell.Y}"] = id;
        foreach (var (cell, id) in _second) data.SecondRoomItems[$"{cell.X},{cell.Y}"] = id;
        foreach (var p in _taken) data.TakenItemRooms.Add(new[] { p.X, p.Y });
    }

    public void Read(SavedRunData data)
    {
        _items.Clear();
        _second.Clear();
        _taken.Clear();
        foreach (var (key, id) in data.RoomItems ?? new())
            if (RoomManager.TryParseCell(key, out var cell)) _items[cell] = id;
        foreach (var (key, id) in data.SecondRoomItems ?? new())
            if (RoomManager.TryParseCell(key, out var cell)) _second[cell] = id;
        foreach (var t in data.TakenItemRooms ?? new())
            if (t.Length >= 2) _taken.Add(new Vector2I(t[0], t[1]));
    }

    /// <summary>All items in the order of the map, each written by the caller (debug/test helper).</summary>
    public string Text(Func<Vector2I, string, string> each) =>
        string.Join(";", _items.OrderBy(i => i.Key.Y).ThenBy(i => i.Key.X).Select(i => each(i.Key, i.Value)));
}
