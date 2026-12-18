"""
Generates the placeholder-free original sprites and sound effects used by the
Car Racing Challenge project (no third-party assets are used).
Run from the project root:  python Tools/generate_assets.py
Requires: pillow, numpy
"""
import os, wave, math
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets")
SS = 4  # supersampling factor


def save(img, rel):
    path = os.path.join(ROOT, "Sprites", rel)
    os.makedirs(os.path.dirname(path), exist_ok=True)
    img.save(path)
    print("wrote", rel)


def down(img, size):
    return img.resize(size, Image.LANCZOS)


# ---------------------------------------------------------------- car
def make_car(body=(205, 30, 40), name="Cars/PlayerCar.png", roof=(178, 22, 34)):
    w, h = 110, 220
    im = Image.new("RGBA", (w * SS, h * SS), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    s = SS
    # wheels
    for (x0, y0) in [(2, 34), (92, 34), (2, 148), (92, 148)]:
        d.rounded_rectangle([x0 * s, y0 * s, (x0 + 16) * s, (y0 + 38) * s], 6 * s, fill=(20, 20, 22, 255))
    # body
    d.rounded_rectangle([12 * s, 4 * s, 98 * s, 216 * s], 34 * s, fill=body + (255,))
    # darker lower body edge
    d.rounded_rectangle([12 * s, 4 * s, 98 * s, 216 * s], 34 * s, outline=(110, 10, 20, 255), width=3 * s)
    # racing stripes
    d.rectangle([48 * s, 8 * s, 56 * s, 80 * s], fill=(245, 245, 245, 255))
    d.rectangle([54 * s, 8 * s, 62 * s, 80 * s], fill=(245, 245, 245, 255))
    d.rectangle([48 * s, 150 * s, 62 * s, 208 * s], fill=(245, 245, 245, 255))
    # cabin glass
    d.rounded_rectangle([24 * s, 78 * s, 86 * s, 152 * s], 18 * s, fill=(28, 38, 66, 255))
    # roof
    d.rounded_rectangle([30 * s, 96 * s, 80 * s, 134 * s], 12 * s, fill=roof + (255,))
    # windscreen highlight
    d.polygon([(30 * s, 84 * s), (56 * s, 84 * s), (46 * s, 94 * s), (30 * s, 94 * s)], fill=(90, 120, 170, 255))
    # headlights
    d.ellipse([20 * s, 8 * s, 40 * s, 26 * s], fill=(255, 245, 160, 255))
    d.ellipse([70 * s, 8 * s, 90 * s, 26 * s], fill=(255, 245, 160, 255))
    # tail lights + spoiler
    d.rounded_rectangle([18 * s, 198 * s, 38 * s, 210 * s], 4 * s, fill=(255, 110, 40, 255))
    d.rounded_rectangle([72 * s, 198 * s, 92 * s, 210 * s], 4 * s, fill=(255, 110, 40, 255))
    d.rounded_rectangle([20 * s, 206 * s, 90 * s, 216 * s], 3 * s, fill=(25, 25, 28, 255))
    # mirrors
    d.ellipse([6 * s, 88 * s, 18 * s, 100 * s], fill=body + (255,))
    d.ellipse([92 * s, 88 * s, 104 * s, 100 * s], fill=body + (255,))
    save(down(im, (w, h)), name)


def make_flame():
    w, h = 60, 100
    im = Image.new("RGBA", (w * SS, h * SS), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    s = SS
    d.polygon([(6 * s, 0), (54 * s, 0), (30 * s, 100 * s)], fill=(255, 120, 20, 230))
    d.polygon([(14 * s, 0), (46 * s, 0), (30 * s, 72 * s)], fill=(255, 205, 60, 240))
    d.polygon([(21 * s, 0), (39 * s, 0), (30 * s, 44 * s)], fill=(120, 190, 255, 255))
    im = im.filter(ImageFilter.GaussianBlur(1.5 * s))
    save(down(im, (w, h)), "Effects/NitroFlame.png")


# ---------------------------------------------------------------- pickups / props
def make_coin():
    n = 64
    im = Image.new("RGBA", (n * SS, n * SS), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    s = SS
    d.ellipse([2 * s, 2 * s, 62 * s, 62 * s], fill=(170, 110, 5, 255))
    d.ellipse([5 * s, 5 * s, 59 * s, 59 * s], fill=(255, 200, 30, 255))
    d.ellipse([12 * s, 12 * s, 52 * s, 52 * s], outline=(205, 140, 10, 255), width=3 * s)
    d.ellipse([16 * s, 14 * s, 30 * s, 24 * s], fill=(255, 240, 150, 200))
    d.rectangle([29 * s, 18 * s, 35 * s, 46 * s], fill=(205, 140, 10, 255))
    save(down(im, (n, n)), "Environment/Coin.png")


def make_nitro_pickup():
    n = 80
    im = Image.new("RGBA", (n * SS, n * SS), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    s = SS
    d.ellipse([2 * s, 2 * s, 78 * s, 78 * s], fill=(255, 255, 255, 255))
    d.ellipse([6 * s, 6 * s, 74 * s, 74 * s], fill=(25, 110, 235, 255))
    d.polygon([(46 * s, 10 * s), (24 * s, 44 * s), (38 * s, 44 * s), (32 * s, 70 * s), (58 * s, 34 * s), (43 * s, 34 * s)],
              fill=(255, 235, 70, 255))
    save(down(im, (n, n)), "Environment/NitroPickup.png")


def make_cone():
    n = 56
    im = Image.new("RGBA", (n * SS, n * SS), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    s = SS
    d.rounded_rectangle([4 * s, 4 * s, 52 * s, 52 * s], 6 * s, fill=(35, 35, 38, 255))
    d.ellipse([9 * s, 9 * s, 47 * s, 47 * s], fill=(255, 115, 15, 255))
    d.ellipse([16 * s, 16 * s, 40 * s, 40 * s], fill=(255, 255, 255, 255))
    d.ellipse([21 * s, 21 * s, 35 * s, 35 * s], fill=(255, 115, 15, 255))
    save(down(im, (n, n)), "Environment/TrafficCone.png")


def make_barrier():
    w, h = 160, 48
    im = Image.new("RGBA", (w * SS, h * SS), (0, 0, 0, 0))
    stripes = Image.new("RGBA", im.size, (240, 240, 240, 255))
    d = ImageDraw.Draw(stripes)
    step = 28 * SS
    for i in range(-2, 12):
        x = i * step
        d.polygon([(x, 0), (x + step // 2, 0), (x + step // 2 - 20 * SS, h * SS), (x - 20 * SS, h * SS)],
                  fill=(210, 30, 35, 255))
    mask = Image.new("L", im.size, 0)
    ImageDraw.Draw(mask).rounded_rectangle([4 * SS, 4 * SS, (w - 4) * SS, (h - 4) * SS], 8 * SS, fill=255)
    im.paste(stripes, (0, 0), mask)
    d2 = ImageDraw.Draw(im)
    d2.rounded_rectangle([4 * SS, 4 * SS, (w - 4) * SS, (h - 4) * SS], 8 * SS, outline=(60, 60, 65, 255), width=3 * SS)
    save(down(im, (w, h)), "Environment/RoadBarrier.png")


def make_circle():
    n = 128
    yy, xx = np.mgrid[0:n, 0:n]
    dist = np.sqrt((xx + 0.5 - n / 2) ** 2 + (yy + 0.5 - n / 2) ** 2)
    a = np.clip((n / 2 - dist) / 1.5, 0, 1)
    arr = np.zeros((n, n, 4), dtype=np.uint8)
    arr[..., :3] = 255
    arr[..., 3] = (a * 255).astype(np.uint8)
    save(Image.fromarray(arr, "RGBA"), "Environment/Circle.png")


def make_white():
    save(Image.new("RGBA", (4, 4), (255, 255, 255, 255)), "UI/White.png")


# ---------------------------------------------------------------- menu background
def make_menu_bg():
    big = 2800
    im = Image.new("RGB", (big, big), (36, 120, 48))
    d = ImageDraw.Draw(im)
    for i in range(0, big, 200):  # grass stripes
        if (i // 200) % 2 == 0:
            d.rectangle([0, i, big, i + 200], fill=(32, 110, 44))
    cy = big // 2
    rh = 560
    kb = 30
    # kerbs
    for x in range(0, big, 60):
        col = (210, 30, 35) if (x // 60) % 2 == 0 else (245, 245, 245)
        d.rectangle([x, cy - rh // 2 - kb, x + 60, cy - rh // 2], fill=col)
        d.rectangle([x, cy + rh // 2, x + 60, cy + rh // 2 + kb], fill=col)
    d.rectangle([0, cy - rh // 2, big, cy + rh // 2], fill=(48, 48, 54))
    d.rectangle([0, cy - rh // 2 + 26, big, cy - rh // 2 + 38], fill=(240, 240, 240))
    d.rectangle([0, cy + rh // 2 - 38, big, cy + rh // 2 - 26], fill=(240, 240, 240))
    for x in range(0, big, 160):
        d.rectangle([x, cy - 6, x + 90, cy + 6], fill=(255, 210, 40))
    # start/finish checker
    sx = 1500
    for r in range(2):
        for c in range(14):
            col = (255, 255, 255) if (r + c) % 2 == 0 else (15, 15, 15)
            d.rectangle([sx + r * 40, cy - rh // 2 + 40 + c * 34, sx + r * 40 + 40, cy - rh // 2 + 74 + c * 34], fill=col)
    # cars
    car_red = Image.open(os.path.join(ROOT, "Sprites", "Cars/PlayerCar.png")).convert("RGBA")
    car_blue = Image.open(os.path.join(ROOT, "Sprites", "Cars/RivalCar.png")).convert("RGBA")
    for img, x, y in [(car_red, 1100, cy - 130), (car_blue, 800, cy + 60), (car_blue, 420, cy - 150)]:
        c = img.resize((int(img.width * 2.0), int(img.height * 2.0)), Image.LANCZOS).rotate(-90, expand=True)
        shadow = Image.new("RGBA", c.size, (0, 0, 0, 0))
        shadow.paste((0, 0, 0, 90), mask=c.split()[3])
        im.paste(shadow, (x + 14, y + 14), shadow)
        im.paste(c, (x, y), c)
    im = im.rotate(14, resample=Image.BICUBIC)
    left, top = (big - 1920) // 2, (big - 1080) // 2
    im = im.crop((left, top, left + 1920, top + 1080))
    arr = np.asarray(im).astype(np.float32)
    yy, xx = np.mgrid[0:1080, 0:1920]
    v = 1 - 0.55 * (((xx - 960) / 960) ** 2 + ((yy - 540) / 540) ** 2) / 2
    arr *= np.clip(v, 0.3, 1)[..., None]
    save(Image.fromarray(arr.clip(0, 255).astype(np.uint8)), "UI/MenuBackground.png")


# ---------------------------------------------------------------- audio
SR = 44100


def write_wav(rel, data):
    data = np.clip(data, -1, 1)
    pcm = (data * 32767).astype(np.int16)
    path = os.path.join(ROOT, rel)
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with wave.open(path, "wb") as f:
        f.setnchannels(1)
        f.setsampwidth(2)
        f.setframerate(SR)
        f.writeframes(pcm.tobytes())
    print("wrote", rel)


def tt(dur):
    return np.arange(int(SR * dur)) / SR


def lowpass(x, k):
    return np.convolve(x, np.ones(k) / k, mode="same")


def make_audio():
    rng = np.random.default_rng(3)
    # engine loop (integer number of cycles -> seamless loop)
    t = tt(1.0)
    f = 55.0
    eng = sum((1.0 / h) * np.sin(2 * np.pi * f * h * t) for h in range(1, 8))
    eng *= 0.75 + 0.25 * np.sin(2 * np.pi * 27.5 * t)
    eng = eng / np.max(np.abs(eng)) * 0.55
    write_wav("Audio/EngineLoop.wav", eng)
    # collision
    t = tt(0.5)
    noise = lowpass(rng.standard_normal(len(t)), 6)
    col = noise * np.exp(-t * 14) * 1.2 + np.sin(2 * np.pi * 85 * t) * np.exp(-t * 9) * 0.9
    write_wav("Audio/Collision.wav", col / np.max(np.abs(col)) * 0.9)
    # coin
    t = tt(0.4)
    c = np.where(t < 0.09, np.sin(2 * np.pi * 988 * t), np.sin(2 * np.pi * 1319 * t)) * np.exp(-t * 7)
    c += 0.3 * np.sin(2 * np.pi * 1976 * t) * np.exp(-t * 9)
    write_wav("Audio/Coin.wav", c / np.max(np.abs(c)) * 0.8)
    # nitro whoosh
    t = tt(0.9)
    sweep = np.sin(2 * np.pi * np.cumsum(180 + 1300 * (t / 0.9) ** 1.6) / SR)
    nz = lowpass(rng.standard_normal(len(t)), 4)
    env = np.minimum(t / 0.12, 1) * np.exp(-np.maximum(t - 0.35, 0) * 3.5)
    n = (0.6 * sweep + 0.7 * nz) * env
    write_wav("Audio/Nitro.wav", n / np.max(np.abs(n)) * 0.8)
    # button click
    t = tt(0.12)
    b = np.sin(2 * np.pi * (700 + 1500 * t) * t) * np.exp(-t * 30)
    write_wav("Audio/ButtonClick.wav", b / np.max(np.abs(b)) * 0.8)
    # victory fanfare
    notes = [523.25, 659.25, 783.99, 1046.5]
    out = np.zeros(int(SR * 1.9))
    for i, fr in enumerate(notes):
        t = tt(0.5)
        s = (np.sin(2 * np.pi * fr * t) + 0.4 * np.sin(2 * np.pi * fr * 2 * t)) * np.exp(-t * 3)
        st = int(i * 0.17 * SR)
        out[st:st + len(s)] += s * 0.6
    t = tt(1.1)
    chord = sum(np.sin(2 * np.pi * fr * t) for fr in (523.25, 659.25, 783.99, 1046.5)) * np.exp(-t * 2.2) * 0.25
    st = int(0.75 * SR)
    out[st:st + len(chord)] += chord
    write_wav("Audio/Victory.wav", out / np.max(np.abs(out)) * 0.85)
    # game over
    out = np.zeros(int(SR * 1.5))
    for i, fr in enumerate([392.0, 329.63, 261.63, 196.0]):
        t = tt(0.55)
        s = (2 / np.pi) * np.arcsin(np.sin(2 * np.pi * fr * t)) * np.exp(-t * 3.2)
        st = int(i * 0.28 * SR)
        out[st:st + len(s)] += s
    write_wav("Audio/GameOver.wav", out / np.max(np.abs(out)) * 0.85)
    # countdown beeps
    t = tt(0.18)
    write_wav("Audio/CountdownBeep.wav", np.sin(2 * np.pi * 620 * t) * np.exp(-t * 8) * 0.8)
    t = tt(0.45)
    write_wav("Audio/CountdownGo.wav", np.sin(2 * np.pi * 930 * t) * np.exp(-t * 5) * 0.85)


if __name__ == "__main__":
    make_car()
    make_car((30, 90, 210), "Cars/RivalCar.png", (20, 60, 160))
    make_flame()
    make_coin()
    make_nitro_pickup()
    make_cone()
    make_barrier()
    make_circle()
    make_white()
    make_menu_bg()
    make_audio()
