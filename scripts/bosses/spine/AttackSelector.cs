using System;
using System.Collections.Generic;
using Godot;

namespace Veilbound.Bosses.Spine;

/// <summary>
/// Picks a boss's next attack from its phase deck like a shuffle bag: the deck is shuffled with the
/// boss's seeded deck stream, cards are drawn in that order, and the bag is reshuffled when empty.
/// A card that can't be used right now (the player is out of its range) is skipped and stays in
/// the bag, and the card just played is skipped while another usable one exists. Skipping uses no
/// randomness and the shuffles never look at what was played, so the sequence of shuffles for a
/// seed is the same however the player moves.
/// </summary>
public sealed class AttackSelector
{
    private readonly RandomNumberGenerator _rng;
    private readonly List<string> _bag = new();
    private IReadOnlyList<string> _deck = Array.Empty<string>();
    private string _last, _first;
    private int _fallbackIndex;

    /// <summary>Every shuffled bag so far, comma-separated, in order (tests compare these).</summary>
    public List<string> ShuffleLog { get; } = new();

    public AttackSelector(RandomNumberGenerator rng) => _rng = rng;

    /// <summary>
    /// Switches to a new phase deck (the current bag is dropped). With <paramref name="first"/> that card is played before all others: it moves to
    /// the front of the first shuffle, which draws as many numbers as always, and what was played before the change is forgotten, or it would be skipped.
    /// </summary>
    public void SetDeck(IReadOnlyList<string> deck, string first = null)
    {
        _first = first;
        if (first != null) _last = null;
        _deck = deck ?? Array.Empty<string>();
        _bag.Clear();
    }

    /// <summary>
    /// The next attack id, or null if the deck is empty or nothing is usable.
    /// <paramref name="usable"/> says whether an id can be played right now.
    /// </summary>
    public string Next(Func<string, bool> usable)
    {
        if (_deck.Count == 0) return null;
        if (_bag.Count == 0) Refill();

        // First usable card that isn't the one just played
        int lastAt = -1;
        for (int i = 0; i < _bag.Count; i++)
        {
            if (!usable(_bag[i])) continue;
            if (_bag[i] == _last && lastAt < 0) { lastAt = i; continue; }
            return Take(i);
        }
        // Only the card just played is usable in the bag: prefer another usable card of the deck
        // (without taking it from the bag); repeat only when nothing else can be played
        if (lastAt >= 0)
        {
            foreach (var id in _deck)
                if (id != _last && usable(id)) { _last = id; return id; }
            return Take(lastAt);
        }

        // Nothing left in the bag fits: rotate through the deck's usable cards (avoiding a repeat when
        // possible) without taking them out of the bag; no randomness, so the shuffles stay the same
        string fallback = null;
        for (int k = 0; k < _deck.Count; k++)
        {
            string id = _deck[(_fallbackIndex + k) % _deck.Count];
            if (!usable(id)) continue;
            fallback ??= id;
            if (id != _last)
            {
                _fallbackIndex = (_fallbackIndex + k + 1) % _deck.Count;
                _last = id;
                return id;
            }
        }
        if (fallback != null) _last = fallback;
        return fallback;
    }

    private string Take(int i)
    {
        string pick = _bag[i];
        _bag.RemoveAt(i);
        _last = pick;
        return pick;
    }

    private void Refill()
    {
        _bag.AddRange(_deck);
        // Fisher-Yates with a fixed number of draws (deck size - 1) per shuffle
        for (int i = _bag.Count - 1; i > 0; i--)
        {
            int j = (int)(_rng.Randi() % (uint)(i + 1));
            (_bag[i], _bag[j]) = (_bag[j], _bag[i]);
        }
        if (_first != null && _bag.Remove(_first)) _bag.Insert(0, _first);
        _first = null;
        ShuffleLog.Add(string.Join(",", _bag));
    }
}
