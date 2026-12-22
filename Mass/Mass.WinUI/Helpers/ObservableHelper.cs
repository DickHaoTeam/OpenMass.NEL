using System.Collections.Generic;

namespace Mass.WinUI.Helpers;

public static class ObservableHelper
{
    public static void UpdateObservableCollection<T>(IList<T> collection, List<T> newItems)
    {
        var num = 0;
        while (num < collection.Count)
            if (num >= newItems.Count || !EqualityComparer<T>.Default.Equals(collection[num], newItems[num]))
                collection.RemoveAt(num);
            else
                num++;

        for (var i = num; i < newItems.Count; i++) collection.Add(newItems[i]);
    }
}
