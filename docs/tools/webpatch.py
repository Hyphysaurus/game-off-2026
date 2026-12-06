"""Web-only source edits for the trimmed Shift Jam copy (D-0397, D-0398). Run on the COPY, never on the project.
usage: python3 -I webpatch.py <web copy root>
Every step is re-run safe: what is already done is reported and left, and a file is rewritten only when its text
changes (through a temporary file, so a stopped run never leaves a half-written file).
1. The six Amplify (ASE) shaders that refuse WebGL2 at their default target 4.5 are set to target 3.5, as their own
   #error asks.
2. The two Gaia renderer features of PC_Renderer (Physically Based Sky URP, Volumetric Clouds URP) are taken out: their
   code is inside #if UPPipeline, which the web define list lacks, so in a web build they are missing scripts and
   URP's shader prefilter throws on them.
3. and 4. REMOVED, 4 Dec: they lightened the PC level and pinned the web to it, but the project's own default for
   WebGL is the Mobile level (QualitySettings: WebGL: 0), which the copy had lost ({}). Pinned to PC, the browser
   drew the house broken (builds 5 and 6). The web keeps the project's QualitySettings untouched.
5. (D-0398) REMOVED, 4 Dec: mesh compression Medium on the 2238 kit models came with a web build whose house looked
   broken (the floor stretched away, walls as slanted dark slabs); it was undone. Do not put it back untested.
6. (D-0398) Sounds of 10 s or more: default quality at most 0.5; ambience (not music) mono, with Normalize off, since
   Unity normalizes during the mono mixdown and the quiet room loops would come out loud. Music = a Music folder,
   COZY ReSound's soundtrack. Unity 6000.3 refuses every WebGL audio override, so in the copy the defaults are the
   web's settings. WAV only (the one long MP3, Gaia's underwater ambience, is left).
7. (D-0398) SUSPENDED, 4 Dec, while builds 5-6 were broken: the compute shaders of MudBun and Lattice out of their
   Resources folders (WebGL2 has no compute shaders; no scene or prefab of the game uses either kit). Off until a
   working build proves it harmless.
8. (D-0398) ShadowReach on the Player prefab gets maxDistance 300 (D-0410; was 500; the project's prefab now has 300
   too, so this only guards a copy made from an older prefab): at kid size it would otherwise ask for shadows out to 1750.
9. (D-0398) No GPU instancing on the web, with WebBuild's WebNoInstancing (which leaves the instancing shader variants
   out of a web build): ANGLE's D3D11 backend crashes Firefox's and Edge's GPU process on an instanced draw (WinDbg,
   4 Dec). So terrains in the build scenes stop drawing instanced, Shapes' immediate mode stops drawing instanced
   (its DrawMeshInstanced needs the variants), and no material asks for instancing. (Not the crash's cause after all, see
   10; kept for its 41% fewer shader variants.)
10. (D-0398, REVERSED by D-0401 on 5 Dec) PC_Renderer is Forward+ again, as in the project. Build 9 had set it to plain
   Forward to keep URP's cluster blocks (urp_ZBinBuffer, urp_TileBuffer: one vec4[1024] each) out of every shader, since
   ANGLE's D3D11 backend (Firefox's and Edge's WebGL on Windows) turns such blocks into StructuredBuffers numbered after
   the stage's samplers, past its 16-entry SRV cache when a program samples 15-16 textures, and Firefox traps the bad
   index (3-agent hunt, 4 Dec). But plain Forward lights an object with at most 4 lamps, and the house has 114: every
   room came out dark (his play of GamePix build 3, 5 Dec). The only program the hunt found past the limit was URP
   Terrain/Lit on the Mountain Backdrop (its stone layer's normal map turns on _NORMALMAP: 4 more samplers); step 12
   removes that map instead. This step now puts Forward+ back on a copy that still has plain Forward.
11. (D-0399, D-0400) GamePix: only when their plugin is in the copy (Assets/Plugins/GamePix, put there by hand from
   partners.gamepix.com/sdk/doc/unity-plugin, 6.8 for 6000.3): SHIFTJAM_GAMEPIX joins the WebGL define list (AdBreaks
   then shows their ads; their plugin's build takes defines from Player Settings only), and the company name becomes
   "Hyphysaurus Games" (the .gpx's name and GamePix's records; his pick, 5 Dec). Never in the project: there the
   company name also places the Windows saves.
12. (D-0401) The Mountain Backdrop's stone layer (Backdrop_Stone.terrainlayer) loses its normal map, so URP Terrain/Lit
   draws the backdrop without _NORMALMAP: 4 samplers fewer, under the ANGLE limit of step 10 with Forward+ on. It is
   the backdrop's only layer with a normal map, and the backdrop is far away.
13. (D-0402) GamePix's plugin compiles only with SHIFTJAM_GAMEPIX (defineConstraints on its two .asmdef files), so the
   plain web build (WebBuild.Build: itch, tests), which takes that define off for its own run, has no GamePix code."""
import os, re, struct, sys

root = sys.argv[1]
J = lambda rel: os.path.join(root, rel)


def read(rel):
    return open(J(rel), encoding="utf-8", newline="").read()


def write(rel, text):
    """Writes only a changed text, through a temporary file in the same folder. Returns whether it wrote."""
    if read(rel) == text:
        return False
    tmp = J(rel) + ".webpatch-tmp"
    with open(tmp, "w", encoding="utf-8", newline="") as fh:
        fh.write(text)
    os.replace(tmp, J(rel))
    return True


# 1. Shaders at target 3.5
SHADERS = [
    "Packages/com.distantlands.cozy.core/Runtime/Shaders/Stylized Fog (Stepped).shader",
    "Packages/com.distantlands.cozy.core/Runtime/Shaders/Stylized Sky (Desktop).shader",
    "Packages/com.distantlands.cozy.core/Runtime/Shaders/Stylized Clouds (Soft).shader",
    "Assets/Toon Fantasy Nature/Shaders/TFF_CustomGrass.shader",
    "Assets/Toon Fantasy Nature/Shaders/TFF_CustomToonVegetation.shader",
    "Assets/Toon Fantasy Nature/Shaders/TFF_CustomToonOutline.shader",
]
done = 0
for rel in SHADERS:
    b = open(J(rel), "rb").read()
    old, new = b"#pragma target 4.5", b"#pragma target 3.5"
    n = b.count(old)
    if n == 0 and b.count(new) == 1:
        continue
    assert n == 1, f"{rel}: {n} target 4.5 lines"
    tmp = J(rel) + ".webpatch-tmp"
    open(tmp, "wb").write(b.replace(old, new))
    os.replace(tmp, J(rel))
    done += 1
print(f"1. shaders at target 3.5: {done} changed, {len(SHADERS) - done} already")

# 2. Gaia features out of PC_Renderer
DROP = {596401349129902681: "Physically Based Sky URP", 6199141712947449960: "Volumetric Clouds URP"}
RENDERER = "Assets/Settings/PC_Renderer.asset"
s = read(RENDERER)
block = re.search(r"  m_RendererFeatures:\n((?:  - \{fileID: -?\d+\}\n)+)  m_RendererFeatureMap: ([0-9a-f]*)\n", s)
ids = [int(x) for x in re.findall(r"\{fileID: (-?\d+)\}", block.group(1))]
assert "".join(struct.pack("<q", i).hex() for i in ids) == block.group(2), "feature map does not match the list"
keep = [i for i in ids if i not in DROP]
if keep == ids and not any(f"--- !u!114 &{i}\n" in s for i in DROP):
    print("2. PC_Renderer: the Gaia features are already out")
else:
    new_block = "  m_RendererFeatures:\n" + "".join(f"  - {{fileID: {i}}}\n" for i in keep) \
        + "  m_RendererFeatureMap: " + "".join(struct.pack("<q", i).hex() for i in keep) + "\n"
    s = s[:block.start()] + new_block + s[block.end():]
    for i, name in DROP.items():
        doc = re.search(r"--- !u!114 &" + str(i) + r"\n(?:(?!--- ).*\n)*", s)
        assert doc and f"m_Name: {name}\n" in doc.group(0), f"{name} sub-object not found"
        s = s[:doc.start()] + s[doc.end():]
    write(RENDERER, s)
    print(f"2. PC_Renderer: removed {', '.join(DROP.values())}; {len(keep)} features left")

# 3. and 4. (removed: the web keeps the project's own quality settings, see the docstring)

# 5. (removed: mesh compression, see the docstring)


# 6. Long sounds
def wav_seconds(path):
    with open(path, "rb") as fh:
        if fh.read(4) != b"RIFF":
            return None
        fh.read(4)
        if fh.read(4) != b"WAVE":
            return None
        rate = None
        while True:
            hdr = fh.read(8)
            if len(hdr) < 8:
                return None
            cid, size = hdr[:4], struct.unpack("<I", hdr[4:])[0]
            if cid == b"fmt ":
                fmt = fh.read(size)
                rate = struct.unpack("<I", fmt[8:12])[0]   # bytes per second
                if size % 2:
                    fh.read(1)
            elif cid == b"data":
                return size / rate if rate else None
            else:
                fh.seek(size + (size % 2), 1)


def is_music(rel):
    return "/Music/" in rel or rel.startswith("Packages/com.distantlands.cozy.resound/")


QUAL = re.compile(r"(?m)^(    quality: )([0-9.]+)(\r?)$")
quality = mono = unread = 0
for top in ("Assets", "Packages"):
    for dirpath, dirs, files in os.walk(J(top)):
        for f in files:
            if not f.lower().endswith(".wav"):
                continue
            path = os.path.join(dirpath, f)
            seconds = wav_seconds(path)
            if seconds is None:
                unread += 1
                continue
            if seconds < 10:
                continue
            rel = os.path.relpath(path, root).replace("\\", "/") + ".meta"
            if not os.path.exists(J(rel)):
                continue
            m = read(rel)
            ds = re.search(r"  defaultSettings:\r?\n(?:    .*\n)*", m)
            assert ds, f"{rel}: no defaultSettings"
            block = ds.group(0)
            q = QUAL.search(block)
            assert q, f"{rel}: no quality line"
            if float(q.group(2)) > 0.5:
                block = block[:q.start()] + q.group(1) + "0.5" + q.group(3) + block[q.end():]
                quality += 1
            m = m[:ds.start()] + block + m[ds.end():]
            if not is_music(rel) and re.search(r"(?m)^  forceToMono: 0\r?$", m):
                m = re.sub(r"(?m)^(  forceToMono: )0(\r?)$", r"\g<1>1\g<2>", m, count=1)
                m = re.sub(r"(?m)^(  normalize: )1(\r?)$", r"\g<1>0\g<2>", m, count=1)
                mono += 1
            write(rel, m)
print(f"6. long sounds: {quality} at quality 0.5, {mono} ambience made mono (Normalize off), {unread} wav headers not readable")

# 7. (suspended, see the docstring)
SUSPEND_COMPUTE = True
if SUSPEND_COMPUTE:
    print("7. compute shaders: step suspended")
else:
    gone = 0
    for folder in ("Assets/MudBun/Resources", "Packages/com.heath.lattice/Resources"):
        if not os.path.isdir(J(folder)):
            continue
        for dirpath, dirs, files in os.walk(J(folder)):
            for f in files:
                if f.endswith(".compute") or f.endswith(".compute.meta"):
                    os.remove(os.path.join(dirpath, f))
                    gone += f.endswith(".compute")
    print(f"7. compute shaders removed from MudBun / Lattice Resources: {gone}")

# 8. ShadowReach cap on the Player prefab
PLAYER = "Assets/_Game/Prefabs/Player/Player.prefab"
REACH = "guid: aa5297c5b73d96d4b82149b67c4f4b9d"   # ShadowReach.cs
CAP = "300"
s = read(PLAYER)
docs = [d for d in re.finditer(r"--- !u!114 &-?\d+\n(?:(?!--- ).*\n)*", s) if REACH in d.group(0)]
assert len(docs) == 1, f"ShadowReach found {len(docs)} times in the Player prefab"
d = docs[0].group(0)
if re.search(r"^  maxDistance: ", d, flags=re.M):
    nd = re.sub(r"^  maxDistance: .*$", f"  maxDistance: {CAP}", d, count=1, flags=re.M)
else:
    assert re.search(r"^  buildReach: .*\n", d, flags=re.M), "ShadowReach has no buildReach line"
    nd = re.sub(r"^(  buildReach: .*\n)", rf"\g<1>  maxDistance: {CAP}\n", d, count=1, flags=re.M)
print("8. ShadowReach maxDistance " + (CAP if write(PLAYER, s[:docs[0].start()] + nd + s[docs[0].end():]) else CAP + " (already)"))


# 9. No GPU instancing on the web
notes = []
scenes = 0
for dirpath, dirs, files in os.walk(J("Assets/_Game/Scenes")):
    for f in files:
        if not f.endswith(".unity"):
            continue
        rel = os.path.relpath(os.path.join(dirpath, f), root).replace("\\", "/")
        s9 = read(rel)
        out, n = [], 0
        for doc in re.split(r"(?m)^(?=--- !u!)", s9):
            if doc.startswith("--- !u!218 ") and re.search(r"(?m)^  m_DrawInstanced: 1\r?$", doc):
                doc = re.sub(r"(?m)^(  m_DrawInstanced: )1(\r?)$", r"\g<1>0\g<2>", doc, count=1); n += 1
            out.append(doc)
        if n:
            write(rel, "".join(out)); scenes += n
notes.append(f"{scenes} terrains no longer draw instanced")
SHAPES = "Assets/_Tools/Shapes/Resources/Shapes Config.asset"
if os.path.exists(J(SHAPES)):
    t = read(SHAPES)
    flag = re.search(r"(?m)^  useImmediateModeInstancing: (\d)\r?$", t)
    assert flag, "Shapes Config has no useImmediateModeInstancing line"
    if flag.group(1) == "1":
        write(SHAPES, re.sub(r"(?m)^(  useImmediateModeInstancing: )1(\r?)$", r"\g<1>0\g<2>", t, count=1))
        notes.append("Shapes immediate mode not instanced")
    else:
        notes.append("Shapes immediate mode already not instanced")
mats = 0
for top in ("Assets", "Packages"):
    for dirpath, dirs, files in os.walk(J(top)):
        for f in files:
            if f.endswith(".mat"):
                rel = os.path.relpath(os.path.join(dirpath, f), root).replace("\\", "/")
                t = read(rel)
                if re.search(r"(?m)^  m_EnableInstancingVariants: 1\r?$", t):
                    write(rel, re.sub(r"(?m)^(  m_EnableInstancingVariants: )1(\r?)$", r"\g<1>0\g<2>", t, count=1)); mats += 1
notes.append(f"{mats} materials no longer ask for instancing")
print("9. no instancing: " + "; ".join(notes))


# 10. Forward+ on the web (D-0401: plain Forward darkened the house)
r = read(RENDERER)
mode = re.findall(r"(?m)^  m_RenderingMode: (\d)\r?$", r)
assert len(mode) == 1, f"PC_Renderer: m_RenderingMode found {len(mode)} times"
if mode[0] != "2":
    write(RENDERER, re.sub(r"(?m)^(  m_RenderingMode: )\d(\r?)$", r"\g<1>2\g<2>", r, count=1))
    print(f"10. PC_Renderer: rendering mode {mode[0]} -> 2 (Forward+)")
else:
    print("10. PC_Renderer: already Forward+")


# 11. GamePix: the define and the company name (only with their plugin in the copy)
if os.path.isdir(J("Assets/Plugins/GamePix")):
    PS = "ProjectSettings/ProjectSettings.asset"
    p = read(PS)
    line = re.findall(r"(?m)^    WebGL: ([^\r\n]*)\r?$", p.split("scriptingDefineSymbols:", 1)[1].split("additionalCompilerArguments:", 1)[0])
    assert len(line) == 1, f"WebGL define list found {len(line)} times"
    notes = []
    if "SHIFTJAM_GAMEPIX" not in line[0].split(";"):
        head, tail = p.split("scriptingDefineSymbols:", 1)
        tail = tail.replace("    WebGL: " + line[0], "    WebGL: " + line[0] + ";SHIFTJAM_GAMEPIX", 1)
        p = head + "scriptingDefineSymbols:" + tail
        notes.append("SHIFTJAM_GAMEPIX added to the WebGL defines")
    else:
        notes.append("SHIFTJAM_GAMEPIX already there")
    if re.search(r"(?m)^  companyName: Hyphysaurus Games\r?$", p):
        notes.append("company name already Hyphysaurus Games")
    else:
        p = re.sub(r"(?m)^(  companyName: )[^\r\n]*", r"\g<1>Hyphysaurus Games", p, count=1)
        notes.append("company name -> Hyphysaurus Games")
    write(PS, p)
    print("11. GamePix: " + "; ".join(notes))
else:
    print("11. GamePix: no plugin in the copy (Assets/Plugins/GamePix): nothing done")


# 12. The Mountain Backdrop's stone without its normal map (D-0401)
STONE = "Assets/_Game/Art/Garden/Terrain/Backdrop_Stone.terrainlayer"
t = read(STONE)
n = re.findall(r"(?m)^  m_NormalMapTexture: \{[^}]*\}\r?$", t)
assert len(n) == 1, f"{STONE}: m_NormalMapTexture found {len(n)} times"
if "fileID: 0}" in n[0]:
    print("12. Backdrop_Stone: no normal map already")
else:
    write(STONE, re.sub(r"(?m)^(  m_NormalMapTexture: )\{[^}]*\}", r"\g<1>{fileID: 0}", t, count=1))
    print("12. Backdrop_Stone: normal map removed")


# 13. GamePix's plugin only with SHIFTJAM_GAMEPIX (D-0402)
import json
for rel in ["Assets/Plugins/GamePix/GamePix.asmdef", "Assets/Plugins/GamePix/Editor/GamePix.Editor.asmdef"]:
    if not os.path.isfile(J(rel)):
        print(f"13. {rel}: not in the copy"); continue
    a = json.loads(read(rel))
    if "SHIFTJAM_GAMEPIX" in a.get("defineConstraints", []):
        print(f"13. {os.path.basename(rel)}: already only with SHIFTJAM_GAMEPIX"); continue
    a.setdefault("defineConstraints", []).append("SHIFTJAM_GAMEPIX")
    write(rel, json.dumps(a, indent=4) + "\n")
    print(f"13. {os.path.basename(rel)}: now only with SHIFTJAM_GAMEPIX")
