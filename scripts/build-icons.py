#!/usr/bin/env python3
"""Draw the app icons of both apps from one definition of the logo. Needs Inkscape and Pillow."""
import io
import math
import pathlib
import subprocess
import tempfile

from PIL import Image

ROOT = pathlib.Path(__file__).resolve().parent.parent
BRAND = ROOT / "docs/brand"
ANDROID = ROOT / "mobile_app/android/app/src/main/res"
SIZE = 1254  # The logo was designed on a square of this size.
SAND, INK, BOARD, SAGE, ROSE, AMBER = "#DDD3BF", "#262824", "#E1E3DB", "#ABAA8C", "#D0A898", "#D8A878"


def ring() -> str:
    def point(degrees: float) -> str:
        angle = math.radians(degrees)
        return f"{626 + 447 * math.cos(angle):.1f} {627 + 447 * math.sin(angle):.1f}"

    arcs = "".join(
        f'<path d="M{point(start)} A447 447 0 {int(end - start > 180)} 1 {point(end)}"/>'
        for start, end in ((-33.1, 137.2), (148.8, 314.7))
    )
    return (
        f'<g fill="none" stroke="{INK}" stroke-width="21">{arcs}</g>'
        f'<circle cx="960" cy="352" r="26" fill="{ROSE}"/><circle cx="280" cy="888" r="22" fill="{INK}"/>'
    )


EASEL = f"""
<g fill="none" stroke="{INK}" stroke-linecap="round">
<path d="M626.500 369 V410" stroke-width="33"/><path d="M627 760 V933" stroke-width="24"/>
<path d="M558 765 L490 936 M691 765 L764 936" stroke-width="18"/><path d="M524 864 H730" stroke-width="16"/></g>
<rect x="333" y="414" width="588" height="342" rx="39" fill="{BOARD}" stroke="{INK}" stroke-width="22"/>
<circle cx="491" cy="584" r="84" fill="{SAGE}"/>
<path d="M620.500 546 H837 M620.500 615 H767" stroke="{INK}" stroke-width="21" stroke-linecap="round"/>
<rect x="779.500" y="673.500" width="102" height="252" rx="51" fill="{SAGE}" stroke="{INK}" stroke-width="17"/>
<g stroke-width="8" stroke-linejoin="round"><path d="M831.500 724 L850 752 H813 Z" fill="{AMBER}" stroke="{AMBER}"/>
<path d="M831.500 814 L850 787 H813 Z" fill="{INK}" stroke="{INK}"/></g>"""

# Below 64 pixels the ring, the lines and the arrows would only blur.
SIMPLE = f"""
<g fill="none" stroke="{INK}" stroke-linecap="round" stroke-width="80">
<path d="M480 820 L400 1050 M720 820 L800 1050"/></g>
<rect x="150" y="230" width="900" height="590" rx="90" fill="{BOARD}" stroke="{INK}" stroke-width="84"/>
<circle cx="450" cy="525" r="140" fill="{SAGE}"/>
<rect x="810" y="560" width="270" height="520" rx="135" fill="{AMBER}" stroke="{INK}" stroke-width="76"/>"""


def svg(content: str, corner: int | None = 0, scale: float = 1) -> str:
    """`corner` rounds the sand background; None leaves it out."""
    back = "" if corner is None else f'<rect width="{SIZE}" height="{SIZE}" rx="{corner}" fill="{SAND}"/>'
    shift = SIZE / 2 * (1 - scale)
    return (
        f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {SIZE} {SIZE}">{back}'
        f'<g transform="translate({shift:.1f} {shift:.1f}) scale({scale})">{content}</g></svg>\n'
    )


def render(source: str, size: int) -> Image.Image:
    with tempfile.TemporaryDirectory() as folder:
        drawing, picture = pathlib.Path(folder, "in.svg"), pathlib.Path(folder, "out.png")
        drawing.write_text(source, encoding="utf-8")
        subprocess.run(
            ["inkscape", str(drawing), "-w", str(size), "-h", str(size), "-o", str(picture)],
            check=True, capture_output=True,
        )
        return Image.open(io.BytesIO(picture.read_bytes())).convert("RGBA")


def save(image: Image.Image, path: pathlib.Path) -> None:
    path.parent.mkdir(parents=True, exist_ok=True)
    image.save(path, optimize=True)


def main() -> None:
    BRAND.mkdir(parents=True, exist_ok=True)
    logo = ring() + EASEL
    rounded, simple = svg(logo, 230), svg(SIMPLE, 230)
    (BRAND / "logo.svg").write_text(svg(logo), encoding="utf-8")
    (BRAND / "logo-small.svg").write_text(simple, encoding="utf-8")

    # Large master pictures are scaled down, which keeps thin lines even.
    large, small = render(rounded, 1024), render(simple, 1024)

    def at(size: int) -> Image.Image:
        return (small if size < 64 else large).resize((size, size), Image.Resampling.LANCZOS)

    save(at(384), ROOT / "mobile_app/assets/images/logo.png")
    # The window shows it at about 40 pixels, more on sharp screens.
    save(small.resize((192, 192), Image.Resampling.LANCZOS), ROOT / "desktop_companion/src/DeckRelay.Desktop/Logo.png")
    sizes = [16, 20, 24, 32, 40, 48, 64, 128, 256]
    frames = [at(size) for size in sizes]
    frames[-1].save(
        ROOT / "desktop_companion/src/DeckRelay.Desktop/DeckRelay.ico",
        sizes=[(size, size) for size in sizes], append_images=frames[:-1],
    )

    # Android shows the middle 72 of 108 units and may cut that to a circle of 66.
    front = render(svg(logo, None, 0.80), 432)
    for name, density in (("mdpi", 1), ("hdpi", 1.5), ("xhdpi", 2), ("xxhdpi", 3), ("xxxhdpi", 4)):
        folder = ANDROID / f"mipmap-{name}"
        save(at(int(48 * density)), folder / "ic_launcher.png")
        edge = int(108 * density)
        save(front.resize((edge, edge), Image.Resampling.LANCZOS), folder / "ic_launcher_foreground.png")


if __name__ == "__main__":
    main()
