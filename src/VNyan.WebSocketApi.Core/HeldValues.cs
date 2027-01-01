namespace VNyan.WebSocketApi;

/// <summary>Values the applications hold, and who holds them. The one who held something last has it.</summary>
/// <typeparam name="TKey">What is held.</typeparam>
/// <typeparam name="TValue">How it is held.</typeparam>
internal sealed class HeldValues<TKey, TValue>(IEqualityComparer<TKey>? comparer = null)
    where TKey : notnull
{
    private readonly Dictionary<TKey, (object Owner, TValue Value)> _held = new(comparer);

    /// <summary>Gets how many are held.</summary>
    public int Count => _held.Count;

    /// <summary>Gets what is held, and how.</summary>
    public IEnumerable<(TKey Key, TValue Value)> All =>
        _held.Select(static held => (held.Key, held.Value.Value));

    /// <summary>Tells how something is held.</summary>
    /// <param name="key">What may be held.</param>
    /// <param name="value">How it is held.</param>
    /// <returns>Whether it is.</returns>
    public bool TryGet(TKey key, out TValue value)
    {
        bool isHeld = _held.TryGetValue(key, out (object Owner, TValue Value) held);
        value = held.Value;
        return isHeld;
    }

    public void Hold(object owner, TKey key, TValue value) => _held[key] = (owner, value);

    /// <summary>Gives something back, whoever holds it.</summary>
    public void Release(TKey key) => _held.Remove(key);

    /// <summary>Gives back what one of the applications holds.</summary>
    public void ReleaseAll(object owner)
    {
        foreach (
            TKey key in _held
                .Where(held => held.Value.Owner == owner)
                .Select(static held => held.Key)
                .ToArray()
        )
        {
            _ = _held.Remove(key);
        }
    }

    public void Clear() => _held.Clear();
}
