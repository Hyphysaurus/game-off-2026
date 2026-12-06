"""D-0401 (run after every web build; needs UnityPy in a venv: python -m venv upy && upy/bin/pip install UnityPy;
usage: upy/bin/python -I webshadercheck.py <Build/xxx.data> (an uncompressed .data: the GamePix build's); expect
"clustered with 15+ samplers: 0"): scan a WebGL build's shaders (raw, decompressed blobs) for GLSL fragment code holding URP Forward+ cluster
blocks, and count that fragment stage's samplers (ANGLE D3D11: 15+ samplers with a cluster block = Firefox crash)."""
import sys, re, collections, UnityPy
from UnityPy.helpers import CompressionHelper
env = UnityPy.load(sys.argv[1])
SAMP = re.compile(r"uniform\s+(?:(?:lowp|mediump|highp)\s+)?[iu]?sampler\w*\s+\w+")
stats = collections.Counter(); over = collections.Counter(); progs = clustered = shaders = 0
for obj in env.objects:
    if obj.type.name != "Shader": continue
    tree = obj.read_typetree()
    name = tree.get("m_ParsedForm", {}).get("m_Name", "?")
    blobs = tree.get("compressedBlob", [])
    offs, clens, dlens = tree.get("offsets", []), tree.get("compressedLengths", []), tree.get("decompressedLengths", [])
    if not blobs: continue
    shaders += 1
    data = bytes(blobs)
    texts = []
    for p in range(len(offs)):
        o, c, d = offs[p], clens[p], dlens[p]
        for i in range(len(o)):
            try:
                raw = CompressionHelper.decompress_lz4(data[o[i]:o[i]+c[i]], d[i])
            except Exception as e:
                print("lz4 fail", name, e); continue
            texts.append(raw.decode("latin-1"))
    for raw in texts:
        for frag in re.findall(r"#ifdef FRAGMENT(.*?)(?:#endif\s*(?:\x00|$)|(?=#ifdef VERTEX))", raw, re.S):
            progs += 1
            if "urp_ZBinBuffer" not in frag and "urp_TileBuffer" not in frag: continue
            clustered += 1
            n = len(set(SAMP.findall(frag)))
            stats[n] += 1
            if n >= 15: over[(name, n)] += 1
print(f"shaders {shaders}, fragment programs {progs}, with cluster blocks {clustered}")
print("samplers per clustered program:", dict(sorted(stats.items())))
print("clustered with 15+ samplers:", sum(over.values()))
for (nm, n), k in over.most_common(40): print(f"  {nm}: {n} samplers x{k}")
