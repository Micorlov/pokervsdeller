# Maya, table model and motion

The body was fitted from MakeHuman hm08 base.obj, caucasian-female-young.target and default_weights.mhw, released under CC0 by the MakeHuman project. The fitted topology, clothing, hair, articulated grip and shading are specific to this game. The project supplies the portrait, expression and forearm textures.

- [MakeHuman graphics license](https://github.com/makehumancommunity/makehuman/blob/master/LICENSE.md)
- [Mesh](https://github.com/makehumancommunity/makehuman/blob/master/makehuman/data/3dobjs/base.obj)
- [Morph](https://github.com/makehumancommunity/makehuman/blob/master/makehuman/data/targets/macrodetails/caucasian-female-young.target)
- [Weights](https://github.com/makehumancommunity/makehuman/blob/master/makehuman/data/rigs/default_weights.mhw)

The data used in this project was obtained from mocap.cs.cmu.edu. The database was created with funding from NSF EIA-0196217.

The motion tracks are adapted from [CMU Graphics Lab](https://mocap.cs.cmu.edu/) through the [BVH conversion](https://github.com/una-dinosauria/cmu-mocap/tree/09a07f54f3bbb58797325f009282d0b2048a2871/data). CMU permits use in commercial products and prohibits resale of the data itself, including converted versions.

| Take | Segment in seconds | Use |
| --- | --- | --- |
| 114_05 | 1.6–11.8 | Seated posture |
| 19_08 | 3.0–16.8 | Talking and gestures |
| 15_06 | 0.95–4.65 | Lean and reach |
| 18_08 | 3.2–16.9 | Conversational weight shifts |

The professional captures supply body motion. The game directs gaze, dialogue, finger contact and release timing. No actor was recorded specifically for these hands of poker. The textures are designed for the table camera. This character is not a 360-degree photographic scan.

## Rebuilding the binary assets

Unity uses the baked assets directly. To regenerate them, use Python 3.12 with NumPy and SciPy in a scratch folder containing an empty Assets/Resources directory. Save the three MakeHuman inputs as mh.obj, female.target and weights. Save the BVH inputs under their take names with extension .bvh. Run Tools/dealer_fit.py and Tools/dealer_capture.py in that folder and copy the two resulting .bytes files to the game resources. Preserve the Unity .meta files.
