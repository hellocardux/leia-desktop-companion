"""Rebuild the atlas and transparent cels from the supplied, irregular sheet."""
import json
import math
from pathlib import Path
import wave
import struct
from PIL import Image, ImageDraw, ImageFilter

ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "Assets"
CELS = ROOT / "art" / "frames"
SIZE = (188, 152)
ANCHOR = (94, 135)
ROWS = [
    ("loaf", 1, 167, [0,147,288,427,562,702,841,981,1122], "Right"),
    ("walk", 169, 313, [0,201,390,571,760,941,1122], "Left"),
    ("run", 315, 451, [0,174,336,499,662,823,978,1122], "Left"),
    ("sit", 453, 605, [0,147,305,455,607,742,865,991,1122], "Left"),
    ("sleep", 607, 751, [0,155,308,465,618,778,954,1122], "Left"),
    ("jump", 753, 903, [0,143,283,423,564,714,854,990,1122], "Right"),
    ("play", 905, 1049, [0,157,315,464,624,789,957,1122], "Right"),
    ("stretch", 1051, 1217, [0,143,295,442,578,707,840,973,1122], "Right"),
    ("groom", 1219, 1401, [0,151,291,427,562,696,840,981,1122], "Right"),
]


def isolate(cell):
    """Keep the main dark outline, then recover adjacent colored edge pixels."""
    w, h = cell.size
    rgb = list(cell.getdata())
    allowed = bytearray(min(p) < 126 and max(p) < 227 for p in rgb)
    best = []
    for seed, enabled in enumerate(allowed):
        if not enabled:
            continue
        allowed[seed] = 0
        component = [seed]
        for i in component:
            x = i % w
            for n in (i-w, i+w, i-1 if x else -1, i+1 if x < w-1 else -1):
                if 0 <= n < len(allowed) and allowed[n]:
                    allowed[n] = 0
                    component.append(n)
        if len(component) > len(best):
            best = component
    if len(best) < 1000:
        raise ValueError("Unexpected sprite silhouette")
    outline = Image.new("L", cell.size)
    opacity = bytearray(w*h)
    for i in best:
        opacity[i] = 255
    # Pale muzzle pixels can connect to the exterior through the whiskers.
    # Restore them only where the dark silhouette brackets them in both axes.
    solid = bytes(opacity)
    for i, p in enumerate(rgb):
        x, y = i%w, i//w
        if solid[i] or p[2] >= 238 or not (14 <= x < w-14 and 14 <= y < h-14):
            continue
        if all(any(solid[i+d*n] for n in range(1,15)) for d in (-1,1,-w,w)):
            opacity[i] = 255
    outline.frombytes(bytes(opacity))
    nearby = outline.filter(ImageFilter.MaxFilter(5))
    for i, (p, close) in enumerate(zip(rgb, nearby.getdata())):
        r, g, b = p
        if close and (max(p) < 208 or (b < 171 and r-b > 43 and g-b > 16)):
            opacity[i] = 255
    # Fill small internal highlights cut out by the outline threshold.
    seen = bytearray(w*h)
    for seed, alpha in enumerate(opacity):
        if alpha or seen[seed]:
            continue
        seen[seed] = 1
        hole = [seed]
        touches_edge = False
        for i in hole:
            x = i % w
            touches_edge |= x == 0 or x == w-1 or i < w or i >= w*(h-1)
            for n in (i-w, i+w, i-1 if x else -1, i+1 if x < w-1 else -1):
                if 0 <= n < len(seen) and not seen[n] and not opacity[n]:
                    seen[n] = 1
                    hole.append(n)
        if not touches_edge and (len(hole) < 125 or sum(rgb[i][2] < 211 for i in hole) > len(hole)*.45):
            for i in hole:
                opacity[i] = 255
    outline.frombytes(bytes(opacity))
    out = Image.new("RGBA", cell.size)
    cell.putalpha(outline)
    out.paste(cell, mask=outline)
    return out


def align(sprite, lift=0):
    bbox = sprite.getbbox()
    crop = sprite.crop(bbox)
    out = Image.new("RGBA", SIZE)
    out.paste(crop, (ANCHOR[0]-crop.width//2, ANCHOR[1]-crop.height-lift))
    return out


def wave_file(name, seconds, sample):
    rate = 22050
    with wave.open(str(ASSETS / (name + ".wav")), "wb") as file:
        file.setparams((1, 2, rate, 0, "NONE", "not compressed"))
        audio = [int(32767 * sample(n/rate, seconds)) for n in range(round(rate*seconds))]
        file.writeframes(struct.pack("<" + "h"*len(audio), *audio))


def main():
    CELS.mkdir(parents=True, exist_ok=True)
    ASSETS.mkdir(exist_ok=True)
    sheet = Image.open(ROOT / "art" / "leia-original.png").convert("RGB")
    frames = {}
    for row, y0, y1, edges, _ in ROWS:
        for index, (left, right) in enumerate(zip(edges, edges[1:]), 1):
            cell = sheet.crop((left+3, y0+3, right-3, y1-3))
            lift = 0
            if row == "run":
                lift = [0, 0, 15, 29, 1, 0, 0][index-1]
            if row == "jump":
                lift = [0, 0, 0, 29, 45, 0, 0, 0][index-1]
            frames[row+str(index)] = align(isolate(cell), lift)

    def pose(key, base, painter):
        cel = frames[base].copy()
        painter(ImageDraw.Draw(cel), cel.getbbox())
        frames[key] = cel

    ink, dark, pink = "#211615", "#542e31", "#d88c85"
    def yawn(draw, box):
        x, y = box[0]+34, box[1]+47
        draw.polygon([(x-8,y-1),(x+8,y-1),(x+8,y+7),(x+4,y+12),(x-4,y+12),(x-8,y+7)], fill=ink)
        draw.rectangle((x-5,y+1,x+5,y+6), fill=dark)
        draw.rectangle((x-3,y+7,x+3,y+9), fill=pink)
    pose("yawn1", "loaf3", yawn)

    def annoyed(draw, box):
        x,y = box[0],box[1]
        draw.line([(x+14,y+35),(x+21,y+37),(x+26,y+40)], fill=ink, width=3)
        draw.line([(x+37,y+40),(x+44,y+36),(x+50,y+33)], fill=ink, width=3)
    pose("annoyed1", "loaf1", annoyed)

    belly = frames["sleep6"].crop(frames["sleep6"].getbbox())
    belly = belly.rotate(178, resample=Image.Resampling.NEAREST, expand=True)
    frames["belly1"] = align(belly)
    def paws(draw, box):
        x, y = box[0]+18, box[1]+2
        for offset, rise in ((0,14),(18,10)):
            p = x+offset
            draw.polygon([(p,y+13),(p-2,y-rise+2),(p+1,y-rise),(p+8,y-rise),(p+11,y-rise+4),(p+9,y+13)], outline=ink, fill="#87603e", width=2)
            draw.rectangle((p+2,y-rise+2,p+7,y-rise+5), fill="#cb9c74")
            draw.point((p+4,y-rise+3), fill=pink)
    pose("belly2", "belly1", paws)
    # Alternating forepaws on the loaf silhouette.
    for side, offset in enumerate((0, 17), 1):
        def knead(draw, box, dx=offset):
            x = box[0]+31+dx
            y = ANCHOR[1]-12
            draw.polygon([(x-3,y),(x+8,y-2),(x+12,y+4),(x+11,y+10),(x-3,y+10),(x-6,y+6)], outline=ink, fill="#a8754d", width=2)
            draw.line((x,y+6,x+1,y+8), fill="#5b3e2b", width=2)
            draw.line((x+5,y+6,x+6,y+8), fill="#5b3e2b", width=2)
        pose("knead"+str(side), "loaf1", knead)

    atlas = Image.new("RGBA", (SIZE[0]*9, SIZE[1]*math.ceil(len(frames)/9)))
    cells = {}
    for n, (key, cel) in enumerate(frames.items()):
        x, y = n%9*SIZE[0], n//9*SIZE[1]
        atlas.paste(cel, (x, y))
        cel.save(CELS / (key+".png"), optimize=True)
        cells[key] = [x, y]
    atlas.save(ASSETS / "leia-atlas.png", optimize=True)

    portrait = frames["loaf1"].crop(frames["loaf1"].getbbox())
    portrait.save(ASSETS / "ritratto.png", optimize=True)
    face = portrait.crop((0,0,min(85,portrait.width),min(84,portrait.height)))
    face.thumbnail((217,217), Image.Resampling.NEAREST)
    face = face.resize((round(214*face.width/max(face.size)),round(214*face.height/max(face.size))), Image.Resampling.NEAREST)
    mask = Image.new("RGBA", (256,256))
    ImageDraw.Draw(mask).rounded_rectangle((5,5,251,251), 48, fill="#352b26")
    mask.alpha_composite(face, ((256-face.width)//2,(256-face.height)//2))
    mask.save(ASSETS / "leia.ico", sizes=[(16,16),(24,24),(32,32),(48,48),(64,64),(128,128),(256,256)])
    hat = Image.new("RGBA", (42,43))
    draw = ImageDraw.Draw(hat)
    draw.polygon([(4,37),(21,4),(36,37),(31,40),(10,40)], outline="#231818", fill="#9e5479", width=3)
    draw.line([(9,33),(28,24),(30,28),(11,36)], fill="#ebad55", width=4)
    draw.rectangle((18,2,24,7), fill="#ffe39b")
    hat.save(ASSETS / "party.png")
    butterfly = Image.new("RGBA", (24,16))
    draw = ImageDraw.Draw(butterfly)
    draw.polygon([(1,2),(7,1),(12,7),(17,1),(22,2),(21,8),(18,9),(20,13),(16,14),(12,10),(8,14),(4,13),(6,9),(2,8)], outline="#3d2940", fill="#d987ae")
    draw.line((12,5,12,12), fill="#3d2940", width=2)
    draw.point((4,4), fill="#ffe4cb")
    draw.point((19,4), fill="#ffe4cb")
    butterfly.save(ASSETS / "butterfly.png")
    wave_file("purr", .98, lambda t,d: .10 * math.sin(math.pi*t/d)**2
              * (.62*math.sin(2*math.pi*88*t)+.29*math.sin(2*math.pi*132*t))
              * (.57+.43*math.sin(2*math.pi*24*t)))
    wave_file("meow", .44, lambda t,d: .10 * math.sin(math.pi*t/d)**2
              * (.70*math.sin(2*math.pi*(720*t-410*t*t))+.24*math.sin(4*math.pi*(720*t-410*t*t))))

    clips = {}
    action = ["walk","run","play","stretch","jump","pounce","groom","sit","watch","sleepIn","tail","knead","bellyIn","meow","party","annoyed","rise","settle","idle"]
    def clip(name, keys, direction, times, loop=False, follows=None):
        if isinstance(times, int):
            times = [times]*len(keys)
        assert len(keys) == len(times)
        clips[name] = dict(direction=direction, loop=loop, transitions=follows or action,
                           frames=[dict(cel=k, durationMs=t, anchor=list(ANCHOR)) for k,t in zip(keys,times)])

    def sequence(name, row, steps, times, loop=False, follows=None):
        clip(name, [row+str(n) for n in steps], next(r[4] for r in ROWS if r[0] == row), times, loop, follows)

    sequence("idle", "loaf", [1,2,3,4,2,5,6,2,7,8,2], [1800,1450,85,90,1600,125,155,1800,180,180,1600], True)
    sequence("walk", "walk", [1,2,3,4,5,6], 105, True)
    sequence("run", "run", [1,2,3,4,5,6,7], 70, True)
    sequence("sit", "sit", [1,2,3,4,5], [115,125,125,135,125], False, ["seated","idle","watch"])
    sequence("seated", "sit", [5,6,5,7,8,7], [2100,95,1700,2200,95,1300], True)
    sequence("stand", "sit", [5,4,3,2,1], [110,110,115,100,95])
    sequence("sleepIn", "sleep", [1,2,3,4,5], [95,150,155,175,165], False, ["sleep","wake"])
    sequence("sleep", "sleep", [5,6,7,6], [1400,950,1250,950], True, ["wake","bellyIn"])
    sequence("rise", "sleep", [3,2,1], [110,95,85])
    sequence("settle", "sleep", [1,2,3], [90,100,115], False, ["idle"])
    sequence("wake", "sleep", [7,5,4,3,2,1], [130,155,165,155,140,110], False, ["yawn","stretch","idle"])
    clip("yawn", ["loaf3","yawn1","loaf3","loaf1"], "Right", [95,310,95,110], False, ["stretch","idle"])
    sequence("stretch", "stretch", [1,2,3,4,5,6,7,8], [100,120,115,150,200,125,110,100])
    sequence("groom", "groom", [1,2,3,4,5,4,6,2,7,8], 125)
    sequence("play", "play", [1,2,3,4,5,4,6,7], 95)
    sequence("jump", "jump", [1,2,3,4,5,6,7,8], [115,95,80,85,90,95,100,100])
    sequence("pounce", "jump", [1,2,2,3,4,5,6,7], [115,125,125,70,70,75,90,110])
    sequence("watch", "play", [1,7,1], [640,170,700], True)
    clip("affection", ["loaf1","loaf3","loaf4","loaf2","loaf3","loaf2"], "Right", [140,145,185,170,125,190])
    clip("annoyed", ["loaf1","annoyed1","loaf7","annoyed1","loaf5"], "Right", [130,240,155,250,135])
    sequence("tail", "stretch", [8,6,3,6,8,7,5,7,8], [120,100,95,90,110,100,95,90,135])
    clip("knead", ["loaf1","knead1","loaf2","knead2"]*4+["loaf1"], "Right", 125)
    clip("bellyIn", ["sleep5","sleep6","belly1","belly2"], "Left", [150,130,130,190], False, ["belly","wake"])
    clip("belly", ["belly2","belly1","belly2"], "Left", [2500,950,2700], True, ["wake"])
    clip("meow", ["loaf2","yawn1","loaf3","loaf2"], "Right", [90,180,95,130])
    sequence("party", "play", [1,2,4,5,6,7], [130,140,150,150,140,160])
    # Contacts and interrupts are legal from any pose. Standing up is explicit after a seated rest.
    for item in clips.values():
        item["transitions"] = list(dict.fromkeys(item["transitions"] + ["affection","annoyed","stand","idle"]))
    data = dict(cellWidth=SIZE[0], cellHeight=SIZE[1], nominalHeight=104, cels=cells, animations=clips)
    (ASSETS / "animations.json").write_text(json.dumps(data, indent=2)+"\n", encoding="utf-8")


if __name__ == "__main__":
    main()
