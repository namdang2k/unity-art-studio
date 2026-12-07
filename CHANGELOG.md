# Changelog

## [1.0.0] - 2026-12-08
### Added
- **Runtime Design System (`ArtStudio.Runtime`)**: `UITheme` ScriptableObject, `UIColorToken`, `UIFontToken`, `UISpriteToken`, `UIThemeContext`, `UIThemeProvider`, `ThemedImage`, `ThemedText`.
- **Zero-Dependency Runtime Components**: `UIKitPanel`, `UIKitManager`, `UILayerOrder`/`UILayerTag`/`UILayerSort`, `UISafeArea`, `UIEase`, `UIPanelTransition` (`None`, `Fade`, `PopScale`, `SlideUp`), `UIButtonFeedback`, `UIDimBackdrop`.
- **Unity Art Studio EditorWindow (`ArtStudio.Editor`)**:
  - **Theme Tab**: Live token editing, WCAG contrast checker, project-agnostic asset auto-discovery bootstrapper, Undo-safe scene/prefab sync.
  - **Builder Tab**: One-click scaffolding for Tab Screen, Modal Popup, List Cell, Buttons (48dp+), Progress Bar, Badge, Prefab saving, and C# stub generation.
  - **UX Validator Tab**: Automated mobile UX & uGUI hygiene rules with Select/Ping, Auto-Fix, and Scene View Ad Banner Safe Zone Preview.
  - **AI Art Tab**: Pluggable Agent Harness pipeline (Prompt Harness: Claude/Antigravity/Codex/None/Custom + Image Gen Harness: Antigravity/Claude/Custom), async non-blocking execution with Cancel & Live Log, automatic Sprite & 9-slice import, live preview, and 1-click bind to selected `Image` or `UITheme`.
- **Editor Unit Tests (`ArtStudio.Tests.Editor`)**: `UIArtStudioTests` and `UIHarnessTests`.
