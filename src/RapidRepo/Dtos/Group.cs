namespace RapidRepo.Dtos;

/// <summary>
/// One group of a grouped aggregate such as <c>CountBy</c> or <c>SumBy</c>: the key the entities share, and the
/// aggregate of the group.
/// </summary>
/// <typeparam name="TKey">The type of the group key.</typeparam>
/// <typeparam name="TValue">The type of the aggregate.</typeparam>
/// <param name="Key">The key the entities of the group share. Entities whose key is <see langword="null"/> form one group.</param>
/// <param name="Value">The aggregate of the group, such as its count or sum.</param>
public readonly record struct Group<TKey, TValue>(TKey Key, TValue Value);
