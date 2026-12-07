# Unity Art Studio (`com.namdang.art-studio`)

A reusable, **zero-third-party-dependency** Unity 6 UPM package providing a complete uGUI Design System, Editor Scaffolding & Mobile UX Validation Studio, and a **Pluggable AI Art Agent Harness** (defaulting to **Claude CLI** for prompt enhancement + **Antigravity CLI** for image generation).

## Installation (Unity Package Manager)

1. Open **Window → Package Manager**.
2. Click **+ → Add package from git URL...**
3. Enter:
   ```
   https://github.com/namdang2k/unity-art-studio.git
   ```
   *(Or pin a version: `https://github.com/namdang2k/unity-art-studio.git#v1.0.0`)*

## Quick Start

1. Open **Tools → Unity Art Studio → Open Studio** (built with Unity 6 UI Toolkit).
2. **Theme Tab**: Click **Bootstrap Default Theme** to create `Assets/Resources/UI/DefaultUITheme.asset` and auto-discover sprites & TMP fonts from your project. Check live WCAG contrast ratios and click **Apply to Scene / Prefab**.
3. **Builder Tab**: One-click scaffold standardized **Tab Screen**, **Modal Popup**, **List Cell**, **Buttons (48dp+ touch safe)**, **Progress Bar**, or **Badge** — optionally save directly as Prefab and generate a `UIKitPanel` C# stub.
4. **UX Validator Tab**: Scan any Scene, Prefab, or Selection for missing sprites/fonts/references, missing `UILayerTag`, undersized touch targets (<48dp), decorative `raycastTarget`, missing `UISafeArea`, and low contrast — with **Select**, **Auto-Fix**, and **Ad Banner Safe Zone Preview** in Scene View.
5. **AI Art Tab**:
   - Choose **Prompt Harness** (default: **Claude CLI**, also supports Antigravity CLI, Codex CLI, None, Custom CLI).
   - Choose **Image Gen Harness** (default: **Antigravity CLI**, also supports Claude CLI + MCP, Custom CLI).
   - Enter a prompt, pick an **Asset Preset** (`Button 9-Slice`, `Panel Frame 9-Slice`, `Icon / Badge`, `Hero / Banner`, `Custom`), and run either the **2-step flow** (*1. Enhance Prompt → Review/Edit → 2. Generate Image*) or **Enhance & Generate (1-Click)**.
   - Generated PNGs are automatically imported as **Sprite (2D & UI)** (with 9-slice borders for buttons/panels), previewed live inside the Studio, and can be assigned with 1 click to the selected `Image` or bound to any `UITheme` `UISpriteToken`.

## Requirements

- Unity `6000.0+` with `com.unity.ugui` (includes TextMeshPro).
- For the **AI Art** tab: local CLI binaries installed on your machine (e.g. `claude` and/or `agy`), or any custom CLI harness configured in Advanced Settings.

## Running Package Tests

Add `"testables": ["com.namdang.art-studio"]` to your project's `Packages/manifest.json`, then run `UIArtStudioTests` and `UIHarnessTests` in **Window → General → Test Runner → EditMode**.
