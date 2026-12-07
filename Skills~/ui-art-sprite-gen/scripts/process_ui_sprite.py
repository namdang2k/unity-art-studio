#!/usr/bin/env python3
"""
Post-processor for AI-generated Unity 2D UI sprites (buttons, panels, icons, badges, bars).
Features:
  - Border-connected flood-fill background removal with soft edge feathering (preserves interior highlights)
  - Alpha bounding-box trim + uniform transparent padding
  - Aspect-preserving Lanczos resize into target canvas WxH
  - Automatic Unity 9-slice spriteBorder estimation (left, bottom, right, top)
  - Structured JSON QA report

Requires: Python 3.8+ and Pillow (pip install pillow).
"""

import argparse
import collections
import json
import math
import os
import sys
from typing import Dict, Optional, Tuple

from PIL import Image


def parse_size(raw: str) -> Tuple[int, int]:
    parts = raw.lower().replace(" ", "").split("x")
    if len(parts) != 2:
        raise ValueError(f"Invalid --resize '{raw}'. Expected WxH (e.g. 512x192).")
    w, h = int(parts[0]), int(parts[1])
    if w <= 0 or h <= 0:
        raise ValueError("Resize dimensions must be positive.")
    return w, h


def color_dist(c1: Tuple[int, int, int], c2: Tuple[int, int, int]) -> float:
    dr = c1[0] - c2[0]
    dg = c1[1] - c2[1]
    db = c1[2] - c2[2]
    return math.sqrt(dr * dr + dg * dg + db * db)


def detect_bg_color(img: Image.Image, mode: str) -> Optional[Tuple[int, int, int]]:
    if mode == "white":
        return (255, 255, 255)
    if mode == "magenta":
        return (255, 0, 255)
    if mode == "green":
        return (0, 255, 0)

    # auto: inspect 4 corners; if already mostly transparent, skip bg removal
    w, h = img.size
    px = img.load()
    corners = [px[0, 0], px[w - 1, 0], px[0, h - 1], px[w - 1, h - 1]]
    opaque_corners = [c for c in corners if c[3] > 20]
    if len(opaque_corners) < 3:
        return None

    r = sum(c[0] for c in opaque_corners) // len(opaque_corners)
    g = sum(c[1] for c in opaque_corners) // len(opaque_corners)
    b = sum(c[2] for c in opaque_corners) // len(opaque_corners)
    return (r, g, b)


def remove_background_flood(img: Image.Image, mode: str, tolerance: float, feather: float) -> Image.Image:
    rgba = img.convert("RGBA")
    bg = detect_bg_color(rgba, mode)
    if bg is None:
        return rgba

    w, h = rgba.size
    px = rgba.load()
    visited = bytearray(w * h)
    bg_mask = bytearray(w * h)
    queue = collections.deque()

    def try_seed(x: int, y: int) -> None:
        idx = y * w + x
        if visited[idx]:
            return
        r, g, b, a = px[x, y]
        if a <= 10 or color_dist((r, g, b), bg) <= tolerance:
            visited[idx] = 1
            bg_mask[idx] = 1
            queue.append((x, y))

    for x in range(w):
        try_seed(x, 0)
        try_seed(x, h - 1)
    for y in range(h):
        try_seed(0, y)
        try_seed(w - 1, y)

    while queue:
        x, y = queue.popleft()
        for nx, ny in ((x - 1, y), (x + 1, y), (x, y - 1), (x, y + 1)):
            if 0 <= nx < w and 0 <= ny < h:
                idx = ny * w + nx
                if not visited[idx]:
                    r, g, b, a = px[nx, ny]
                    if a <= 10 or color_dist((r, g, b), bg) <= tolerance:
                        visited[idx] = 1
                        bg_mask[idx] = 1
                        queue.append((nx, ny))

    # Clear background pixels
    for y in range(h):
        row_off = y * w
        for x in range(w):
            if bg_mask[row_off + x]:
                r, g, b, _ = px[x, y]
                px[x, y] = (r, g, b, 0)

    # Soft feathering on the 1-2px frontier bordering removed background
    if feather > 0:
        max_dist = tolerance + feather
        frontier = []
        for y in range(h):
            row_off = y * w
            for x in range(w):
                if bg_mask[row_off + x]:
                    continue
                touches_bg = False
                for nx, ny in ((x - 1, y), (x + 1, y), (x, y - 1), (x, y + 1)):
                    if 0 <= nx < w and 0 <= ny < h and bg_mask[ny * w + nx]:
                        touches_bg = True
                        break
                if touches_bg:
                    r, g, b, a = px[x, y]
                    d = color_dist((r, g, b), bg)
                    if d < max_dist:
                        ratio = max(0.0, min(1.0, (d - tolerance) / max(1.0, feather)))
                        new_a = int(round(a * ratio))
                        frontier.append((x, y, (r, g, b, new_a)))
        for x, y, val in frontier:
            px[x, y] = val

    return rgba


def trim_and_pad(img: Image.Image, pad: int) -> Image.Image:
    rgba = img.convert("RGBA")
    alpha = rgba.getchannel("A")
    # Threshold faint noise alpha <= 8 when computing tight bounding box
    mask = alpha.point(lambda a: 255 if a > 8 else 0)
    bbox = mask.getbbox()
    if bbox is None:
        return rgba

    cropped = rgba.crop(bbox)
    if pad <= 0:
        return cropped

    cw, ch = cropped.size
    canvas = Image.new("RGBA", (cw + pad * 2, ch + pad * 2), (0, 0, 0, 0))
    canvas.paste(cropped, (pad, pad), cropped)
    return canvas


def resize_fit_canvas(img: Image.Image, target_w: int, target_h: int, pad: int) -> Image.Image:
    rgba = img.convert("RGBA")
    avail_w = max(8, target_w - pad * 2)
    avail_h = max(8, target_h - pad * 2)
    scale = min(avail_w / max(1, rgba.width), avail_h / max(1, rgba.height))
    new_w = max(1, int(round(rgba.width * scale)))
    new_h = max(1, int(round(rgba.height * scale)))

    resized = rgba.resize((new_w, new_h), Image.Resampling.LANCZOS)
    canvas = Image.new("RGBA", (target_w, target_h), (0, 0, 0, 0))
    ox = (target_w - new_w) // 2
    oy = (target_h - new_h) // 2
    canvas.paste(resized, (ox, oy), resized)
    return canvas


def estimate_9slice_border(img: Image.Image) -> Dict[str, int]:
    """
    Estimates Unity TextureImporter.spriteBorder (left, bottom, right, top)
    by measuring similarity of columns/rows outward from the center line.
    """
    rgba = img.convert("RGBA")
    w, h = rgba.size
    px = rgba.load()

    def col_diff(x1: int, x2: int) -> float:
        total = 0.0
        step = max(1, h // 64)
        count = 0
        for y in range(0, h, step):
            p1, p2 = px[x1, y], px[x2, y]
            total += abs(p1[0] - p2[0]) + abs(p1[1] - p2[1]) + abs(p1[2] - p2[2]) + abs(p1[3] - p2[3])
            count += 1
        return total / max(1, count * 4)

    def row_diff(y1: int, y2: int) -> float:
        total = 0.0
        step = max(1, w // 64)
        count = 0
        for x in range(0, w, step):
            p1, p2 = px[x, y1], px[x, y2]
            total += abs(p1[0] - p2[0]) + abs(p1[1] - p2[1]) + abs(p1[2] - p2[2]) + abs(p1[3] - p2[3])
            count += 1
        return total / max(1, count * 4)

    cx, cy = w // 2, h // 2
    threshold = 10.0

    # Expand horizontally from center
    left_flat = cx
    while left_flat > 0 and col_diff(cx, left_flat - 1) <= threshold:
        left_flat -= 1
    right_flat = cx
    while right_flat < w - 1 and col_diff(cx, right_flat + 1) <= threshold:
        right_flat += 1

    # Expand vertically from center (PIL y=0 is top; Unity bottom is h-1)
    top_flat = cy
    while top_flat > 0 and row_diff(cy, top_flat - 1) <= threshold:
        top_flat -= 1
    bottom_flat = cy
    while bottom_flat < h - 1 and row_diff(cy, bottom_flat + 1) <= threshold:
        bottom_flat += 1

    raw_left = left_flat
    raw_right = (w - 1) - right_flat
    raw_top = top_flat
    raw_bottom = (h - 1) - bottom_flat

    # Clamp to safe 9-slice range [12% .. 42%] so a valid stretchable center always exists
    min_x, max_x = max(8, int(w * 0.12)), max(12, int(w * 0.42))
    min_y, max_y = max(8, int(h * 0.12)), max(12, int(h * 0.42))

    left = max(min_x, min(max_x, raw_left))
    right = max(min_x, min(max_x, raw_right))
    top = max(min_y, min(max_y, raw_top))
    bottom = max(min_y, min(max_y, raw_bottom))

    # Keep symmetrical when nearly equal (common for buttons/frames)
    if abs(left - right) <= max(4, int(w * 0.03)):
        sym_x = max(left, right)
        left = right = sym_x
    if abs(top - bottom) <= max(4, int(h * 0.03)):
        sym_y = max(top, bottom)
        top = bottom = sym_y

    return {"left": int(left), "bottom": int(bottom), "right": int(right), "top": int(top)}


def inspect_qa(img: Image.Image) -> Dict[str, object]:
    rgba = img.convert("RGBA")
    w, h = rgba.size
    px = rgba.load()
    corners = [px[0, 0][3], px[w - 1, 0][3], px[0, h - 1][3], px[w - 1, h - 1][3]]
    transparent_corners = all(a <= 10 for a in corners)

    touches_edge = False
    for x in range(w):
        if px[x, 0][3] > 20 or px[x, h - 1][3] > 20:
            touches_edge = True
            break
    if not touches_edge:
        for y in range(h):
            if px[0, y][3] > 20 or px[w - 1, y][3] > 20:
                touches_edge = True
                break

    alpha = rgba.getchannel("A")
    hist = alpha.histogram()
    opaque_count = sum(hist[21:])
    coverage = round(100.0 * opaque_count / max(1, w * h), 1)
    return {
        "transparent_corners": transparent_corners,
        "touches_edge": touches_edge,
        "opaque_coverage_pct": coverage,
    }


def main() -> int:
    parser = argparse.ArgumentParser(description="Post-process Unity 2D UI sprites (BG removal, trim/pad, resize, 9-slice).")
    parser.add_argument("--input", required=True, help="Source PNG/JPG/WEBP path")
    parser.add_argument("--output", required=True, help="Destination RGBA PNG path")
    parser.add_argument("--remove-bg", action="store_true", help="Remove border-connected solid background to alpha")
    parser.add_argument("--bg-mode", choices=["auto", "white", "magenta", "green"], default="auto")
    parser.add_argument("--tolerance", type=float, default=32.0, help="Euclidean RGB distance threshold for background")
    parser.add_argument("--feather", type=float, default=12.0, help="Soft edge feathering range beyond tolerance")
    parser.add_argument("--trim", action="store_true", help="Trim transparent margins to tight bounding box")
    parser.add_argument("--pad", type=int, default=16, help="Uniform transparent padding in pixels")
    parser.add_argument("--resize", type=str, default="", help="Target canvas size WxH (e.g. 512x192)")
    parser.add_argument("--estimate-9slice", action="store_true", help="Estimate Unity spriteBorder (L,B,R,T)")
    parser.add_argument("--json-report", action="store_true", help="Print structured JSON summary to stdout")
    args = parser.parse_args()

    if not os.path.isfile(args.input):
        print(f"ERROR: Input file not found: {args.input}", file=sys.stderr)
        return 2

    img = Image.open(args.input).convert("RGBA")
    input_size = [img.width, img.height]

    if args.remove_bg:
        img = remove_background_flood(img, args.bg_mode, args.tolerance, args.feather)

    if args.trim:
        # If resizing afterwards, trim tight (pad=0) and apply pad inside resize_fit_canvas
        img = trim_and_pad(img, 0 if args.resize else args.pad)

    if args.resize:
        tw, th = parse_size(args.resize)
        img = resize_fit_canvas(img, tw, th, args.pad)

    out_dir = os.path.dirname(os.path.abspath(args.output))
    if out_dir:
        os.makedirs(out_dir, exist_ok=True)
    img.save(args.output, format="PNG")

    report = {
        "input": os.path.abspath(args.input),
        "output": os.path.abspath(args.output),
        "input_size": input_size,
        "output_size": [img.width, img.height],
        "qa": inspect_qa(img),
    }
    if args.estimate_9slice:
        report["spriteBorder"] = estimate_9slice_border(img)

    if args.json_report:
        print(json.dumps(report, indent=2))
    else:
        print(f"Saved {args.output} ({img.width}x{img.height})")

    return 0


if __name__ == "__main__":
    sys.exit(main())
