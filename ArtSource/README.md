# Art source

Sprites are made here, then exported to `Assets/Sprites/Nature`. Each thing is a small 3D model written in Python; Blender renders it with one camera and one sun, and `finish.py` turns the render into pixel art with the shared palette.

- Scale: 1 tile = 2 m = 64x32 px, 64 pixels per unit. Pivot = where the thing touches the ground, at the centre of its footprint.
- `kit.py` camera, sun, materials, shapes. `models.py` the things. `batch.py` the list of sprites. `finish.py` palette, edge, shadow. `ground.py` ground tiles. `scene.py`, `forest_check.py`, `ground_check.py`, `land_check.py`, `village_check.py` test maps. `export_unity.py` files and import settings.

```
pip install bpy pillow numpy        # Python 3.13
PY=python bash run_all.sh '^tree'   # raw frames in /tmp/art/r, or in $ART_RAW
python forest_check.py check.png    # look at them on a map
python export_unity.py ..           # write the sprites
```

A new sprite must also be added to `MainAtlas.spriteatlasv2`, and to `MapView` in the scene if it is a tree or a bush. Exporting again keeps every reference.
Keep `palette.json`: building a new one changes the colours of everything.
