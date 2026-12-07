#!/usr/bin/env python3
"""
4x-Supersampled Native RGBA Vector Renderer for Unity 2D UI Chrome.
Draws directly onto a pure transparent (0, 0, 0, 0) canvas — ZERO background ever drawn,
ZERO remove-bg artifacts, exact 9-slice symmetry, and exact Unity spriteBorder JSON output.

Requires: Python 3.8+ and Pillow (pip install pillow).
"""

import argparse
import json
import os
import sys
from typing import Dict, Tuple

from PIL import Image, ImageDraw

DEFAULT_SIZES = {
    "button": (512, 192),
    "panel": (512, 512),
    "slot": (256, 256),
    "progress-track": (512, 96),
    "progress-fill": (512, 96),
    "badge": (256, 128),
    "tab": (256, 192),
}


def parse_hex(hex_str: str, default: Tuple[int, int, int, int]) -> Tuple[int, int, int, int]:
    if not hex_str:
        return default
    s = hex_str.strip().lstrip("#")
    if len(s) == 6:
        return (int(s[0:2], 16), int(s[2:4], 16), int(s[4:6], 16), 255)
    if len(s) == 8:
        return (int(s[0:2], 16), int(s[2:4], 16), int(s[4:6], 16), int(s[6:8], 16))
    raise ValueError(f"Invalid hex colour '{hex_str}'. Expected #RRGGBB or #RRGGBBAA.")


def shade(c: Tuple[int, int, int, int], factor: float) -> Tuple[int, int, int, int]:
    return (
        max(0, min(255, int(round(c[0] * factor)))),
        max(0, min(255, int(round(c[1] * factor)))),
        max(0, min(255, int(round(c[2] * factor)))),
        c[3],
    )


def blend(c1: Tuple[int, int, int, int], c2: Tuple[int, int, int, int], t: float) -> Tuple[int, int, int, int]:
    return (
        int(round(c1[0] + (c2[0] - c1[0]) * t)),
        int(round(c1[1] + (c2[1] - c1[1]) * t)),
        int(round(c1[2] + (c2[2] - c1[2]) * t)),
        int(round(c1[3] + (c2[3] - c1[3]) * t)),
    )


def make_vertical_gradient(w: int, h: int, top: Tuple[int, int, int, int], bottom: Tuple[int, int, int, int]) -> Image.Image:
    grad = Image.new("RGBA", (1, h))
    px = grad.load()
    denom = max(1, h - 1)
    for y in range(h):
        px[0, y] = blend(top, bottom, y / denom)
    return grad.resize((w, h), Image.Resampling.BILINEAR)


def rounded_mask(w: int, h: int, box: Tuple[int, int, int, int], radius: int, corners=(True, True, True, True)) -> Image.Image:
    mask = Image.new("L", (w, h), 0)
    d = ImageDraw.Draw(mask)
    d.rounded_rectangle(box, radius=radius, fill=255, corners=corners)
    return mask


def render_chrome(
    kind: str,
    width: int,
    height: int,
    fill: Tuple[int, int, int, int],
    fill_bottom: Tuple[int, int, int, int],
    outline: Tuple[int, int, int, int],
    highlight: Tuple[int, int, int, int],
    surface: Tuple[int, int, int, int],
    pad: int,
    radius: int,
    outline_w: int,
) -> Tuple[Image.Image, Dict[str, int]]:
    ss = 4  # 4x supersampling for crisp anti-aliased cartoon curves
    W, H = width * ss, height * ss
    P = pad * ss
    R = radius * ss
    OW = outline_w * ss

    canvas = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    box = (P, P, W - P - 1, H - P - 1)
    corners = (True, True, False, False) if kind == "tab" else (True, True, True, True)

    if kind in ("button", "badge", "tab", "progress-fill"):
        # Outer dark cartoon outline
        d = ImageDraw.Draw(canvas)
        d.rounded_rectangle(box, radius=R, fill=outline, corners=corners)

        # Inner gradient body
        in_box = (box[0] + OW, box[1] + OW, box[2] - OW, box[3] - OW)
        in_r = max(4, R - OW)
        grad = make_vertical_gradient(W, H, fill, fill_bottom)
        body_mask = rounded_mask(W, H, in_box, in_r, corners=corners)
        canvas.paste(grad, (0, 0), body_mask)

        # Bottom darker bevel lip
        bevel_h = max(OW, int((in_box[3] - in_box[1]) * 0.14))
        bevel_layer = Image.new("RGBA", (W, H), (0, 0, 0, 0))
        bd = ImageDraw.Draw(bevel_layer)
        bd.rectangle([in_box[0], in_box[3] - bevel_h, in_box[2], in_box[3]], fill=shade(fill_bottom, 0.78))
        canvas.alpha_composite(Image.composite(bevel_layer, Image.new("RGBA", (W, H), (0, 0, 0, 0)), body_mask))

        # Top glossy highlight pill
        gloss_pad_x = max(OW * 2, int(in_r * 0.65))
        gloss_top = in_box[1] + max(4, OW // 2)
        gloss_h = max(8, int((in_box[3] - in_box[1]) * 0.24))
        if in_box[2] - in_box[0] > gloss_pad_x * 2 + 16:
            gloss = Image.new("RGBA", (W, H), (0, 0, 0, 0))
            gd = ImageDraw.Draw(gloss)
            gd.rounded_rectangle(
                (in_box[0] + gloss_pad_x, gloss_top, in_box[2] - gloss_pad_x, gloss_top + gloss_h),
                radius=gloss_h // 2,
                fill=(highlight[0], highlight[1], highlight[2], 125),
            )
            canvas.alpha_composite(gloss)

        border_x = pad + radius + outline_w
        border_y = pad + min(radius, height // 4) + outline_w
        if kind == "tab":
            border = {"left": border_x, "bottom": pad + outline_w + 8, "right": border_x, "top": border_y}
        else:
            border = {"left": border_x, "bottom": border_y, "right": border_x, "top": border_y}

    elif kind in ("panel", "slot"):
        frame_thick = max(OW * 2, (26 if kind == "panel" else 16) * ss)
        d = ImageDraw.Draw(canvas)
        # Outer outline
        d.rounded_rectangle(box, radius=R, fill=outline)
        # Coloured frame border
        f_box = (box[0] + OW, box[1] + OW, box[2] - OW, box[3] - OW)
        f_r = max(4, R - OW)
        grad = make_vertical_gradient(W, H, fill, fill_bottom)
        canvas.paste(grad, (0, 0), rounded_mask(W, H, f_box, f_r))

        # Inner rim highlight
        rim_w = max(4, OW // 2)
        rim_box = (box[0] + frame_thick - rim_w, box[1] + frame_thick - rim_w, box[2] - frame_thick + rim_w, box[3] - frame_thick + rim_w)
        d.rounded_rectangle(rim_box, radius=max(4, R - frame_thick + rim_w), fill=highlight)

        # Clean open flat surface interior for UI text
        inner_box = (box[0] + frame_thick, box[1] + frame_thick, box[2] - frame_thick, box[3] - frame_thick)
        d.rounded_rectangle(inner_box, radius=max(4, R - frame_thick), fill=surface)

        bx = pad + max(radius, frame_thick // ss) + 4
        border = {"left": bx, "bottom": bx, "right": bx, "top": bx}

    else:  # progress-track
        d = ImageDraw.Draw(canvas)
        d.rounded_rectangle(box, radius=R, fill=outline)
        in_box = (box[0] + OW, box[1] + OW, box[2] - OW, box[3] - OW)
        in_r = max(4, R - OW)
        grad = make_vertical_gradient(W, H, shade(fill, 0.72), fill)
        canvas.paste(grad, (0, 0), rounded_mask(W, H, in_box, in_r))
        bx = pad + radius + outline_w
        by = pad + outline_w + 4
        border = {"left": bx, "bottom": by, "right": bx, "top": by}

    out_img = canvas.resize((width, height), Image.Resampling.LANCZOS)
    # Clamp border safely so stretchable center always remains
    max_bx = max(8, int(width * 0.42))
    max_by = max(8, int(height * 0.42))
    border = {
        "left": min(max_bx, max(8, int(border["left"]))),
        "bottom": min(max_by, max(8, int(border["bottom"]))),
        "right": min(max_bx, max(8, int(border["right"]))),
        "top": min(max_by, max(8, int(border["top"]))),
    }
    return out_img, border


def main() -> int:
    parser = argparse.ArgumentParser(description="Render 4x-supersampled native RGBA Unity 2D UI chrome (zero background).")
    parser.add_argument("--kind", choices=list(DEFAULT_SIZES.keys()), required=True)
    parser.add_argument("--output", required=True, help="Output RGBA PNG path")
    parser.add_argument("--size", default="", help="Canvas WxH (defaults per kind)")
    parser.add_argument("--fill", default="#42BF57", help="Primary top fill hex")
    parser.add_argument("--fill-bottom", default="", help="Optional bottom gradient hex")
    parser.add_argument("--outline", default="#1B3A1E", help="Outer cartoon outline hex")
    parser.add_argument("--highlight", default="#FFFFFF", help="Highlight/trim hex")
    parser.add_argument("--surface", default="#FCF7ED", help="Panel/slot interior hex")
    parser.add_argument("--pad", type=int, default=12, help="Transparent outer margin in px")
    parser.add_argument("--radius", type=int, default=0, help="Corner radius in px (0 = auto)")
    parser.add_argument("--outline-width", type=int, default=8, help="Outline thickness in px")
    parser.add_argument("--json-report", action="store_true")
    args = parser.parse_args()

    if args.size:
        parts = args.size.lower().split("x")
        w, h = int(parts[0]), int(parts[1])
    else:
        w, h = DEFAULT_SIZES[args.kind]

    fill = parse_hex(args.fill, (66, 191, 87, 255))
    fill_bottom = parse_hex(args.fill_bottom, shade(fill, 0.78)) if args.fill_bottom else shade(fill, 0.78)
    outline = parse_hex(args.outline, shade(fill, 0.32))
    highlight = parse_hex(args.highlight, (255, 255, 255, 255))
    surface = parse_hex(args.surface, (252, 247, 237, 255))

    radius = args.radius if args.radius > 0 else min(40, max(16, (min(w, h) - args.pad * 2) // 3))
    img, border = render_chrome(args.kind, w, h, fill, fill_bottom, outline, highlight, surface, args.pad, radius, args.outline_width)

    out_dir = os.path.dirname(os.path.abspath(args.output))
    if out_dir:
        os.makedirs(out_dir, exist_ok=True)
    img.save(args.output, format="PNG")

    report = {
        "output": os.path.abspath(args.output),
        "kind": args.kind,
        "output_size": [w, h],
        "native_transparent": True,
        "spriteBorder": border,
    }
    if args.json_report:
        print(json.dumps(report, indent=2))
    else:
        print(f"Rendered native RGBA {args.kind} -> {args.output} ({w}x{h})")
    return 0


if __name__ == "__main__":
    sys.exit(main())
