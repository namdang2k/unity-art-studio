# Preset Output Contracts & Prompt Examples

## Prompt Anatomy Formula

Assemble every enhanced prompt in this exact order (single paragraph, 60–110 words):

```text
[1. Asset Type & Orthographic View] + [2. Subject, Art Style & Material] + [3. Theme Palette & Lighting] + [4. Composition, Margin & 9-Slice/Silhouette Rules] + [5. Transparency & Hard Negative Constraints]
```

---

## Valid Input → Output Examples

### 1. `Button9Slice`
- **Raw input (Vietnamese)**: `nút nhận thưởng màu cam bóng bẩy kiểu game casual`
- **Theme hints**: `Primary=#FA9929 Surface=#FCF7ED`
- **Valid output**:
  > A single front-facing flat orthographic horizontal rounded rectangular casual mobile game UI reward button background, polished 2D cartoon vector style with crisp dark brown outer outline, glossy vibrant warm orange (#FA9929) surface, subtle creamy top specular highlight (#FCF7ED), and deeper beveled bottom rim. Perfectly symmetrical left-to-right with an even border and clean flat stretchable center band suitable for Unity 9-slice scaling, centered with generous even margin. Strictly NO text, NO letters, NO icons inside. Transparent background, PNG with alpha channel, no background, no backdrop, no outer drop shadow.

### 2. `PanelFrame9Slice`
- **Raw input (Vietnamese)**: `khung popup shop viền xanh dương đính vàng sang trọng`
- **Theme hints**: `Primary=#1B3C9E Accent=#FA9929 Surface=#FCF7ED`
- **Valid output**:
  > A single front-facing flat orthographic square casual mobile game UI shop popup panel frame, polished 2D cel-shaded cartoon style with a thick glossy royal sapphire blue (#1B3C9E) decorative border, crisp dark outer outline, ornate golden corner accents (#FA9929) confined strictly to the four corners, and a clean open flat warm cream (#FCF7ED) interior for UI text. Uniform border thickness along all four straight edges for clean Unity 9-slice stretching, centered with even margin. Strictly NO text, NO buttons, NO icons inside. Transparent background, PNG with alpha channel, no background, no backdrop, no outer glow, no outer drop shadow.

### 3. `IconBadge`
- **Raw input (Vietnamese)**: `icon rương kho báu vàng mở nắp có ánh sáng`
- **Theme hints**: `Primary=#FA9929 Accent=#FFD23F`
- **Valid output**:
  > A single centered 2D casual mobile game UI icon of an ornate golden treasure chest slightly opened with a warm inner golden glow (#FFD23F) and rich amber-orange (#FA9929) wood and gilded trim, polished cartoon cel-shaded vector style with crisp dark outer contour. Strong bold silhouette instantly readable at small 48dp mobile scale, centered inside a 1:1 frame with 15% even padding on all sides. Strictly NO text, NO numbers, NO background frame. Transparent background, PNG with alpha channel, no background, no backdrop, no cast shadow.

### 4. `HeroBanner`
- **Raw input (Vietnamese)**: `banner sự kiện mùa hè bãi biển nhiệt đới cho popup khuyến mãi`
- **Theme hints**: `Primary=#00A8E8 Accent=#FA9929`
- **Valid output**:
  > A wide 16:9 landscape casual mobile game promotional UI banner illustration of a sunny tropical beach summer event, vibrant turquoise ocean waves (#00A8E8), warm golden sunbeams (#FA9929), palm silhouettes, and sparkling water splashes in polished 2D cartoon game art style. Focal beach elements balanced cleanly on the right side leaving open bright sky negative space on the left for overlay UI typography. Full-bleed rich composition with strictly NO baked-in text, NO logos, and NO UI buttons.

### 5. `Custom`
- **Raw input (Vietnamese)**: `thanh phân cách ngang kiểu gỗ có viên ngọc ở giữa`
- **Valid output**:
  > A single centered horizontal 2D casual mobile game UI decorative wood divider bar with a small faceted teal gem inlaid at the center, polished cel-shaded cartoon style, crisp dark outline, subtle glossy highlight along the top bevel, centered with even margin on all sides. Strictly NO baked-in text, NO letters, NO numbers. Transparent background, PNG with alpha channel, no background, no backdrop, no outer drop shadow.

---

## Common Prompt-Harness Failure Modes & Fixes

| Failure Mode | Why It Breaks Unity Art Studio | Fix |
|---|---|---|
| Output wrapped in ```` ```text ... ``` ```` or `"..."` | Injected verbatim into `Enhanced Prompt` and confuses downstream image generator | Emit plain unquoted paragraph only (and `UIPromptTemplates.SanitizeEnhancedPrompt` strips wrappers as safety net) |
| Includes `"solid magenta background"` or `"green screen"` | Causes pink/green halo artifacts on anti-aliased UI outlines | Always write `transparent background, PNG with alpha channel, no background, no backdrop` |
| Adds `"3D isometric angle"` on buttons/panels | Breaks left/right/top/bottom 9-slice border symmetry | Always force `front-facing flat orthographic` for 9-slice presets |
| Adds `"soft outer drop shadow"` on transparent UI | Shadow gets clipped at texture bounds and inflates 9-slice borders | Explicitly forbid `no outer drop shadow, no outer glow, no cast shadow` |
| Prints `Primary=#FA9929 Surface=#FCF7ED` verbatim | Image models may render literal text or ignore hex tokens | Weave naturally: `glossy warm orange (#FA9929) surface with cream highlight (#FCF7ED)` |
