namespace GeometricAlgebraFulcrumLib.Utilities.Structures.Combinations;

public static class CombinatorialUtils
{
    /// <summary>
    /// https://stackoverflow.com/questions/1952153/what-is-the-best-way-to-find-all-combinations-of-items-in-an-array
    /// </summary>
    /// <typeparam name="T"></typeparam>
    /// <param name="list"></param>
    /// <param name="length"></param>
    /// <returns></returns>
    public static IEnumerable<IEnumerable<T>> GetPermutationsRepeated<T>(this IReadOnlyList<T> list, int length)
    {
        //Input:  {1,2,3,4}, 2
        //Output: {1,1} {1,2} {1,3} {1,4} {2,1} {2,2} {2,3} {2,4} {3,1} {3,2} {3,3} {3,4} {4,1} {4,2} {4,3} {4,4}

        if (length == 1) return list.Select(t => new[] { t });

        return GetPermutationsRepeated(
            list, 
            length - 1
        ).SelectMany(
            _ => list, 
            (t1, t2) => t1.Concat([t2])
        );
    }

    /// <summary>
    /// https://stackoverflow.com/questions/1952153/what-is-the-best-way-to-find-all-combinations-of-items-in-an-array
    /// </summary>
    /// <typeparam name="T"></typeparam>
    /// <param name="list"></param>
    /// <param name="length"></param>
    /// <returns></returns>
    public static IEnumerable<IEnumerable<T>> GetPermutationsDistinct<T>(this IReadOnlyList<T> list, int length)
    {
        //Input:  {1,2,3,4}, 2
        //Output: {1,2} {1,3} {1,4} {2,1} {2,3} {2,4} {3,1} {3,2} {3,4} {4,1} {4,2} {4,3}

        if (length == 1) return list.Select(t => new[] { t });

        return GetPermutationsDistinct(
            list, 
            length - 1
        ).SelectMany(
            t => list.Where(o => !t.Contains(o)),
            (t1, t2) => t1.Concat([t2])
        );
    }

    /// <summary>
    /// https://stackoverflow.com/questions/1952153/what-is-the-best-way-to-find-all-combinations-of-items-in-an-array
    /// </summary>
    /// <typeparam name="T"></typeparam>
    /// <param name="list"></param>
    /// <param name="length"></param>
    /// <returns></returns>
    public static IEnumerable<IEnumerable<T>> GetCombinationsRepeated<T>(this IReadOnlyList<T> list, int length) where T : IComparable
    {
        //Input:  {1,2,3,4}, 2
        //Output: {1,1} {1,2} {1,3} {1,4} {2,2} {2,3} {2,4} {3,3} {3,4} {4,4}

        if (length == 1) return list.Select(t => new[] { t });

        return GetCombinationsRepeated(
            list, 
            length - 1
        ).SelectMany(
            t => list.Where(o => o.CompareTo(t.Last()) >= 0), 
            (t1, t2) => t1.Concat([t2])
        );
    }
    
    // /// <summary>
    // /// https://stackoverflow.com/questions/1952153/what-is-the-best-way-to-find-all-combinations-of-items-in-an-array
    // /// </summary>
    // /// <typeparam name="T"></typeparam>
    // /// <param name="list"></param>
    // /// <param name="length"></param>
    // /// <returns></returns>
    // public static IEnumerable<IEnumerable<T>> GetCombinationsDistinct<T>(this IReadOnlyList<T> list, int length) where T : IComparable
    // {
    //     //Input:  {1,2,3,4}, 2
    //     //Output: {1,2} {1,3} {1,4} {2,3} {2,4} {3,4}
    //
    //     if (length == 1) return list.Select(t => new[] { t });
    //
    //     return GetCombinationsDistinct(
    //         list, 
    //         length - 1
    //     ).SelectMany(
    //         t => list.Where(o => o.CompareTo(t.Last()) > 0), 
    //         (t1, t2) => t1.Concat([t2])
    //     );
    // }
    
    /// <summary>
    /// Yields all combinations of <paramref name="setSize"/> elements taken from <paramref name="items"/>.
    /// Combinations are determined by index positions, not by element values.
    /// </summary>
    /// <typeparam name="T">Element type.</typeparam>
    /// <param name="items">The source list.</param>
    /// <param name="setSize">The size of each combination.</param>
    /// <returns>An enumerable that produces an array for each combination.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="items"/> is null.</exception>
    public static IEnumerable<T[]> GetCombinationsDistinct<T>(this IReadOnlyList<T> items, int setSize)
    {
        if (items == null)
            throw new ArgumentNullException(nameof(items));

        int n = items.Count;

        if (setSize < 0 || setSize > n)
            yield break;   // no combinations possible

        if (setSize == 0)
        {
            yield return [];
            yield break;
        }

        // Indices that represent the current combination: 0, 1, 2, ..., setSize-1 initially
        int[] indices = new int[setSize];
        for (int i = 0; i < setSize; i++)
            indices[i] = i;

        while (true)
        {
            // Build the result array from the current indices
            T[] combination = new T[setSize];
            for (int i = 0; i < setSize; i++)
                combination[i] = items[indices[i]];
            yield return combination;

            // Find the rightmost index that can be advanced
            int loc = setSize - 1;
            while (loc >= 0 && indices[loc] == n - setSize + loc)
                loc--;

            if (loc < 0)
                yield break;   // all combinations generated

            // Advance this index and reset the following ones to be consecutive
            indices[loc]++;
            for (int j = loc + 1; j < setSize; j++)
                indices[j] = indices[j - 1] + 1;
        }
    }
}
