# Tools

`fetch_assets.py` downloads the scanned materials, furniture and sky the app is built with into
`unity-project/floor-plan-viz/Assets/FloorPlanViz/Scanned`, and skips anything already there:

    uv run --no-project --with pillow --with numpy --with opencv-python-headless tools/fetch_assets.py

Everything comes from [Poly Haven](https://polyhaven.com) and [ambientCG](https://ambientcg.com) and is
[CC0](https://creativecommons.org/publicdomain/zero/1.0/): free to use and share, with no credit required.
After adding a material or model to the script, run it and then **Floor Plan Viz > Build Assets** in Unity.
