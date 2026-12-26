import numpy as np, json
from collections import defaultdict

v = []
groups = defaultdict(list)
for line in open("mh.obj"):
    if line.startswith("v "):
        v.append([float(a) for a in line.split()[1:]])
    if line.startswith("g "):
        g = line.split()[1]
    if line.startswith("f "):
        groups[g].append([int(a.split("/")[0]) - 1 for a in line.split()[1:]])
v = np.array(v)
a = np.loadtxt("female.target")
v[a[:, 0].astype(int)] += a[:, 1:]
weights = json.load(open("weights"))["weights"]
j = {
    k[6:]: v[np.unique(f)].mean(0) for k, f in groups.items() if k.startswith("joint-")
}
# Bind the hm08 adult female target to the portrait and two prop grips.
from scipy.spatial.transform import Rotation
from scipy.sparse import coo_matrix
from scipy.interpolate import PchipInterpolator


def unit(x):
    return x / np.linalg.norm(x)


def limb(data, a, b, A, B, radius=205):
    axis = unit(b - a)
    direction = unit(B - A)
    cross = np.cross(axis, direction)
    rotate = Rotation.from_rotvec(
        unit(cross) * np.arccos(np.clip(axis @ direction, -1, 1))
    )
    along = (data - a) @ axis
    result = A + rotate.apply(data - a - along[:, None] * axis) * radius
    return result + np.outer(along / np.linalg.norm(b - a), B - A)


def ease(lo, hi, value):
    x = np.clip((value - lo) / (hi - lo), 0, 1)
    return x * x * (3 - 2 * x)


N = 13380
xyz = v[:N]
x, y, z = xyz.T
# Use a matched profile through the jaw, mouth, bridge, brow and hairline.
height = PchipInterpolator(
    [-8.2, -3.69, 0, 2.4, 3.5, 4.56, 5.4, 5.8, 6.14, 6.51, 6.795, 7.864],
    [3190, 2310, 1500, 1090, 888, 680, 604, 554, 467, 403, 324, 63],
)
front = ease(0.62, 1.21, z) * ease(5.6, 6.28, y)
skull = ease(5.34, 6.25, y)
head = np.stack(
    [
        626 + 6 * skull + (211 + 14 * skull) * x,
        height(y) - x * 6 * skull,
        z * 203 - 82 - 57 * skull + front * 13,
    ],
    axis=1,
)
# Keep the gown smooth across its bodice and taper to the hip.
fabric = ease(4.38, 3.94, y) * ease(2.6, 3.16, y) * ease(0.7, 1.25, z)
head[:, 2] = head[:, 2] * (1 - 0.74 * fabric) + fabric * 0.74 * (
    239 - 61 * (abs(x) - 0.54) ** 2
)
head[:, 0] += np.sign(x) * fabric * 10
out = np.zeros_like(xyz)
skin = np.zeros((N, 46))
masks = np.zeros((N, 4))


# Grip contact paths, in table space. The two hands have opposite palm normals.
def grip(R):
    if R:
        return np.array(
            [
                [
                    [452, 1134, 384],
                    [497, 1140, 365],
                    [547, 1149, 358],
                    [586, 1148, 354],
                ],
                [
                    [535, 1084, 467],
                    [613, 1098, 464],
                    [672, 1122, 464],
                    [714, 1148, 459],
                ],
                [
                    [526, 1108, 487],
                    [598, 1128, 489],
                    [646, 1160, 480],
                    [687, 1194, 469],
                ],
                [
                    [516, 1137, 482],
                    [578, 1159, 485],
                    [611, 1190, 478],
                    [634, 1213, 468],
                ],
                [
                    [499, 1161, 460],
                    [560, 1186, 462],
                    [581, 1207, 458],
                    [590, 1218, 443],
                ],
            ]
        )
    return np.array(
        [
            [[786, 1127, 345], [741, 1102, 382], [699, 1090, 432], [657, 1113, 451]],
            [[692, 1218, 346], [659, 1230, 396], [648, 1214, 425], [632, 1191, 447]],
            [[659, 1221, 341], [622, 1233, 393], [605, 1208, 428], [590, 1185, 444]],
            [[623, 1220, 338], [588, 1228, 385], [570, 1200, 421], [554, 1185, 437]],
            [[584, 1203, 331], [555, 1211, 375], [539, 1203, 403], [531, 1196, 425]],
        ]
    )


for key, ws in weights.items():
    ids, amount = np.array(ws).T
    good = ids < N
    ids = ids[good].astype(int)
    amount = amount[good]
    if len(ids) == 0:
        continue
    right = key.endswith(".R")
    prefix = "r-" if right else "l-"
    k = key.split(".")[0]
    side = -1 if right else 1
    bone = 5 if right else 12
    A = np.array([305, 680, -25] if right else [949, 680, -25])
    B = np.array([98, 1139, 231] if right else [1156, 1139, 231])
    C = np.array([369, 1130, 417] if right else [880, 1142, 337])
    src = xyz[ids]
    result = head[ids]
    idx = 1
    layer = 0
    if k.startswith("upperarm"):
        result = limb(src, j[prefix + "shoulder"], j[prefix + "elbow"], A, B, 219)
        idx = bone
        layer = 1
    elif k.startswith("lowerarm"):
        result = limb(src, j[prefix + "elbow"], j[prefix + "hand"], B, C, 223)
        idx = bone + 1
        layer = 2
    elif k.startswith(("wrist", "metacarpal", "finger")):
        targets = grip(right)

        def joint(f, d):
            return j[prefix + f"finger-{f}-{d}"]

        if k.startswith("finger"):
            f, d = int(k[6]), int(k[-1])
            u, w = joint(f, d), joint(f, d + 1)
            a, b = targets[f - 1, d - 1 : d + 1]
            result = limb(src, u, w, a, b, 218 if f == 1 else 228)
            if right:
                idx = 30 if f == 1 else (6 + f if d == 1 else 20 + f)
            else:
                idx = 15 if f == 1 else 29 + f + (0 if d == 1 else 4)
        else:
            # Fit palm including thumb saddle as one affine frame.
            u = np.array([j[prefix + "hand"]] + [joint(f, 1) for f in range(1, 6)])
            M = np.linalg.lstsq(
                u - u[0], (np.vstack([C, targets[:, 0]]) - C), rcond=None
            )[0]
            # Limit palm shear under a tight grip without changing handedness.
            M = np.linalg.svd(M)
            result = C + (src - u[0]) @ M.U @ np.diag(np.clip(M.S, 140, 216)) @ M.Vh
            idx = bone + 2
        layer = 2
    elif k.startswith(("foot", "toe", "upperleg", "lowerleg")):
        idx = (16 if right else 19) + (
            0 if k.startswith("upper") else 1 if k.startswith("lower") else 2
        )
        result = result.copy()
        result[:, 0] -= side * (38 + 150 * ease(0.15, -7.5, src[:, 1]))
        layer = 3
    elif k == "root" or k in ("pelvis", "spine04", "spine05"):
        idx = 0
    elif k.startswith("neck"):
        idx = 2
    elif k in ("clavicle", "shoulder01"):
        idx = 39 if right else 40
    elif not k.startswith(("spine", "breast")):
        idx = 3
    out[ids] += amount[:, None] * result
    skin[ids, idx] += amount
    masks[ids, layer] += amount

total = skin.sum(axis=1)
assert total.min() > 0.95, total.min()
out /= total[:, None]
skin /= total[:, None]
masks /= total[:, None]
# One Catmull-Clark pass. Interpolate both sides of each articulated seam together.
quads = np.array(groups["body"])
edges, rev = np.unique(
    np.sort(np.stack([quads, np.roll(quads, -1, 1)], 2).reshape(-1, 2)),
    axis=0,
    return_inverse=True,
)
rev = rev.reshape(-1, 4)
F = len(quads)
E = len(edges)


def adjacency(link, n):
    return coo_matrix(
        (
            np.ones(link.size),
            (np.repeat(np.arange(len(link)), link.shape[1]), link.flatten()),
        ),
        shape=(len(link), n),
    ).tocsr()


fv = adjacency(quads, N)
ev = adjacency(edges, N)
fe = adjacency(rev, E)
attr = np.hstack([out, skin, masks])
fc = fv @ attr / 4
mid = ev @ attr / 2
valence = np.asarray(fv.sum(0)).T
ep = (fe.T @ fc + 2 * mid) / 4
base = ((fv.T @ fc + 2 * (ev.T @ mid)) / valence + (valence - 3) * attr) / valence
packed = np.vstack([base, ep, fc])
q = np.stack(
    [
        quads,
        N + rev,
        np.broadcast_to(np.arange(F)[:, None] + N + E, rev.shape),
        N + np.roll(rev, 1, 1),
    ],
    axis=2,
).reshape(-1, 4)
tri = q[:, [0, 1, 2, 0, 2, 3]].reshape(-1, 3)
# Relax high-curvature skin around the flexed elbows and knuckles.
adj = adjacency(q, len(packed))
deg = np.asarray(adj.sum(0)).T
blend = (0.03 + 0.6 * packed[:, -2] + 0.37 * packed[:, -3])[:, None]
for _ in range(3):
    p = packed[:, :3]
    p += blend * ((adj.T @ (adj @ p)) / (4 * deg) - p)
# Replace the generic distal grip at the forearm seam with the dealer's
# articulated grip and pack only the vertices used at runtime.
tri = tri[packed[tri, -2].sum(axis=1) < 1.57]
used, remap = np.unique(tri, return_inverse=True)
tri = remap.reshape(-1, 3)
packed = packed[used]
assert len(packed) < 65535
bones = packed[:, 3:-4]
pair = np.argsort(-bones, axis=1)[:, :2]
mix = np.take_along_axis(bones, pair, axis=1)
mix /= mix.sum(axis=1, keepdims=True)
assert np.isfinite(packed).all()
print(len(packed), len(tri), packed[:, :3].min(0), packed[:, :3].max(0))
with open("Assets/Resources/TableFigure.bytes", "wb") as file:
    file.write(np.array([len(packed), len(tri)], "<i4").tobytes())
    file.write(
        np.hstack([packed[:, :3], pair, mix[:, 1:2], packed[:, -3:]])
        .astype("<f4")
        .tobytes()
    )
    file.write(tri.astype("<u2").tobytes())
