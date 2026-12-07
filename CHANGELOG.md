# Changelog

## [1.1.0] - 2026-12-08
### Added
- **Bundled Agent Skill (`Skills~/ui-art-sprite-gen/`)**: Complete `SKILL.md`, `references/asset-specs.md` (8 UI asset recipes), `references/unity-import-checklist.md`, and `scripts/process_ui_sprite.py` (Python/Pillow border-flood alpha background removal, trim/pad, Lanczos resize, and automatic 9-slice `spriteBorder` calculation).
- **1-Click Skill Installer (`UISkillInstaller`)**: Menu `Tools → Unity Art Studio → Install UI Art Skill (Global / This Project)` and buttons inside the **AI Art** tab.
- **Auto Post-Processing in AI Art Tab**: Optional Python post-processing toggle that cleans transparent backgrounds and applies exact computed 9-slice borders to `TextureImporter`.

## [1.0.2] - 2026-12-08
### Fixed
- Fixed `AntigravityCliHarness` to pass prompt directly via `-p "<prompt>"` and removed `--mode auto` warning.

## [1.0.1] - 2026-12-08
### Fixed
- Added Unity `.meta` files for all UPM package assets and folders.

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
