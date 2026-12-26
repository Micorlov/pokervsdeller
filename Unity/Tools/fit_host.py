"""Fit the front-facing dealer surface once. Pass a MediaPipe Face Landmarker task file."""
# /// script
# requires-python = ">=3.10"
# dependencies = ["mediapipe==1.5.0", "scipy"]
# ///
import json
import sys
from pathlib import Path

import mediapipe as mp
import numpy as np
from scipy.spatial import Delaunay

resources = Path(__file__).resolve().parents[1] / 'Assets/Resources'
vision = mp.tasks.vision
options = vision.FaceLandmarkerOptions(
    base_options=mp.tasks.BaseOptions(model_asset_path=sys.argv[1]),
    min_face_detection_confidence=0.18)
with vision.FaceLandmarker.create_from_options(options) as model:
    faces = model.detect(mp.Image.create_from_file(str(resources / 'Host.png'))).face_landmarks
assert len(faces) == 1
# Face coordinates are measured in portrait pixels with positive Z toward the viewer.
face = np.array([(p.x, p.y, -p.z) for p in faces[0][:468]]) * 1254
face[:, 2] += 125
# Retain the fitted topology around the nose and jaw, span the scalp, shoulders,
# chest and arms with broader triangles. The hair sits behind the cheekbones.
points = list(face)
for y in np.linspace(0, 1254, 39):
    for x in np.linspace(0, 1254, 39):
        if np.min(np.linalg.norm(face[:, :2] - [x, y], axis=1)) < 29:
            continue
        cranium = 160 * np.sqrt(max(0, 1 - ((x-630)/200)**2 - ((y-293)/284)**2))
        torso = 122 * np.exp(-((y-930)/240)**2 - ((x-625)/420)**2)
        elbows = 215 * np.exp(-((y-1190)/140)**2)
        points.append([x, y, cranium + torso + elbows])
points = np.array(points)
mesh = Delaunay(points[:, :2])
data = dict(vertices=points.round(2).flatten().tolist(), indices=mesh.simplices.flatten().tolist())
(resources / 'HostMesh.json').write_text(json.dumps(data, separators=(',', ':')) + '\n')
print(len(points), 'vertices,', len(mesh.simplices), 'triangles')
