"""python export_unity.py PROJECT  finishes the raw frames into PROJECT/Assets/Sprites, with import settings.
The guid of a file comes from its path, so exporting again never breaks a reference in Unity."""
import sys, os, hashlib, re
import finish as F
from batch import J, OUT
PPU = 64
def guid(path): return hashlib.md5(('age-of-energies/' + path).encode()).hexdigest()
def folder_meta(root, rel):
    open(f'{root}/{rel}.meta', 'w', newline='\n').write(f'fileFormatVersion: 2\nguid: {guid(rel)}\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {{}}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n')
def sprite_meta(root, rel, px, py):
    """px, py: pivot, 0 to 1 from the bottom left. Starts from the settings of the project's own point-filtered sprites."""
    m = open(f'{root}/Assets/Sprites/Village/well.png.meta').read()
    m = re.sub(r'^guid: .*', f'guid: {guid(rel)}', m, flags=re.M)
    m = re.sub(r'  internalIDToNameTable:\n(?:  - .*\n|    .*\n|      .*\n)*', '  internalIDToNameTable: []\n', m)
    m = re.sub(r'\n  alignment: \d+', '\n  alignment: 9', m, count=1)
    m = re.sub(r'spritePivot: .*', f'spritePivot: {{x: {px:.7g}, y: {py:.7g}}}', m)
    m = re.sub(r'spritePixelsToUnits: .*', f'spritePixelsToUnits: {PPU}', m)
    m = re.sub(r'spriteGenerateFallbackPhysicsShape: 1', 'spriteGenerateFallbackPhysicsShape: 0', m)
    m = re.sub(r'textureCompression: 1', 'textureCompression: 0', m)
    m = re.sub(r'    sprites:\n(?:    - .*\n|      .*\n)+', '    sprites: []\n', m)
    m = re.sub(r'    spriteID: .*', f'    spriteID: {hashlib.md5((rel + "#id").encode()).hexdigest()[:16]}0800000000000000', m)
    m = re.sub(r'    nameFileIdTable:\n(?:      .*\n)+', '    nameFileIdTable: {}\n', m)
    open(f'{root}/{rel}.meta', 'w', newline='\n').write(m)
def export(root, name, folder):
    _, w, h, below, _ = J[name]
    im = F.pixel(f'{OUT}/{name}.png'); x0, y0, x1, y1 = im.getbbox(); im = im.crop((x0, y0, x1, y1))
    rel = f'Assets/Sprites/{folder}/{name}.png'; im.save(f'{root}/{rel}')
    sprite_meta(root, rel, (w // 2 - x0) / im.width, (y1 - (h - below)) / im.height); return rel
BUILDINGS = ('house_', 'hall_', 'granary_', 'field_')
def export_villagers(root):
    """One texture per villager: a row per direction, a column per frame, as VillagerSheet.cs cuts them."""
    from PIL import Image; import models as M
    for kind in M.VILLAGERS:
        cells = [(pose, i) for pose, n in M.POSES.items() for i in range(n)]; _, w, h, *_ = J[f'villager_{kind}_chop_0_0']; im = Image.new('RGBA', (w * len(cells), h * 8))
        if not os.path.exists(f'{OUT}/villager_{kind}_idle_0_0.png'): continue
        for d in range(8):
            for c, (pose, i) in enumerate(cells): cell = F.pixel(f'{OUT}/villager_{kind}_{pose}_{d}_{i}.png'); im.paste(cell, (c * w, (d + 1) * h - cell.height))
        rel = f'Assets/Sprites/Villagers/villager_{kind}.png'; im.save(f'{root}/{rel}'); sprite_meta(root, rel, .5, .5); yield rel
GAME = {'sand': 'desert'}                                        # names used in the game
def export_ground(root):
    from PIL import Image; import ground as G
    for t in G.ORDER:
        for v in range(4):
            rel = f'Assets/Sprites/Nature/Ground/{GAME.get(t, t)}_{v + 1}.png'; im = Image.fromarray(G.tile_with_skirt(t, v), 'RGBA'); im.save(f'{root}/{rel}')
            sprite_meta(root, rel, .5, 1 - G.H / 2 / im.height); yield rel
    for look in G.FIELDS:
        rel = f'Assets/Sprites/Buildings/field_{look}.png'; im = Image.fromarray(G.field(look), 'RGBA'); im.save(f'{root}/{rel}')
        sprite_meta(root, rel, .5, (G.H / 2 + G.SKIRT) / im.height); yield rel
    for t in G.SPREADING:
        for m in G.MASKS:
            rel = f'Assets/Sprites/Nature/Ground/Edges/{GAME.get(t, t)}_{m:03d}.png'; Image.fromarray(G.edge(t, m), 'RGBA').save(f'{root}/{rel}')
            sprite_meta(root, rel, .5, .5); yield rel
def export_smoke(root):
    import smoke as S
    for i in range(S.FRAMES): rel = f'Assets/Sprites/Buildings/Smoke/smoke_{i + 1:02d}.png'; S.frame(i).save(f'{root}/{rel}'); sprite_meta(root, rel, .5, 0); yield rel
if __name__ == '__main__':
    root = sys.argv[1]
    for d in ('Nature', 'Nature/Trees', 'Nature/Bushes', 'Nature/Ground', 'Nature/Ground/Edges', 'Buildings', 'Buildings/Smoke', 'Villagers'):
        os.makedirs(f'{root}/Assets/Sprites/{d}', exist_ok=True); folder_meta(root, 'Assets/Sprites/' + d)
    names = [n for n in J if n.startswith(('tree_', 'bush_')) and not (n.startswith('tree_pine') and n.endswith('autumn'))]   # pines stay green
    for n in names: print(guid(export(root, n, 'Nature/Trees' if n[0] == 't' else 'Nature/Bushes')), n)
    for n in J:
        if n.startswith(BUILDINGS) and os.path.exists(f'{OUT}/{n}.png'): print(guid(export(root, n, 'Buildings')), n)
    for rel in (*export_ground(root), *export_villagers(root), *export_smoke(root)): print(guid(rel), rel.split('Sprites/')[1][:-4])
