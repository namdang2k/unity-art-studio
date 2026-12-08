# Changelog

## [1.3.0] - 2026-12-09
### Added
- **Bundled `ui-sprite-atlas` Skill (`Skills~/ui-sprite-atlas/`)**: Unity 6 **SpriteAtlas V2** (`.spriteatlasv2`) automated prebuild workflow (Built-in & Addressables late-binding), uGUI 9-slice-safe packing (`enableRotation = false`, `enableTightPacking = false`), Master/Variant atlas templates, and Android/iOS ASTC overrides.
- **Bundled `ui-prompt-harness` Skill (`Skills~/ui-prompt-harness/`)**: Strict Prompt-Harness skill enforcing a single-paragraph English output contract across all 5 `UIAssetPreset` types, orthographic 9-slice rules, zero-background RGBA, and natural `UITheme` hex palette weaving.
- **Prompt Output Sanitizer**: Added `UIPromptTemplates.SanitizeEnhancedPrompt()` (wired into `UIAiArtTab`) to strip stray markdown code fences, `"Prompt:"` preambles, surrounding quotes, and extra line breaks from Prompt Harness stdout.
- **EditMode Tests**: Added `SkillInstaller_FindsAllBundledSkills` and `PromptTemplates_SanitizeEnhancedPrompt_StripsMarkdownAndPreamble` in `UIHarnessTests`.
### Changed
- **Multi-Skill Installer (`UISkillInstaller`)**: Automatically discovers and installs all bundled skills under `Skills~/` (`ui-art-sprite-gen`, `ui-sprite-atlas`, `ui-prompt-harness`) via 1-click Global / Project menu items and AI Art tab buttons.
- **Documentation (`README.md`)**: Added step-by-step **Modifying Existing Game Prefabs** workflows (Prefab Mode & Scene Hierarchy across Theme, AI Art, Builder, and UX Validator tabs) and **Bundled Agent Skills** section.

## [1.2.1] - 2026-12-08
### Optimized
- **Lightweight / Low-Usage Mode (ON by default)**:
  - `ClaudeCliHarness` now passes `--disable-slash-commands --tools ""` during prompt enhancement (cuts input context by skipping project skills & tool schemas while staying 100% compatible with `claude.ai` subscription login).
  - `AntigravityCliHarness` now passes `--effort low --disable-slash-commands` to minimize orchestrator token usage before invoking `image-generator`.
- **Quota / HTTP 429 Diagnostics**: Added `UIHarnessDiagnostics.TryDetectQuotaError` so Antigravity 5-hour quota exhaustion (`RESOURCE_EXHAUSTED` + reset time) is reported clearly in the UI Studio status bar.

## [1.2.0] - 2026-12-08
### Changed
- **Zero-Background UI Prompt Rule**: Removed all `#FF00FF` magenta / `#00FF00` green chroma-key background directives from `SKILL.md`, `references/asset-specs.md`, and `UIPromptTemplates.cs`. All UI prompts now explicitly require transparent RGBA PNG with no background or backdrop.
- **Native-Alpha Safe Post-Processing**: `process_ui_sprite.py` now automatically skips background removal when an input PNG already has transparent corners, adds `--dual-matting` (analytical White+Black difference matting), and upgrades single-pass fallback with RGB edge colour decontamination + `--defringe`.
### Added
- **`render_ui_chrome.py` (4× SSAA Native RGBA Renderer)**: Generates crisp 9-slice cartoon buttons, popup panels, slots, progress bars, tabs, and badges directly onto a transparent `(0,0,0,0)` canvas with exact `UITheme` colours and exact `spriteBorder` JSON.
- **Render Native RGBA (0 BG)** button in Unity Art Studio's **AI Art** tab.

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
