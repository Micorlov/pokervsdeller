"""Bake CMU BVH local channels into a looping table-space performance."""

import numpy as np, re, io
from scipy.spatial.transform import Rotation
from scipy.ndimage import gaussian_filter1d
from pathlib import Path


def read(name):
    basis, raw = Path(name + ".bvh").read_text().split("Frame Time:")
    assert abs(float(raw.splitlines()[0]) - 1 / 120) < 1e-6
    channels = np.loadtxt(io.StringIO(raw), skiprows=1)
    angles = channels[:, 3:].reshape(len(channels), -1, 3)
    stack = []
    q = {}
    pos = {}
    i = 0
    for line in basis.splitlines():
        token = line.strip().split()
        if not token:
            continue
        if token[0] in ("ROOT", "JOINT", "End"):
            stack.append(token[-1])
        if token[0] == "}":
            stack.pop()
        if token[0] == "OFFSET":
            offset = np.array(token[1:], float)
        if token[0] != "CHANNELS":
            continue
        joint = stack[-1]
        assert token[-3:] == ["Zrotation", "Yrotation", "Xrotation"]
        rot = Rotation.from_euler("ZYX", angles[:, i], degrees=True)
        i += 1
        if len(stack) > 1:
            parent = stack[-2]
            pos[joint] = pos[parent] + q[parent].apply(offset)
            rot = q[parent] * rot
        else:
            pos[joint] = channels[:, :3]
        q[joint] = rot
    return q, pos


def performance(name, start, stop):
    q, p = read(name)
    window = slice(round(start * 120), round(stop * 120))
    # Express world motion in the mean facing frame and reflect Z for Unity.
    forward = q["Spine1"][window].mean().apply([0, 0, 1])
    ref = Rotation.from_euler("y", -np.arctan2(forward[0], forward[2]))

    def turn(j):
        rot = ref * q[j][window]
        return (rot * rot.mean().inv()).as_rotvec(degrees=True) * [-1, -1, 1]

    def move(j, parent):
        xyz = ref.apply((p[j] - p[parent])[window]) * [1, 1, -1]
        return xyz - xyz.mean(0)

    samples = np.column_stack(
        [
            turn("Spine1"),
            turn("Head"),
            move("Spine1", "Hips"),
            move("RightHand", "RightArm"),
            move("LeftHand", "LeftArm"),
            turn("RightShoulder"),
            turn("LeftShoulder"),
            turn("Hips"),
            turn("RightForeArm"),
            turn("LeftForeArm"),
        ]
    )
    data = gaussian_filter1d(samples, 2.5, axis=0)[::4]
    # Crossfade tails before re-centering the player's habitual lean.
    n = 24
    a = np.linspace(0, 1, n)[:, None]
    data[:n] = data[-n:] + a * a * (3 - 2 * a) * (data[:n] - data[-n:])
    data = data[:-n]
    data -= data.mean(axis=0)
    # Fit a seated range of motion without losing the phase between joints.
    limits = np.array(
        [
            3,
            4,
            2,
            6.5,
            9,
            5,
            0.75,
            0.45,
            0.65,
            4,
            5,
            4,
            4,
            5,
            4,
            4,
            4,
            4,
            4,
            4,
            4,
            2,
            3,
            1,
            8,
            10,
            8,
            8,
            10,
            8,
        ]
    )
    data *= np.minimum(
        1, limits / np.maximum(0.001, np.percentile(abs(data), 97, axis=0))
    )
    data = np.clip(data, -limits, limits)
    print(name, len(data), data.std(axis=0).round(2))
    return data


if __name__ == "__main__":
    with open("Assets/Resources/TableCapture.bytes", "wb") as stream:
        for take in [
            ("114_05", 1.6, 11.8),
            ("19_08", 3, 16.8),
            ("15_06", 0.95, 4.65),
            ("18_08", 3.2, 16.9),
        ]:
            a = performance(*take)
            stream.write(len(a).to_bytes(4, "little"))
            stream.write((a * 2048).round().astype("<i2").tobytes())
