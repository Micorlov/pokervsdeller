# Dealer rendering checks

On a Mac with Unity Hub and Python 3, run `bash Tools/DealerQA/run.sh` from the Unity folder. The runner uses a temporary project, a visible macOS player, a fixed 30 fps simulation clock, a deterministic deal and a silent speech track. It prints the output and scratch locations. The temporary project can be discarded after the run.

Each of four venues runs five phases at four animated sizes and one reduced motion size. The CSV records material and render failures, clipping, opacity, mesh and joint checks, pose changes and stillness. A flood fill looks for enclosed areas of at least four connected pixels with alpha below 140 out of 255 in the upper 47 percent of the composited render. Open gaps at the silhouette are excluded. The test measures render integrity. Artistic scores are assigned separately.

After the 100 render checks, the player samples the brow and lip controls during a pause in `storyProud` and the punchline of `mayaGrin`. It also checks that announcing a result during a blink lets the eyelids finish closing and reopen. These checks contribute to the total failure count in the player log and the exit code.

Use `CAPTURE=1` to record the 576 frames for comparison. Use `SCAN=1` to measure enclosed gaps between the 20 high resolution checkpoints. In series.csv the columns are the zero-based venue index, frame number and largest enclosed area in pixels. The other 20 samples are in result.csv at frames 8, 33, 70, 87 and 103. The first failed checkpoint yields a nonzero exit status at the end of the run.
