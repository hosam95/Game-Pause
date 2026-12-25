using UnityEngine;

namespace GamePause.SalahEvents.UI
{
    /// <summary>Holds other parts.</summary>
    public sealed class GroupPart : ScreenPart
    {
        [SerializeField] private RectTransform _content;

        private PartList _list;

        internal PartList Open(PartList parent) => (_list ??= new PartList(_content, parent)).Begin();
    }
}
