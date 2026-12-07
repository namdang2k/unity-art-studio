namespace ArtStudio.UI
{
    /// <summary>Semantic colour roles shared across UI screens and popups.</summary>
    public enum UIColorToken
    {
        None = 0,
        Primary = 1,
        Secondary = 2,
        Accent = 3,
        Surface = 4,
        SurfaceDark = 5,
        TextPrimary = 6,
        TextOnDark = 7,
        TextMuted = 8,
        Success = 9,
        Danger = 10,
        Warning = 11,
        DisabledTint = 12,
        TabActive = 13,
        TabInactive = 14,
        TabLabelActive = 15,
        TabLabelInactive = 16,
        Backdrop = 17,
    }

    /// <summary>Semantic typography styles mapped to TMP SDF fonts and optional material presets.</summary>
    public enum UIFontToken
    {
        None = 0,
        Display = 1,
        Heading = 2,
        Body = 3,
        BodyMedium = 4,
        ButtonLabel = 5,
        Badge = 6,
    }

    /// <summary>Semantic sprite roles for 9-sliced buttons, panels, and common UI icons.</summary>
    public enum UISpriteToken
    {
        None = 0,
        BtnGreen = 1,
        BtnOrange = 2,
        BtnRed = 3,
        BtnTeal = 4,
        BtnRoundBlue = 5,
        PanelWhite = 6,
        PanelGreen = 7,
        PanelGreyscale = 8,
        PanelGradientYellow = 9,
        ProgressFill = 10,
        Tag = 11,
        CoinIcon = 12,
        AdsIcon = 13,
        RoundedRect = 14,
    }
}
