"""python village_check.py OUT summer|winter  a village as the game builds it: hall, houses at every stage, villagers, trees."""
import sys, os, random; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import scene; from batch import M
def village(season):
    r = random.Random(4); taken = {(x, y) for x in range(-3, 2) for y in range(-2, 2)}; it = [('hall_' + season, -.5, -.5)]
    homes = [(-7, -4), (-4, -6), (0, -6), (3, -3), (3, 1), (0, 4), (-4, 4), (-8, 0), (-1, -9), (4, -7), (6, -1)]
    it += [('granary_' + season, -9, -8), ('field_scarecrow_' + season, 6, -11)]; taken |= {(x, y) for x in range(-11, -7) for y in range(-9, -6)} | {(x, y) for x in range(4, 8) for y in range(-12, -9)}
    it += [('barracks_' + season, -11, 4), (f'windmill_{season}_0', 8.5, -5.5)]; taken |= {(x, y) for x in range(-14, -9) for y in range(2, 6)} | {(x, y) for x in range(6, 10) for y in range(-7, -4)}   # not in the game yet
    it += [('land_' + ('soil_snowy' if season == 'winter' else 'ripe'), x, y) for x in (5, 6, 7) for y in (-12, -11, -10)]
    for i, (x, y) in enumerate(homes):                        # x, y: the entrance
        n = {8: 'house_site1_', 9: 'house_site2_', 10: 'house_site3_'}.get(i, 'house_') + season; it.append((n, x + .5, y + .5)); taken |= {(x + a, y + b) for a in (-1, 0, 1) for b in (0, 1)}
    for x in range(-17, 18):
        for y in range(-17, 18):
            d = max(abs(x), abs(y))
            if (x, y) in taken or d < 8 and r.random() > .03 or d >= 8 and r.random() > .33: continue
            k = r.choice(['oak_1', 'oak_2', 'birch_1', 'pine_1', 'pine_2', 'birch_2']); it.append((f'tree_{k}_{season}' if r.random() < .75 else f'bush_{r.choice(["ripe", "picked"]) if season == "summer" else "picked"}_1_{season}', x + r.uniform(-.16, .16), y + r.uniform(-.1, .1)))
    for x, y, k, pose, d in ((-5, -2, 'red', 'walk', 0), (-3.6, -.6, 'sky', 'walk', 7), (1.5, -4.5, 'cream', 'walk', 4), (-1, -9, 'red', 'build', 0), (4, -7, 'blue', 'build', 0), (5.3, -1, 'blue', 'walk', 1), (-6, 2.4, 'cream', 'pick', 5),
                             (-2, -4, 'sky', 'idle', 5), (-4.4, -3, 'blue', 'idle', 0), (5, -11, 'cream', 'pick', 5), (-9.5, -3, 'red', 'chop', 7), (-10, 2, 'blue', 'chop', 5), (-6, -7, 'sky', 'walk', 6)): it.append((f'villager_{k}_{pose}_{d}_{r.randrange(M.POSES[pose])}', x, y))
    ground = lambda x, y: 'paved' if -3 < x < 2 and -3 < y < 2 else 'snow' if season == 'winter' else 'rock' if (x - 10) ** 2 + (y + 6) ** 2 < 9 else 'sand' if (x + 9) ** 2 + (y + 9) ** 2 < 14 else 'grass'
    return scene.draw(-1, -1.5, 1400, 860, ground, it)
if __name__ == '__main__': village(sys.argv[2]).convert('RGB').save(sys.argv[1])
