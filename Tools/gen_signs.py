"""Weathered red/white signage for the DUSK city and the VOID LINE track (original graphics, Michroma / IBM Plex Mono)."""
import os, random
from PIL import Image, ImageDraw, ImageFont
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, "Assets", "Resources", "Textures"); F = os.path.join(ROOT, "Assets", "Resources", "Fonts")
RED, PAPER, INK = (176, 46, 38), (236, 230, 218), (34, 32, 34)
def font(n, s): return ImageFont.truetype(os.path.join(F, n), s)
def weather(im, seed, k=9000, drips=60):
    px = im.load(); r = random.Random(seed); W, H = im.size
    for _ in range(k):
        x, y = r.randrange(W), r.randrange(H); c = px[x, y]; f = r.uniform(.55, .9); px[x, y] = tuple(int(v * f) for v in c)
    for _ in range(drips):
        x = r.randrange(W); y0 = r.randrange(H)
        for y in range(y0, min(H, y0 + r.randrange(40, 300))): c = px[x, y]; px[x, y] = tuple(int(v * .74) for v in c)
    return im
def stripe(name, big, small, seed):
    im = Image.new("RGB", (512, 1024), RED); d = ImageDraw.Draw(im)
    for k in range(-3, 6): d.arc([-700 + k * 70, 380 + k * 70, 600 - k * 70, 1700 - k * 70], 180, 300, fill=PAPER, width=26)
    d.text((40, 60), big, font=font("Michroma-Regular.ttf", 210 if len(big) < 3 else 150), fill=PAPER)
    d.text((48, 300), small, font=font("IBMPlexMono-SemiBold.ttf", 40), fill=PAPER)
    weather(im, seed).save(os.path.join(OUT, name))
def emblem(name, seed):
    im = Image.new("RGB", (1024, 1024), PAPER); d = ImageDraw.Draw(im)
    d.ellipse([140, 140, 884, 884], fill=RED)
    for k in range(3): d.polygon([(300 + k * 140, 800), (420 + k * 140, 800), (700 + k * 60, 230), (580 + k * 60, 230)], fill=PAPER)
    d.text((150, 905), "VOID / SECTOR 07", font=font("IBMPlexMono-SemiBold.ttf", 52), fill=INK)
    weather(im, seed, 30000, 30).save(os.path.join(OUT, name))
def banner(name, word, seed):  # wide horizontal banner for bridges and the start gantry
    im = Image.new("RGB", (2048, 256), PAPER); d = ImageDraw.Draw(im)
    for k in range(14): d.polygon([(1500 + k * 40, 256), (1530 + k * 40, 256), (1630 + k * 40, 0), (1600 + k * 40, 0)], fill=RED)
    d.rectangle([0, 0, 2048, 18], fill=RED); d.rectangle([0, 238, 2048, 256], fill=RED)
    d.text((60, 52), word, font=font("Michroma-Regular.ttf", 120), fill=INK)
    weather(im, seed, 40000, 80).save(os.path.join(OUT, name))
stripe("sign_07.png", "07", "SECTOR · VOID LINE", 1); stripe("sign_239.png", "239", "EXIT · RING ROAD", 2)
emblem("sign_emblem.png", 3); banner("banner_voidline.png", "VOID LINE", 4); banner("banner_sector.png", "SECTOR 07", 5)
print("signs ok")
