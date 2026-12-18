"""Royal Smash'in ilk 9 bölümü (RoyalLevels.cs), bizim eşyalarla. Çıktı: Resources/Levels/Level1-9.json"""
import json, math, os
OUT = os.path.join(os.path.dirname(__file__), '../../Assets/BoomSmash/Resources/Levels/')
CAN, BOX, WOOD, ICE = 1, 3, 41, 61
KIND = {'D': (CAN,1,1), 'd': (CAN,1,1), 'i': (ICE,1,1), 'Z': (ICE,2,1), 'Y': (ICE,1,2), 'W': (WOOD,1,1),
        'Q': (WOOD,3,1), 'P': (WOOD,2,1), 'I': (WOOD,1,2), 'j': (BOX,1,1)}
# Where Royal Smash paints its boxes, we put our own box, can and crate in the same pattern (c can, b box, w crate).
L = {
 1: (13, ["D...D","DD.DD","dDdDd"], None),
 2: (27, ["...D...","..DDD..",".DdDdD.","DDDDDDD","P.D.P","DDDDDDD","dDdDdDd"], None),
 3: (24, ["Z","ii","ZiZ","i,i,i","ZZZ","i.i.i.i","i.i.i.i"], None),
 4: (37, ["jjjjjj"]*6, ["bbbbbb","cccccc","wwwwww"]*2),
 5: (42, ["jjjjjjj"]*7, ["cbcbwww","bcbcbww","cbcbcbw","bcbcbcb","wbcbcbc","wwbcbcb","wwwbcbc"]),
 6: (37, ["jjjj.jjjj","jjj===jjj"]*3+["jjjj.jjjj"], ["wcwb.bwcw","wcwbbbwcw"]*3+["wcwb.bwcw"]),
 7: (29, ["WWWWW"]*5, None),
 8: (32, ["...Q...","QI.IQ","Y.YI.IY.Y","Y.YI.IY.Y","QQQ"], None),
 9: (45, ["jjjijjj","iiiiiii","ijiiiji","ijiiiji","ijjjjji","ijiiiji","ijiiiji","iiiiiii","jjjjjjj"],
     ["ccc.ccc",".......",".b...b.",".b...b.",".bbbbb.",".b...b.",".b...b.",".......","wwwwwww"]),
}
PAINT = {'c': CAN, 'b': BOX, 'w': WOOD}
v = lambda x, y, z: dict(x=float(x), y=float(y), z=float(z))
for n, (balls, rows, paint) in L.items():
    laid, width = [], 0
    for r in range(len(rows) - 1, -1, -1):
        row, cells, i = rows[r], [], 0
        while i < len(row):
            ch = row[i]
            if ch == '=':
                j = i
                while j < len(row) and row[j] == '=': j += 1
                cells.append((BOX, j - i, 1, ch)); i = j; continue
            if ch in '.,': cells.append((0, 1 if ch == '.' else .5, 0, ch))
            else:
                t, w, h = KIND[ch]
                if ch == 'j' and paint: t = PAINT[paint[r][i]]
                cells.append((t, w, h, ch))
            i += 1
        total = sum(c[1] for c in cells); width = max(width, total); x = -total / 2
        for t, w, h, ch in cells:
            if t:
                cx = x + w / 2
                low = max([b + bh for bx, b, bw, bh, *_ in laid if abs(bx - cx) < (bw + w) / 2 - .05], default=0)
                laid.append((cx, low, w, h, t, ch))
            x += w
    s = math.sqrt(.5)
    objects = [dict(tableId=0, type=t, size=v(w, h, 1), pos=v(cx, low + h / 2, 0),
                    rot=dict(x=-s, y=0., z=0., w=s) if ch == 'd' else dict(x=0., y=0., z=0., w=1.)) for cx, low, w, h, t, ch in laid]
    old = json.load(open(OUT + f'Level{n}.json'))
    table = old['stages'][0]['tables'][0]
    table['pos'], table['dim'], table['rot'] = v(0, 2.9, 0), v(width, 1, 0), dict(x=0., y=0., z=0., w=1.)
    json.dump(dict(levelIndex=n, moveCount=balls, difficulty=0, stages=[dict(objects=objects, tables=[table], blockers=[])]), open(OUT + f'Level{n}.json', 'w'), separators=(',', ':'))
    print(n, len(objects), 'balls', balls, 'width', width, 'height', max(l[1] + l[3] for l in laid))
