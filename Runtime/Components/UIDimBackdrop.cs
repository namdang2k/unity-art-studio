using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ArtStudio.UI
{
    /// <summary>Dimmed popup backdrop that closes its target UIKitPanel when tapped outside the card.</summary>
    [RequireComponent(typeof(Image))]
    [DisallowMultipleComponent]
    public class UIDimBackdrop : MonoBehaviour, IPointerClickHandler
    {
        [SerializeField] UIKitPanel targetPanel;
        [SerializeField] UIKitManager uiManager;
        [SerializeField] bool closeOnBackdropTap = true;

        public event Action BackdropClicked;

        public UIKitPanel TargetPanel { get => targetPanel; set => targetPanel = value; }
        public UIKitManager UIManager { get => uiManager; set => uiManager = value; }
        public bool CloseOnBackdropTap { get => closeOnBackdropTap; set => closeOnBackdropTap = value; }

        public void Bind(UIKitPanel panel, UIKitManager manager)
        {
            targetPanel = panel;
            uiManager = manager;
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            BackdropClicked?.Invoke();
            if (!closeOnBackdropTap || targetPanel == null) return;

            if (uiManager != null) uiManager.Close(targetPanel);
            else targetPanel.Hide();
        }
    }
}
