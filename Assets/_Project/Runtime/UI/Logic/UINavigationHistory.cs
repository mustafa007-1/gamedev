using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The stack of pages behind the current one, with the control that was selected on each,
/// so Back returns to the same page and the same button. It also limits navigation to one
/// step per frame, so a single Esc press cannot both close Settings and resume the game.
/// </summary>
public class UINavigationHistory
{
    public struct Entry
    {
        public int page;
        public GameObject selected;

        public Entry(int page, GameObject selected)
        {
            this.page = page;
            this.selected = selected;
        }
    }

    private readonly List<Entry> entries = new List<Entry>();
    private int lastNavigationFrame = int.MinValue;

    public int Count
    {
        get { return entries.Count; }
    }

    public void Push(int page, GameObject selected)
    {
        if (page < 0)
        {
            return;
        }
        entries.Add(new Entry(page, selected));
    }

    public bool TryPop(out Entry entry)
    {
        if (entries.Count == 0)
        {
            entry = new Entry(-1, null);
            return false;
        }
        int last = entries.Count - 1;
        entry = entries[last];
        entries.RemoveAt(last);
        return true;
    }

    public void Clear()
    {
        entries.Clear();
    }

    /// <summary>
    /// Returns true the first time it is called in a frame and false after that.
    /// </summary>
    public bool TryBeginNavigation(int frame)
    {
        if (frame == lastNavigationFrame)
        {
            return false;
        }
        lastNavigationFrame = frame;
        return true;
    }
}
