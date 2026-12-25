# V10: polish plan

Goal: interiors that look rendered, an app that feels native, and a generation step worth watching.

## What makes it look basic today
- **No indirect light.** Rooms get one sun and a flat ambient colour, so shaded walls are plain grey and nothing touches the floor.
- **Generated textures** without relief or roughness.
- **Missing parts:** door leaves, ceilings, skirting, architraves, sills, curtains, lamps, a view outside.
- **Door flicker:** two causes. The frame's inner faces lie in the same plane as the cut wall ends, so the two fight for each pixel. And in 14 of
  the 15 saved plans the model listed some walls twice, so a solid copy lay over some of the doors and windows.

## What makes it feel sluggish
- One canvas holds the whole app, so moving a scroll view re-batches every element each frame.
- Pages swap in one frame, rows are rebuilt on every visit, and the model is built on the main thread as the page changes.

**Status: P1–P6 done (2026-12-25), checked in the Editor only. Still to do: frame rate and touch feel on the iPad and iPhone.**

## Work
| Step | Work | Check |
|---|---|---|
| P1 | Overlapping walls merged as plans load (`WallTidier`); openings rebuilt without shared planes; door leaves that swing, skirting, sills, curtains, ceilings, lamps | Unit tests: no two visible faces share a plane; no blocked openings in saved plans |
| P2 | Scanned CC0 materials and models, fetched by `tools/fetch_assets.py` | Renders |
| P3 | Light baked when a plan opens: a Burst ray tracer fills a 3D texture with sky, sun bounce and lamp light; own surface shader reads it | Unit tests on simple rooms; bake time |
| P4 | Garden sky, contact shadows (SSAO), tone mapping and bloom in the walkthrough, resolution that adapts to hold the frame rate | Renders; Editor profiler |
| P5 | iOS-style scrolling, split canvases, page transitions, row and number animations | Fling test: overshoot, spring back, settle |
| P6 | Generation scene: the photo lies in space, its walls rise as light, then the real model builds itself in their place; a live 3D model on the plan page | Full run against a stub server |
