#!/usr/bin/env python3
"""
Post-processor for Unity 2D UI sprites (buttons, panels, icons, badges, bars).
Key behaviours:
  - Native-alpha preservation: if input PNG already has transparent corners, skips BG removal completely.
  - Dual-Pass Black/White Difference Matting (--dual-matting --input-white ... --input-black ...):
    mathematically exact alpha + foreground colour recovery with zero halo.
  - Upgraded single-pass fallback (--remove-bg): border-connected flood-fill + RGB edge colour
    decontamination (un-premultiplies background colour spill) + optional --defringe.
  - Alpha bounding-box trim, uniform padding, Lanczos resize, and Unity 9-slice spriteBorder JSON.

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


def has_transparent_corners(img: Image.Image) -> bool:
    rgba = img.convert("RGBA")
    w, h = rgba.size
    px = rgba.load()
    corners = [px[0, 0][3], px[w - 1, 0][3], px[0, h - 1][3], px[w - 1, h - 1][3]]
    return all(a <= 10 for a in corners)


def dual_difference_matting(white_img: Image.Image, black_img: Image.Image) -> Image.Image:
    """
    Analytical alpha matting from identical foreground rendered over pure white (#FFFFFF)
    and pure black (#000000):
      C_w = a * F + (1 - a) * 255
      C_b = a * F
      => 1 - a = (C_w - C_b) / 255
      => a = 1 - max(C_w - C_b) / 255,  F = C_b / a
    """
    w_rgb = white_img.convert("RGB")
    b_rgb = black_img.convert("RGB")
    if w_rgb.size != b_rgb.size:
        b_rgb = b_rgb.resize(w_rgb.size, Image.Resampling.LANCZOS)

    w, h = w_rgb.size
    out = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    pw = w_rgb.load()
    pb = b_rgb.load()
    po = out.load()

    for y in range(h):
        for x in range(w):
            rw, gw, bw = pw[x, y]
            rb, gb, bb = pb[x, y]
            diff = max(abs(rw - rb), abs(gw - gb), abs(bw - bb))
            a_f = max(0.0, min(1.0, 1.0 - diff / 255.0))
            a_int = int(round(a_f * 255.0))
            if a_int <= 4:
                po[x, y] = (0, 0, 0, 0)
            elif a_int >= 251:
                po[x, y] = (rb, gb, bb, 255)
            else:
                rf = max(0, min(255, int(round(rb / a_f))))
                gf = max(0, min(255, int(round(gb / a_f))))
                bf = max(0, min(255, int(round(bb / a_f))))
                po[x, y] = (rf, gf, bf, a_int)

    return out


def detect_bg_color(img: Image.Image, mode: str) -> Optional[Tuple[int, int, int]]:
    if has_transparent_corners(img):
        return None
    if mode == "white":
        return (255, 255, 255)
    if mode == "black":
        return (0, 0, 0)
    if mode == "magenta":
        return (255, 0, 255)
    if mode == "green":
        return (0, 255, 0)

    w, h = img.size
    px = img.load()
    corners = [px[0, 0], px[w - 1, 0], px[0, h - 1], px[w - 1, h - 1]]
    opaque_corners = [c for c in corners if c[3] > 20]
    if len(opaque_corners) < 3:
        return None
    return (
        sum(c[0] for c in opaque_corners) // len(opaque_corners),
        sum(c[1] for c in opaque_corners) // len(opaque_corners),
        sum(c[2] for c in opaque_corners) // len(opaque_corners),
    )


def remove_background_flood(img: Image.Image, mode: str, tolerance: float, feather: float, defringe: int) -> Tuple[Image.Image, bool]:
    rgba = img.convert("RGBA")
    bg = detect_bg_color(rgba, mode)
    if bg is None:
        return rgba, False  # Already transparent; untouched!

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

    for y in range(h):
        row_off = y * w
        for x in range(w):
            if bg_mask[row_off + x]:
                px[x, y] = (0, 0, 0, 0)

    # Optional 1px defringe erosion on background-adjacent pixels to strip stubborn spill rings
    for _ in range(max(0, defringe)):
        erode_pts = []
        for y in range(h):
            row_off = y * w
            for x in range(w):
                if bg_mask[row_off + x]:
                    continue
                for nx, ny in ((x - 1, y), (x + 1, y), (x, y - 1), (x, y + 1)):
                    if 0 <= nx < w and 0 <= ny < h and bg_mask[ny * w + nx]:
                        r, g, b, a = px[x, y]
                        if color_dist((r, g, b), bg) <= tolerance + feather * 2.0:
                            erode_pts.append((x, y))
                        break
        for x, y in erode_pts:
            bg_mask[y * w + x] = 1
            px[x, y] = (0, 0, 0, 0)

    # Soft feathering + RGB Colour Decontamination (un-premultiply BG from frontier RGB)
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
                        ratio = max(0.05, min(1.0, (d - tolerance) / max(1.0, feather)))
                        new_a = int(round(a * ratio))
                        # Un-premultiply: F = (C - (1 - ratio) * BG) / ratio
                        dr = max(0, min(255, int(round((r - (1.0 - ratio) * bg[0]) / ratio))))
                        dg = max(0, min(255, int(round((g - (1.0 - ratio) * bg[1]) / ratio))))
                        db = max(0, min(255, int(round((b - (1.0 - ratio) * bg[2]) / ratio))))
                        frontier.append((x, y, (dr, dg, db, new_a)))
        for x, y, val in frontier:
            px[x, y] = val

    return rgba, True


def trim_and_pad(img: Image.Image, pad: int) -> Image.Image:
    rgba = img.convert("RGBA")
    alpha = rgba.getchannel("A")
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

    left_flat = cx
    while left_flat > 0 and col_diff(cx, left_flat - 1) <= threshold:
        left_flat -= 1
    right_flat = cx
    while right_flat < w - 1 and col_diff(cx, right_flat + 1) <= threshold:
        right_flat += 1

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

    min_x, max_x = max(8, int(w * 0.12)), max(12, int(w * 0.42))
    min_y, max_y = max(8, int(h * 0.12)), max(12, int(h * 0.42))

    left = max(min_x, min(max_x, raw_left))
    right = max(min_x, min(max_x, raw_right))
    top = max(min_y, min(max_y, raw_top))
    bottom = max(min_y, min(max_y, raw_bottom))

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
    transparent_corners = has_transparent_corners(rgba)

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
    parser = argparse.ArgumentParser(description="Post-process Unity 2D UI sprites (native-alpha safe, dual-matting, trim/pad, resize, 9-slice).")
    parser.add_argument("--input", default="", help="Source PNG/JPG/WEBP path (single-pass)")
    parser.add_argument("--output", required=True, help="Destination RGBA PNG path")
    parser.add_argument("--dual-matting", action="store_true", help="Compute exact alpha from --input-white and --input-black")
    parser.add_argument("--input-white", default="", help="Foreground on pure white (#FFFFFF) background")
    parser.add_argument("--input-black", default="", help="Same foreground on pure black (#000000) background")
    parser.add_argument("--remove-bg", action="store_true", help="Fallback BG removal if input is NOT already transparent")
    parser.add_argument("--bg-mode", choices=["auto", "white", "black", "magenta", "green"], default="auto")
    parser.add_argument("--tolerance", type=float, default=32.0)
    parser.add_argument("--feather", type=float, default=12.0)
    parser.add_argument("--defringe", type=int, default=0, help="Optional 1-2px frontier defringe passes")
    parser.add_argument("--trim", action="store_true")
    parser.add_argument("--pad", type=int, default=16)
    parser.add_argument("--resize", type=str, default="")
    parser.add_argument("--estimate-9slice", action="store_true")
    parser.add_argument("--json-report", action="store_true")
    args = parser.parse_args()

    bg_removed = False
    if args.dual_matting:
        if not os.path.isfile(args.input_white) or not os.path.isfile(args.input_black):
            print("ERROR: --dual-matting requires valid --input-white and --input-black paths.", file=sys.stderr)
            return 2
        w_img = Image.open(args.input_white)
        b_img = Image.open(args.input_black)
        input_size = [w_img.width, w_img.height]
        img = dual_difference_matting(w_img, b_img)
        bg_removed = True
    else:
        if not args.input or not os.path.isfile(args.input):
            print(f"ERROR: Input file not found: {args.input}", file=sys.stderr)
            return 2
        img = Image.open(args.input).convert("RGBA")
        input_size = [img.width, img.height]
        if args.remove_bg:
            img, bg_removed = remove_background_flood(img, args.bg_mode, args.tolerance, args.feather, args.defringe)

    if args.trim:
        img = trim_and_pad(img, 0 if args.resize else args.pad)

    if args.resize:
        tw, th = parse_size(args.resize)
        img = resize_fit_canvas(img, tw, th, args.pad)

    out_dir = os.path.dirname(os.path.abspath(args.output))
    if out_dir:
        os.makedirs(out_dir, exist_ok=True)
    img.save(args.output, format="PNG")

    report = {
        "output": os.path.abspath(args.output),
        "input_size": input_size,
        "output_size": [img.width, img.height],
        "bg_removal_applied": bg_removed,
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
