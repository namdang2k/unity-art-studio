using System.Linq;
using UnityEngine;

namespace ArtStudio.UI
{
    /// <summary>Draw order of UI objects, bottom to top.</summary>
    public enum UILayerOrder
    {
        Background = 0,
        Shell = 10,
        FullScreen = 20,
        Popup = 30,
        Overlay = 40,
    }

    /// <summary>Marks a UI object with its draw layer; <see cref="UILayerSort.Apply"/> orders siblings by it.</summary>
    public class UILayerTag : MonoBehaviour
    {
        [SerializeField] UILayerOrder layer;
        public UILayerOrder Layer { get => layer; set => layer = value; }
    }

    public static class UILayerSort
    {
        public static void Apply(Transform parent)
        {
            if (parent == null) return;
            var sorted = parent.Cast<Transform>()
                .OrderBy(t => t.TryGetComponent(out UILayerTag tag) ? (int)tag.Layer : -1)
                .ToList();
            for (int i = 0; i < sorted.Count; i++)
                sorted[i].SetSiblingIndex(i);
        }

        public static T Tag<T>(T component, UILayerOrder layer) where T : Component
        {
            var tag = component.GetComponent<UILayerTag>();
            if (tag == null) tag = component.gameObject.AddComponent<UILayerTag>();
            tag.Layer = layer;
            return component;
        }
    }
}
