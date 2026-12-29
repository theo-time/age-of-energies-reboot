"""python batch.py NAME...  renders raw frames (4x) into OUT. python batch.py --list"""
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import kit, models as M
OUT = os.environ.get('ART_RAW', '/tmp/art/r')
J = {}
def add(name, fn, w, h, below, **k): J[name] = (fn, w, h, below, k)
for kind, h, n in (('oak', 2.5, 3), ('birch', 2.5, 2), ('pine', 2.9, 3)):
    for v in range(n):
        for se in ('summer', 'autumn', 'winter'):
            add(f'tree_{kind}_{v+1}_{se}', lambda kind=kind, v=v, se=se, h=h: M.tree(kind, 11 + v * 7, se, h * (1, .82, 1.1)[v]), 200, 160, 26)
for v in range(2):
    for st in ('ripe', 'picked'):
        for se in ('summer', 'winter'): add(f'bush_{st}_{v+1}_{se}', lambda st=st, se=se, v=v: M.bush(st, se, 3 + v * 5), 64, 48, 18)
for se in ('summer', 'winter'):
  add(f'house_{se}', lambda se=se: M.house(se), 232, 152, 44); add(f'hall_{se}', lambda se=se: M.hall(se), 560, 380, 90, plane=12)
  for i in range(3): add(f'house_site{i+1}_{se}', lambda se=se, i=i: M.house(se, stage=i), 232, 152, 44)
for se in ('summer', 'winter'):
  add(f'granary_{se}', lambda se=se: M.granary(se), 360, 240, 64, plane=9); add(f'field_site_{se}', lambda se=se: M.field_site(se), 240, 150, 64); add(f'field_scarecrow_{se}', lambda se=se: M.scarecrow(se), 96, 80, 16)
  for i in range(3): add(f'granary_site{i+1}_{se}', lambda se=se, i=i: M.granary(se, stage=i), 360, 240, 64, plane=9)
for se in ('summer', 'winter'):
  for i in range(6): add(f'windmill_{se}_{i}', lambda i=i, se=se: M.windmill(10 + 15 * i, se), 240, 208, 44)
for kind in M.VILLAGERS:                                      # one sheet per villager is put together by export_unity.py
  for d in range(8):
    for pose, n in M.POSES.items():
      for i in range(n): add(f'villager_{kind}_{pose}_{d}_{i}', lambda kind=kind, pose=pose, i=i, d=d: M.villager(kind, pose, i, 45 * d), 72, 64 if pose in ('chop', 'build') else 56, 14)   # room for a raised axe
for se in ('summer', 'winter'): add(f'barracks_{se}', lambda se=se: M.barracks(se), 360, 290, 64, plane=9)
add('block_house', lambda: M.block(2, 1, .9), 184, 160, 44)
add('block_granary', lambda: M.block(3, 1.35, 1.0), 260, 200, 60)
add('block_barracks', lambda: M.block(3, 1.25, 1.1), 260, 200, 60)
add('block_hall', lambda: M.block(4, 1.9, 1.7, tower=(.5, 4.0)), 340, 320, 80)
if __name__ == '__main__':
    if sys.argv[1] == '--list': print('\n'.join(J)); sys.exit()
    names = [n for n in J if any(n.startswith(p) for p in sys.argv[1:]) and not (os.environ.get('SKIP') and os.path.exists(f'{OUT}/{n}.png'))]
    for n in names:
        fn, w, h, b, k = J[n]; kit.reset(int(os.environ.get('SAMPLES', 8))); fn(); kit.render(f'{OUT}/{n}.png', w, h, b, **k)
