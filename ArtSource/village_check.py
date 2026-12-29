"""python village_check.py OUT summer|winter  a village as the game builds it: hall, houses at every stage, villagers, trees."""
import sys, os, random; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import scene
def village(season):
    r = random.Random(4); taken = {(x, y) for x in range(-3, 2) for y in range(-2, 2)}; it = [('hall_' + season, -.5, -.5)]
    homes = [(-7, -4), (-4, -6), (0, -6), (3, -3), (3, 1), (0, 4), (-4, 4), (-8, 0), (-1, -9), (4, -7), (6, -1)]
    it += [('granary_' + season, -9, -8), ('field_scarecrow_' + season, 6, -11)]; taken |= {(x, y) for x in range(-11, -7) for y in range(-9, -6)} | {(x, y) for x in range(4, 8) for y in range(-12, -9)}
    it += [('land_' + ('soil_snowy' if season == 'winter' else 'ripe'), x, y) for x in (5, 6, 7) for y in (-12, -11, -10)]
    for i, (x, y) in enumerate(homes):                        # x, y: the entrance
        n = {8: 'house_site1_', 9: 'house_site2_', 10: 'house_site3_'}.get(i, 'house_') + season; it.append((n, x + .5, y + .5)); taken |= {(x + a, y + b) for a in (-1, 0, 1) for b in (0, 1)}
    for x in range(-17, 18):
        for y in range(-17, 18):
            d = max(abs(x), abs(y))
            if (x, y) in taken or d < 8 and r.random() > .03 or d >= 8 and r.random() > .33: continue
            k = r.choice(['oak_1', 'oak_2', 'birch_1', 'pine_1', 'pine_2', 'birch_2']); it.append((f'tree_{k}_{season}' if r.random() < .75 else f'bush_{r.choice(["ripe", "picked"]) if season == "summer" else "picked"}_1_{season}', x + r.uniform(-.16, .16), y + r.uniform(-.1, .1)))
    for (x, y), c, d in zip([(-5, -2), (-3, -.6), (1.5, -4.5), (-1, -9), (5.3, -1), (3.4, -7.4), (-6, 2.4), (-2, -4), (2.6, -.6)], ['red', 'blue', 'cream'] * 3, ['NE', 'SE', 'SW', 'NW', 'NE', 'SE', 'SW', 'NE', 'SE']): it.append((f'villager_{c}_walk_{d}_{r.randrange(8)}', x, y))
    ground = lambda x, y: 'paved' if -3 < x < 2 and -3 < y < 2 else 'snow' if season == 'winter' else 'rock' if (x - 10) ** 2 + (y + 6) ** 2 < 9 else 'sand' if (x + 9) ** 2 + (y + 9) ** 2 < 14 else 'grass'
    return scene.draw(-1, -1.5, 1400, 860, ground, it)
if __name__ == '__main__': village(sys.argv[2]).convert('RGB').save(sys.argv[1])
