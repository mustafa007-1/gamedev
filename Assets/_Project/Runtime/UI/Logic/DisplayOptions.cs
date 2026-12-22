using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Turns Screen.resolutions (one entry per refresh rate) into a list of unique sizes,
/// smallest first, for the settings resolution stepper.
/// </summary>
public static class DisplayOptions
{
    public static List<Vector2Int> Sizes(IEnumerable<Resolution> resolutions)
    {
        var sizes = new List<Vector2Int>();
        if (resolutions == null)
        {
            return sizes;
        }
        foreach (Resolution resolution in resolutions)
        {
            sizes.Add(new Vector2Int(resolution.width, resolution.height));
        }
        return UniqueSizes(sizes);
    }

    public static List<Vector2Int> UniqueSizes(IEnumerable<Vector2Int> sizes)
    {
        var unique = new List<Vector2Int>();
        if (sizes == null)
        {
            return unique;
        }
        foreach (Vector2Int size in sizes)
        {
            if (size.x > 0 && size.y > 0 && !unique.Contains(size))
            {
                unique.Add(size);
            }
        }
        unique.Sort((a, b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y));
        return unique;
    }

    /// <summary>Index of the given size in the list, or -1.</summary>
    public static int IndexOf(List<Vector2Int> sizes, int width, int height)
    {
        return sizes == null ? -1 : sizes.IndexOf(new Vector2Int(width, height));
    }

    /// <summary>
    /// The index one step up (step > 0) or down (step < 0) from the shown size, or -1 when
    /// there is no size that way. When the window size is not in the list (index -1), the
    /// nearest larger or smaller size by pixel count is used.
    /// </summary>
    public static int StepIndex(List<Vector2Int> sizes, int index, Vector2Int current, int step)
    {
        if (sizes == null || sizes.Count == 0 || step == 0)
        {
            return -1;
        }
        if (index >= 0 && index < sizes.Count)
        {
            int next = index + (step > 0 ? 1 : -1);
            return next >= 0 && next < sizes.Count ? next : -1;
        }
        long area = (long)current.x * current.y;
        int best = -1;
        for (int i = 0; i < sizes.Count; i++)
        {
            long candidate = (long)sizes[i].x * sizes[i].y;
            bool onTheRightSide = step > 0 ? candidate > area : candidate < area;
            if (!onTheRightSide)
            {
                continue;
            }
            long bestArea = best < 0 ? 0 : (long)sizes[best].x * sizes[best].y;
            if (best < 0 || (step > 0 ? candidate < bestArea : candidate > bestArea))
            {
                best = i;
            }
        }
        return best;
    }

    public static string Label(Vector2Int size)
    {
        return size.x + " x " + size.y;
    }
}
