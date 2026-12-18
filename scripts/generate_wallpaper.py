"""Build the local-only Assets/Wallpaper.jpg from the Windows 11 lock-screen image.

The output file is ignored by Git and must not be redistributed. If it is absent,
the app builds and runs with a solid blue fallback background.

Source file: %WINDIR%\\Web\\Screen\\img100.jpg (3840x2160, Microsoft / Six N. Five,
SHA-256 61643221d2f14be9e180e507d98abea29eebfb7472797342ec3e25073b7e4cad).
The Windows 11 sign-in screen shows this lock-screen image blurred and tinted.
This script reproduces that treatment at 1920x1080 and applies a smooth tone
correction so the result matches the supplied reference capture.
The source is a Microsoft copyrighted asset from the licensed Windows installation;
do not redistribute it as a standalone asset.

Requires: Pillow and numpy (development only; the app itself has no Python dependency).
"""
from pathlib import Path
import numpy as np
from PIL import Image, ImageFilter

SRC = Path(r"C:\Windows\Web\Screen\img100.jpg")
OUT = Path(__file__).resolve().parent.parent / "src" / "DualStage.Login" / "Assets" / "Wallpaper.jpg"
W, H = 1920, 1080

# Stage 1: crop, blur and tint fitted against the reference capture.
ZOOM = 1.06
OFFSET_X = 0.09
OFFSET_Y = -0.09
BLUR_WIDTH_FRACTION = 9.0 / 270.0  # blur sigma relative to image width
TINT = (
    (0.05, 1.4),       # red   = p * src + q
    (1.025, 30.45),    # green = p * src + q
    (1.079, -21.0),    # blue  = p * src + q
)

# Stage 2: smooth per-channel tone correction (camera exposure/vignette of the reference).
# Model: out = c0*I + c1*I*X + c2*I*Y + sum(c3..c12 * [1, X, Y, X^2, XY, Y^2, X^3, X^2Y, XY^2, Y^3])
TONE_COEFS = (
    (0.4679, -0.4052, -0.0461, -1.1423, 10.5501, 3.3382, -22.0986, -19.0205, -0.718, 14.9887, 13.4192, 9.8984, -1.4356),
    (-0.0223, 0.7053, 0.6769, 77.7657, 106.6218, 0.8194, -188.6554, -163.502, -59.2064, -2.4615, 121.9696, 52.7375, -2.0784),
    (-0.2297, 1.2955, 0.7288, 251.168, -11.6153, -104.326, -440.5404, -277.08, -96.4384, 135.1449, 279.6558, 254.021, -4.2367),
)

src = Image.open(SRC).convert("RGB")
SW, SH = src.size
target = W / H
cw, ch = SW / ZOOM, SH / ZOOM
if cw / ch > target:
    cw = ch * target
else:
    ch = cw / target
ex, ey = SW - cw, SH - ch
x0 = min(max(ex / 2 + OFFSET_X * ex, 0), SW - cw)
y0 = min(max(ey / 2 + OFFSET_Y * ey, 0), SH - ch)
crop = src.crop((int(x0), int(y0), int(x0 + cw), int(y0 + ch)))
bg = crop.resize((W, H), Image.LANCZOS)
bg = bg.filter(ImageFilter.GaussianBlur(W * BLUR_WIDTH_FRACTION))

arr = np.asarray(bg).astype(float)
tinted = np.empty_like(arr)
for c, (p, q) in enumerate(TINT):
    tinted[:, :, c] = p * arr[:, :, c] + q

yy, xx = np.mgrid[0:H, 0:W]
X = xx / (W - 1)
Y = yy / (H - 1)
poly = np.stack([np.ones_like(X), X, Y, X * X, X * Y, Y * Y, X ** 3, X * X * Y, X * Y * Y, Y ** 3], axis=-1)
out = np.empty_like(tinted)
for c in range(3):
    p = TONE_COEFS[c]
    o = tinted[:, :, c]
    val = p[0] * o + p[1] * o * X + p[2] * o * Y
    for i in range(10):
        val = val + p[3 + i] * poly[:, :, i]
    out[:, :, c] = val
out = np.clip(out, 0, 255).astype(np.uint8)
Image.fromarray(out).save(OUT, quality=92, optimize=True)
print(f"Wrote {OUT} ({OUT.stat().st_size} bytes)")
