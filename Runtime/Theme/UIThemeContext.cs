using System;
using UnityEngine;

namespace ArtStudio.UI
{
    /// <summary>
    /// Resolves the active UITheme for both Edit Mode and Play Mode.
    /// Falls back to Resources/UI/DefaultUITheme when no explicit override is set.
    /// </summary>
    public static class UIThemeContext
    {
        public const string DefaultResourcePath = "UI/DefaultUITheme";

        static UITheme active;
        static bool searchedResource;

        public static event Action<UITheme> ThemeChanged;

        public static UITheme Active
        {
            get
            {
                if (active != null) return active;
                if (!searchedResource)
                {
                    searchedResource = true;
                    active = Resources.Load<UITheme>(DefaultResourcePath);
                }
                return active;
            }
            set
            {
                if (active == value) return;
                active = value;
                searchedResource = value != null;
                ThemeChanged?.Invoke(active);
            }
        }

        public static void NotifyThemeChanged(UITheme theme)
        {
            if (theme == null) return;
            if (active == null || active == theme)
            {
                active = theme;
                ThemeChanged?.Invoke(theme);
            }
        }

        public static void Reset()
        {
            active = null;
            searchedResource = false;
        }
    }

    /// <summary>Optional scene component that binds a UITheme and applies it to child ThemedElements.</summary>
    [ExecuteAlways]
    public class UIThemeProvider : MonoBehaviour
    {
        [SerializeField] UITheme theme;

        public UITheme Theme => theme;

        void OnEnable()
        {
            if (theme == null) return;
            UIThemeContext.Active = theme;
            ApplyToChildren();
        }

        void OnValidate()
        {
            if (theme != null) ApplyToChildren();
        }

        public void ApplyToChildren()
        {
            if (theme == null) return;
            var elements = GetComponentsInChildren<ThemedElement>(true);
            for (int i = 0; i < elements.Length; i++)
                elements[i].ApplyTheme(theme);
        }
    }
}
