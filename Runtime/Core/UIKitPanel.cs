using UnityEngine;

namespace ArtStudio.UI
{
    /// <summary>Base screen or popup panel: toggles its GameObject and plays UIPanelTransition if attached.</summary>
    public class UIKitPanel : MonoBehaviour
    {
        public virtual void Show()
        {
            gameObject.SetActive(true);
            if (TryGetComponent(out UIPanelTransition transition))
                transition.PlayShow();
        }

        public virtual void Hide()
        {
            if (TryGetComponent(out UIPanelTransition transition) && Application.isPlaying && gameObject.activeInHierarchy)
                transition.PlayHide(() => gameObject.SetActive(false));
            else
                gameObject.SetActive(false);
        }
    }
}
