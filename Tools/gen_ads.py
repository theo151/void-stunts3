"""Animated billboard ads for the dusk city: 8 original, fictional brands, each an 8-frame sprite sheet (4×2 frames of 512×256).
Simple, bold, readable at a glance from a car doing 150 km/h. Run from anywhere: writes Assets/Resources/Textures/ad_*.png."""
import os, math
from PIL import Image, ImageDraw, ImageFont
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, "Assets", "Resources", "Textures"); F = os.path.join(ROOT, "Assets", "Resources", "Fonts")
FW, FH = 512, 256
def font(n, s): return ImageFont.truetype(os.path.join(F, n), s)
WIDE = lambda s: font("Michroma-Regular.ttf", s)
MONO = lambda s: font("IBMPlexMono-SemiBold.ttf", s)
INK, PAPER, PINK, VOLT, ORANGE, TEAL, RED, NIGHT = (24, 20, 28), (244, 238, 226), (255, 92, 150), (214, 255, 40), (255, 150, 60), (70, 240, 220), (235, 50, 50), (34, 20, 48)

def text(d, xy, s, f, fill, anchor="la"): d.text(xy, s, font=f, fill=fill, anchor=anchor)

def sheet(name, draw):
    im = Image.new("RGB", (FW * 4, FH * 2), INK)
    for k in range(8):
        fr = Image.new("RGB", (FW, FH), INK); d = ImageDraw.Draw(fr); draw(d, k, fr)
        d.rectangle([0, 0, FW - 1, FH - 1], outline=(0, 0, 0), width=6)
        im.paste(fr, ((k % 4) * FW, (k // 4) * FH))
    im.save(os.path.join(OUT, name)); print(name)

# 1 — LOFT hover cars: "GRAVITY · NOW OPTIONAL"; a car floats up and down, the word OPTIONAL blinks in
def loft(d, k, im):
    d.rectangle([0, 0, FW, FH], fill=(255, 170, 120))
    for i in range(6): d.ellipse([300 + i * 30 - 120, 200 - i * 6, 520 + i * 30, 330], fill=(255, 140 - i * 12, 110 - i * 8))
    y = 120 + math.sin(k / 8 * math.tau) * 26
    d.rounded_rectangle([320, y - 26, 470, y + 10], 14, fill=INK); d.rounded_rectangle([355, y - 46, 430, y - 20], 10, fill=INK)
    d.ellipse([340, y + 22, 450, y + 36], fill=(200, 110, 80))
    text(d, (28, 34), "GRAVITY", WIDE(48), INK)
    if k % 4 != 3: text(d, (30, 100), "NOW OPTIONAL", MONO(34), PAPER)
    text(d, (30, 200), "LOFT HOVER CO.", MONO(22), INK)
# 2 — noodle drone: "HOT IN 9 SECONDS OR IT'S FREE*" with a steaming bowl and a countdown
def noodle(d, k, im):
    d.rectangle([0, 0, FW, FH], fill=RED)
    d.pieslice([300, 70, 470, 240], 0, 180, fill=PAPER); d.rectangle([300, 150, 470, 156], fill=PAPER)
    for i in range(3):
        x = 335 + i * 45; ph = k / 8 * math.tau + i
        pts = [(x + math.sin(ph + t * .5) * 10, 140 - t * 10) for t in range(9)]
        d.line(pts, fill=(255, 220, 220), width=6)
    text(d, (26, 28), "SLURP", WIDE(56), PAPER)
    text(d, (28, 108), "HOT IN " + str(9 - k) + " SECONDS", MONO(28), PAPER)
    text(d, (28, 146), "OR IT'S FREE*", MONO(28), PAPER)
    text(d, (28, 212), "*IT IS NEVER FREE", MONO(16), (255, 190, 190))
# 3 — VOIDLINE insurance: "WE'VE SEEN HOW YOU DRIVE." an eye that blinks and follows
def insure(d, k, im):
    d.rectangle([0, 0, FW, FH], fill=NIGHT)
    blink = k == 5
    cx = 400 + math.sin(k / 8 * math.tau) * 18
    if blink: d.line([(330, 110), (470, 110)], fill=PAPER, width=8)
    else:
        d.ellipse([330, 60, 470, 160], fill=PAPER); d.ellipse([cx - 28, 82, cx + 28, 138], fill=PINK); d.ellipse([cx - 11, 99, cx + 11, 121], fill=INK)
    text(d, (28, 40), "WE'VE SEEN", WIDE(34), PAPER); text(d, (28, 92), "HOW YOU", WIDE(34), PAPER); text(d, (28, 144), "DRIVE.", WIDE(34), PINK)
    text(d, (28, 210), "VOIDLINE MUTUAL · INSURING THE UNINSURABLE", MONO(15), (190, 170, 210))
# 4 — SKYBREW: "WAKE UP. YOU'RE DOING 300." cup with speed lines
def coffee(d, k, im):
    d.rectangle([0, 0, FW, FH], fill=(250, 214, 150))
    off = (k * 22) % 88
    for i in range(5): y = 112 + i * 20; x0 = 448 + (off + i * 17) % 50; d.line([(x0, y), (x0 + 40, y)], fill=(210, 150, 90), width=5)
    d.rounded_rectangle([320, 100, 410, 210], 16, fill=INK); d.arc([392, 125, 440, 175], 270, 90, fill=INK, width=12)
    for i in range(2): x = 350 + i * 34; d.line([(x + math.sin(k + i) * 6, 90), (x - math.sin(k + i) * 6, 60)], fill=(150, 100, 60), width=6)
    text(d, (26, 30), "WAKE UP.", WIDE(42), INK); text(d, (28, 96), "YOU'RE DOING", MONO(28), INK)
    text(d, (28, 132), str(300 + (k % 4) * 7), WIDE(48), RED)
    text(d, (28, 212), "SKYBREW · COFFEE AT ALTITUDE", MONO(17), INK)
# 5 — ROBO-PUP: "SIT. STAY. HOVER." a robot dog bouncing
def pup(d, k, im):
    d.rectangle([0, 0, FW, FH], fill=TEAL)
    y = 150 - abs(math.sin(k / 8 * math.tau)) * 40
    d.rounded_rectangle([330, y - 40, 450, y], 18, fill=INK); d.rounded_rectangle([430, y - 70, 480, y - 26], 12, fill=INK)
    d.ellipse([452, y - 58, 464, y - 46], fill=VOLT)
    d.line([(334, y - 32), (300, y - 64 + (k % 2) * 16)], fill=INK, width=8)
    d.ellipse([340, 216, 440, 230], fill=(40, 170, 160))
    for i, w in enumerate(["SIT.", "STAY.", "HOVER."]):
        if i <= (k // 2) % 4: text(d, (28, 30 + i * 58), w, WIDE(42), INK)
    text(d, (30, 212), "ROBO-PUP 3000 · NO WALKS NEEDED", MONO(16), INK)
# 6 — wall-ride school: "LOST YOUR CAR? CHECK THE WALLS." a little car loops around a frame
def walls(d, k, im):
    d.rectangle([0, 0, FW, FH], fill=PAPER)
    d.rectangle([340, 34, 480, 174], outline=INK, width=10)
    path = [(340, 174), (480, 174), (480, 34), (340, 34)]; seg = (k / 8) * 4; i = int(seg) % 4; f = seg - int(seg)
    a, b = path[i], path[(i + 1) % 4]; x, y = a[0] + (b[0] - a[0]) * f, a[1] + (b[1] - a[1]) * f
    d.rounded_rectangle([x - 16, y - 16, x + 16, y + 16], 6, fill=RED)
    text(d, (24, 40), "LOST YOUR CAR?", MONO(26), INK); text(d, (24, 92), "CHECK THE", WIDE(30), INK); text(d, (24, 140), "WALLS.", WIDE(46), RED)
    text(d, (26, 214), "MAG-GRIP TYRES · STICK TO IT", MONO(16), INK)
# 7 — moon real estate: "ONLY 4 PLOTS LEFT" counting down, a flag on a moon
def moon(d, k, im):
    d.rectangle([0, 0, FW, FH], fill=NIGHT)
    for i in range(30): x = (i * 97) % FW; y = (i * 53) % FH; d.point((x, y), fill=PAPER if (i + k) % 3 else NIGHT)
    d.ellipse([370, 90, 500, 220], fill=(230, 226, 210)); d.ellipse([395, 125, 420, 150], fill=(200, 196, 180)); d.ellipse([450, 175, 480, 205], fill=(200, 196, 180))
    d.line([(435, 90), (435, 46)], fill=PAPER, width=4)
    if k % 2 == 0: d.polygon([(435, 46), (472, 56), (435, 66)], fill=PINK)
    left = [4, 4, 3, 3, 2, 2, 1, 4][k]
    text(d, (28, 34), "OWN THE MOON", WIDE(28), PAPER)
    text(d, (28, 104), "ONLY", MONO(26), PAPER); text(d, (108, 90), str(left), WIDE(52), PINK); text(d, (170, 104), "PLOTS LEFT", MONO(26), PAPER)
    text(d, (28, 212), "LUNAR LOTS · LOW GRAVITY, LOW FEES", MONO(16), (190, 170, 210))
# 8 — CLOUDS: "NOW IN PINK" clouds change colour
def clouds(d, k, im):
    t = k / 7; sky = tuple(int(a + (b - a) * t) for a, b in zip((120, 170, 230), (255, 150, 190)))
    d.rectangle([0, 0, FW, FH], fill=sky)
    cl = tuple(int(a + (b - a) * t) for a, b in zip((250, 250, 250), (255, 120, 170)))
    for cx, cy, r in [(360, 120, 46), (410, 100, 58), (465, 125, 44), (300, 140, 34)]: d.ellipse([cx - r, cy - r, cx + r, cy + r], fill=cl)
    d.rectangle([270, 140, 500, 170], fill=cl)
    text(d, (26, 36), "CLOUDS™", WIDE(46), INK); text(d, (28, 112), "NOW IN PINK.", MONO(30), INK)
    text(d, (28, 212), "WEATHERWORKS · SKIES BY SUBSCRIPTION", MONO(16), INK)

ADS = [("ad_loft.png", loft), ("ad_slurp.png", noodle), ("ad_mutual.png", insure), ("ad_skybrew.png", coffee),
       ("ad_robopup.png", pup), ("ad_walls.png", walls), ("ad_moon.png", moon), ("ad_clouds.png", clouds)]
if __name__ == "__main__":
    for n, f in ADS: sheet(n, f)
