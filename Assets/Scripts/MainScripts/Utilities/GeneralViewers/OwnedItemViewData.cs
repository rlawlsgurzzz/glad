using UnityEngine;

public readonly struct OwnedItemViewData
{
    public readonly Sprite Icon;
    public readonly string DisplayName;
    public readonly object Source;

    public OwnedItemViewData(Sprite icon, string displayName, object source)
    {
        Icon = icon;
        DisplayName = displayName;
        Source = source;
    }
}