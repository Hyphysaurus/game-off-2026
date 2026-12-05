"""Trimmed copy of the Shift Jam project for a WebGL test build.
Copies ProjectSettings + Packages whole, and from Assets: all code, all of _Game, every Resources folder, every asset the
v27 Windows build used, and the guid closure of the build scenes / ProjectSettings / everything already included.
usage: python3 webcopy.py <project> <Windows build unity log> <dest>
D-0395. Then, on the copy: python3 webpatch.py <dest> (D-0397), and the batch build
-buildTarget WebGL -executeMethod ShiftJam.WebBuild.Batch (it sets the web import settings first)."""
import os, re, sys, shutil

proj, log, dest = sys.argv[1], sys.argv[2], sys.argv[3]
A = os.path.join(proj, "Assets")
CODE = {".cs", ".asmdef", ".asmref", ".rsp", ".dll", ".jslib", ".jspre", ".shader", ".cginc", ".hlsl", ".compute",
        ".shadergraph", ".shadersubgraph", ".uss", ".uxml", ".tss", ".xml", ".a", ".bc", ".so", ".h", ".c", ".cpp", ".mm", ".m",
        ".raytrace", ".glslinc"}
YAML = {".unity", ".prefab", ".mat", ".asset", ".controller", ".overridecontroller", ".anim", ".playable", ".lighting",
        ".physicmaterial", ".physicsmaterial2d", ".mask", ".terrainlayer", ".spriteatlas", ".spriteatlasv2", ".shadergraph",
        ".shadersubgraph", ".vfx", ".mixer", ".rendertexture", ".flare", ".preset", ".signal", ".guiskin", ".fontsettings",
        ".brush", ".cubemap", ".giparams", ".meta", ".inputactions"}
GUID = re.compile(rb'guid[\\"\s:]+([0-9a-f]{32})')
SKIP = ("Assets/StreamingAssets/LlamaLib",)

def rel(p): return os.path.relpath(p, proj).replace("\\", "/")

guid2path, allfiles = {}, []
for root, dirs, files in os.walk(A):
    r = rel(root)
    if r.startswith(SKIP): dirs[:] = []; continue
    for f in files:
        p = r + "/" + f
        if f.endswith(".meta"):
            try:
                with open(os.path.join(proj, p), "rb") as fh: m = re.search(rb"guid: ([0-9a-f]{32})", fh.read(400))
                if m: guid2path[m.group(1).decode()] = p[:-5]
            except OSError: pass
        else:
            allfiles.append(p)
print("assets files", len(allfiles), "guids", len(guid2path), flush=True)

inc = set()
for p in allfiles:
    ext = os.path.splitext(p)[1].lower()
    parts = p.split("/")
    if ext in CODE or p.startswith("Assets/_Game/") or "Resources" in parts[:-1] or len(parts) == 2:
        inc.add(p)

used = re.compile(r"^\s*[\d.]+ (?:kb|mb)\s+[\d.]+% (Assets/.+?)\s*$")
seen_used = 0
with open(log, encoding="utf-8", errors="replace") as fh:
    for line in fh:
        m = used.match(line)
        if m and os.path.isfile(os.path.join(proj, m.group(1))): inc.add(m.group(1)); seen_used += 1
print("v27 used lines", seen_used, flush=True)

queue = [rel(os.path.join(proj, "ProjectSettings", f)) for f in os.listdir(os.path.join(proj, "ProjectSettings"))]
queue += list(inc)
done = set()
while queue:
    p = queue.pop()
    if p in done: continue
    done.add(p)
    for q in (p, p + ".meta"):
        ext = os.path.splitext(q)[1].lower()
        if ext not in YAML or not os.path.isfile(os.path.join(proj, q)): continue
        try:
            with open(os.path.join(proj, q), "rb") as fh: data = fh.read()
        except OSError: continue
        if data[:5] != b"%YAML" and ext not in (".meta", ".shadergraph", ".shadersubgraph", ".inputactions"): continue
        for g in set(GUID.findall(data)):
            t = guid2path.get(g.decode())
            if t and t not in inc and os.path.isfile(os.path.join(proj, t)):
                inc.add(t); queue.append(t)
print("included asset files", len(inc), flush=True)

def copy(p):
    s, d = os.path.join(proj, p), os.path.join(dest, p)
    os.makedirs(os.path.dirname(d), exist_ok=True)
    shutil.copy2(s, d)

total = 0
for p in sorted(inc):
    copy(p); total += os.path.getsize(os.path.join(proj, p))
    if os.path.isfile(os.path.join(proj, p + ".meta")): copy(p + ".meta")
    parts = p.split("/")
    for i in range(2, len(parts)):
        fm = "/".join(parts[:i]) + ".meta"
        if os.path.isfile(os.path.join(proj, fm)) and not os.path.isfile(os.path.join(dest, fm)): copy(fm)
print("copied asset MB", round(total / 2**20), flush=True)
for top in ("ProjectSettings", "Packages"):
    shutil.copytree(os.path.join(proj, top), os.path.join(dest, top), dirs_exist_ok=True)
print("done", flush=True)
