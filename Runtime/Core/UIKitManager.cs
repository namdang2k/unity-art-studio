using System.Collections.Generic;
using UnityEngine;

namespace ArtStudio.UI
{
    /// <summary>Manages a popup stack: opening brings a panel to the front, closing pops the newest first.</summary>
    public class UIKitManager : MonoBehaviour
    {
        readonly List<UIKitPanel> stack = new();

        public bool HasPopup => stack.Count > 0;
        public UIKitPanel Top => stack.Count > 0 ? stack[stack.Count - 1] : null;

        public void Open(UIKitPanel popup)
        {
            if (popup == null) return;
            stack.Remove(popup);
            stack.Add(popup);
            popup.Show();
            popup.transform.SetAsLastSibling();
        }

        public void Close(UIKitPanel popup)
        {
            if (popup == null || !stack.Remove(popup)) return;
            popup.Hide();
        }

        public bool CloseTop()
        {
            if (stack.Count == 0) return false;
            Close(stack[stack.Count - 1]);
            return true;
        }

        public void CloseAll()
        {
            while (CloseTop()) { }
        }
    }
}
