"""汉阙原画与控件的离线制版。只依赖 Pillow，游戏运行时不执行。"""
from math import sin, cos, atan2, hypot
from pathlib import Path
from random import Random
from PIL import Image, ImageDraw, ImageChops, ImageFilter, ImageColor

OUT = Path(__file__).resolve().parents[2] / 'assets/images/ui/ink'
OUT.mkdir(parents=True, exist_ok=True)
rng = Random(184)
rand = rng.uniform
S = 3


def paper(w, h, color=None):
    global im, pen
    im = Image.new('RGBA', (w*S, h*S), color)
    pen = ImageDraw.Draw(im)


def point(x, y):
    return round(x*S), round(y*S)


def poly(color, pts):
    pen.polygon([point(x, y) for x, y in pts], color)


def line(color, pts, w=1):
    pen.line([point(x, y) for x, y in pts], color, max(1, round(w*S)), joint='curve')


def oval(color, x, y, rx, ry):
    pen.ellipse([point(x-rx, y-ry), point(x+rx, y+ry)], color)


def mix(a, b, t):
    return tuple(round(x+(y-x)*t) for x, y in zip(ImageColor.getrgb(a), ImageColor.getrgb(b)))


def noise(size, strength):
    return Image.frombytes('L', size, bytes(max(0, min(255, int(rng.gauss(128, strength))))
                                          for _ in range(size[0]*size[1])))


def finish(name, grain=0):
    result = im.resize((im.width//S, im.height//S), Image.Resampling.LANCZOS)
    if grain:
        alpha = result.getchannel('A')
        texture = noise(result.size, grain)
        for scale in (4, 19, 53):
            wash = noise((max(1, result.width//scale), max(1, result.height//scale)), grain*.55)
            texture = ImageChops.add(texture, wash.resize(result.size, Image.Resampling.BICUBIC), offset=-128)
        result = ImageChops.add(result.convert('RGB'), texture.convert('RGB'), offset=-128)
        result.putalpha(alpha)
    result.save(OUT / (name + '.png'))


def rough(a, b, scatter):
    x, y = a
    u, v = b
    length = hypot(u-x, v-y)
    if length < 2:
        return [a]
    mid = ((x+u)/2 + rand(-1, 1)*length*scatter, (y+v)/2 + rand(-1, 1)*length*scatter)
    return rough(a, mid, scatter) + rough(mid, b, scatter)


def ridge(points, ink, end, depth):
    pts = []
    for a, b in zip(points, points[1:]):
        pts.extend(rough(a, b, .123))
    pts.append(points[-1])
    poly(ink, pts + [(815, end), (-15, end)])
    for i, (x, y) in enumerate(pts):
        if i % 2:
            continue
        # 干笔皴擦山脊，每一笔从实到虚。
        h = min(end-y, rand(8, 111)*depth)
        tint = mix(ink, '#fff3d5', rand(.02, .16))
        poly(tint, [(x, y+1), (x+rand(2, 10), y+7), (x-h*.48+rand(-5, 12), y+h)])
        for _ in range(3):
            length = rand(1, 10)*depth
            line(ink, [(x, y+2), (x+rand(-1, 2), y-length)], rand(.3, 2))


def haze(y, height, tint, opacity, ramp=False):
    mask = Image.new('L', im.size)
    brush = ImageDraw.Draw(mask)
    for i in range(height*S):
        w = i/(height*S)
        val = w if ramp else sin(w*3.14159)
        brush.line([point(0, y+i/S), point(800, y+i/S)], int(opacity*val**.8))
    im.paste(tint, (0, 0, *im.size), mask)


def tower(x, y, s, color, floors=2):
    def local(pts):
        return [(x+a*s, y+b*s) for a,b in pts]
    poly(color, local([(-19, 4), (-13,-17), (13,-17), (19,4)]))
    for k in range(floors):
        off = -14-k*16
        width = 24-k*3
        for p in (-12,-8,-4,0,4,8,12):
            line(color, local([(p,off),(p,off-11)]), 1.5*s)
        poly(color, local([(-15,off), (15,off), (15,off-4), (-15,off-4)]))
        roof = [(-width,-15),(-width+4,-12),(-16,-12),(-9,-16),(-5,-20),(5,-20),
                (9,-16),(16,-12),(width-4,-12),(width,-15),(width-2,-10),(13,-8),(-13,-8),(-width+2,-10)]
        poly(color, local([(a,b+off) for a,b in roof]))
        line(color, local([(-10,off-22),(-7,off-20),(7,off-20),(10,off-22)]), s)
    line(color, local([(0,off-19),(0,off-29)]), s)
    for p in (-18,19):
        line(color, local([(p,-6),(p,-36)]), .7*s)
        poly('#963b29',local([(p,-35),(p+9,-33),(p+16,-35),(p+10,-30),(p,-31)]))


def pine(x, y, h, color):
    points = [(x, y), (x-h*.08,y-h*.4), (x+h*.09,y-h*.85),(x,y-h)]
    line(color, points, .036*h)
    for i in range(10):
        t = rand(.3, 1)
        side = (-1)**i
        a = x+side*(1.2-t)*rand(.25,.52)*h
        b = y-t*h
        line(color, [(x,y-h*t*.85), (a,b+5), (a+2,b)], .018*h)
        for _ in range(25):
            dx = rand(-.18,.18)
            oval(color,a+dx*h,b+h*(abs(dx)*.21+rand(-.04,.04)),rand(.015,.07)*h,.024*h)


def warrior():
    # 背向江山的持剑旅人。衣褶、肩甲、束发与飘带分层落墨。
    black, light, gold = '#101e23','#354548','#c59a59'
    poly(black,[(544,430),(568,439),(557,477),(547,485),(546,493),(517,494),(519,488),(533,482)])
    poly(black,[(578,433),(600,422),(611,478),(621,486),(624,494),(596,492),(593,481)])
    poly(black,[(553,302),(578,298),(593,310),(610,314),(618,337),(612,365),(601,379),
                (614,411),(657,453),(622,446),(636,461),(607,450),(574,464),(556,451),
                (504,479),(518,455),(494,467),(535,395),(545,372),(527,351),(534,319)])
    for x in range(8):
        a=512+x*15
        poly(light, [(550+x*6,385),(a,454+rand(-9,6)),(a+rand(3,10),446)])
    poly(black, [(552,305),(554,291),(549,271),(553,260),(565,254),(580,261),(586,273),(578,293),(581,306)])
    oval(black,570,251,8,8)
    line(gold, [(561,257),(579,258)], 2)
    line(black, [(554,250),(588,257)], 1.6)
    poly(black,[(577,264),(598,258),(618,267),(665,271),(629,274),(610,270),(590,271),(580,279)])
    for k in range(8):
        line(black,[(576,265+k),(602,258+k),(641,275+rand(-6,6)),(673+rand(-18,27),254+rand(-12,12))],.7)
    line('#dfb574',[(554,266),(551,277),(554,283)],1)
    poly(black,[(540,322),(529,346),(519,355),(524,376),(520,386),(529,393),(540,387),(552,348)])
    for k in range(4):
        poly(light,[(529-k*2,325+k*6),(549,312+k*8),(554,320+k*8),(531-k*2,332+k*6)])
        line(gold,[(528-k*2,327+k*6),(549,315+k*8),(554,321+k*8)],1)
    for k in range(5):
        line('#ac8352', [(524,357+k*4),(536,360+k*4)],.8)
    poly('#374447',[(504,395),(515,401),(372,488),(390,470)])
    line('#f8e8bd',[(513,402),(372,488)],1.8)
    line(black,[(505,395),(556,365)],6)
    line(gold,[(498,386),(508,392),(516,405),(525,411)],4)
    line(gold,[(550,368),(555,365)],7)
    poly(black,[(521,378),(531,376),(537,387),(527,392),(519,390)])
    # 披风根部为暗朱，外缘为亮朱。
    cape=[(539,310),(547,295),(579,291),(602,303),(643,316),(688,304),(735,311),(792,289),
          (749,323),(708,329),(765,332),(705,347),(693,367),(733,390),(767,387),(714,402),
          (677,390),(636,390),(663,406),(710,419),(655,421),(613,408),(587,385),(559,366),(554,326)]
    poly('#712323',cape)
    poly('#bd3926',[(542,310),(547,295),(575,293),(601,305),(640,318),(687,305),(733,311),(790,289),
                    (750,318),(687,326),(659,346),(609,335),(566,318)])
    poly('#a32b20',[(559,318),(593,338),(653,360),(693,351),(683,371),(721,392),(753,390),
                    (717,400),(675,385),(635,386),(601,372),(619,399),(648,418),(606,402),(561,361)])
    for pts in [[(549,301),(590,314),(640,324),(687,313),(729,320)],[(565,316),(624,360),(678,366)],
                [(564,335),(603,355),(628,380)],[(588,368),(609,399),(621,402)]]:
        line('#de5931',pts,1.6)
    for _ in range(14):
        x,y=rng.choice(cape[6:18])
        line('#a33322',[(x-3,y),(x+rand(6,42),y-rand(-7,14))], rand(.25,1))


def landscape():
    paper(800,600,'#f4ecd7')
    haze(0,300,'#e3c697',95)
    oval('#c64b32',566,161,91,91)
    for _ in range(78):
        x,y=rand(320,815),rng.choice([rand(110,130),rand(190,215),rand(237,255)])
        w=rand(8,100)
        poly(rng.choice(['#f0e2c8','#f2e6ca']),[(x-w,y),(x,y-rand(.3,2.3)),(x+w*.6,y)])
    ridge([(-10,96),(43,140),(142,213),(258,242),(373,184),(414,195),(496,150),
           (539,209),(630,257),(739,143),(808,108)],'#b9b7a4',388,.4)
    haze(158,231,'#f4edd9',254,True)
    ridge([(-10,209),(143,293),(263,294),(366,266),(473,209),(581,295),(696,208),
           (757,138),(810,171)],'#819796',449,.62)
    haze(211,238,'#f7eedb',255,True)
    ridge([(-10,377),(171,385),(308,341),(365,296),(391,302),(455,266),(506,296),
           (547,331),(643,275),(751,222),(810,182)],'#47656b',532,.68)
    for x,y,s in [(449,274,1.22),(394,311,.55),(492,293,.53),(712,249,.65),(741,230,1.08)]:
        tower(x,y,s,'#374e52',3 if x==449 else 2)
    for x in range(325,805,7):
        y=rand(331,375)+55*sin(x/69)
        tower(x,y,rand(.15,.48),'#48646a',1)
    haze(259,224,'#f9efd5',255,True)
    for _ in range(310):
        x,y=rand(0,820),rand(441,539)
        line(rng.choice(['#dae0ce','#efdfc3','#f9f3e1']),[(x,y),(x+rand(5,90),y)],rand(.4,1.5))
    # 左侧留出题字、菜单所需的纸白。
    mask = Image.new('L', im.size)
    d = ImageDraw.Draw(mask)
    for x in range(425*S):
        d.line([(x,0),(x,600*S)],round(249*min(1,(425-x/S)/160)))
    im.paste('#f5edd9',(0,0,*im.size),mask)
    ridge([(-10,407),(86,507),(206,531),(334,448),(369,455),(447,418),(498,433),
           (701,362),(810,257)],'#3e6064',610,.9)
    haze(405,188,'#f5edda',225)
    for i in range(21):
        x=rand(10,165)
        pine(x,523+x*.33,rand(24,89),'#4e6864')
    pine(791,399,136,'#21383b')
    pine(766,418,112,'#21383b')
    warrior()
    ridge([(-10,502),(94,579),(214,620),(398,564),(453,534),(483,496),
           (524,489),(621,489),(709,453),(811,417)],'#17292c',623,.8)
    for _ in range(300):
        x=rand(454,812)
        y=rand(493,607)-max(0,x-604)*.33
        line('#344745',[(x,y),(x-rand(2,32),y+rand(1,18))],rand(.5,2))
    pine(11,569,161,'#203439')
    for _ in range(115):
        x,y=rand(0,810),rand(0,600)
        if (x<330 and y<508) or (x>470 and y<348): continue
        w=rand(2,12)
        poly(rng.choice(['#ac3221','#ce502d','#966031']),[(x,y),(x+w,y-w*.54),(x+w*.44,y+.6)])
    finish('mountains',6)


def ornaments():
    paper(256,54)
    for y in range(5,49):
        x = rand(7,24)+abs(y-26)*.53
        tail = rand(224,246)-abs(y-26)*.52
        line('#ffffff',[(x,y),(126,y-1),(tail,y-rand(0,5))],2)
    for _ in range(190):
        y = rand(4,50)
        line('#ffffff',[(rand(0,55),y),(rand(200,255),y-rand(-2,6))],rand(.2,.8))
    finish('brush')
    paper(128,128,'#142229')
    haze(0,100,'#294144',122)
    finish('lacquer',4)
    paper(40,40)
    for offset in [1,5]:
        line('#c79d63',[(offset,39),(offset,14),(14,offset),(39,offset)],1)
    line('#ffdf95',[(8,33),(8,16),(16,8),(33,8),(28,13),(21,13),(13,21),(13,28),(8,33)],1)
    poly('#dbc08a', [(2,2),(10,2),(6,6),(2,10)])
    poly('#dbb977', [(14,14),(20,14),(14,20)])
    finish('corner')
    paper(80,80)
    for r in [39,35,28]:
        pen.ellipse([point(40-r,40-r),point(40+r,40+r)], outline='#fff6d7',width=S)
    for k in range(32):
        a=k*3.14159/16
        def tick(t, r):
            return 40+cos(t)*r,40+sin(t)*r
        if k%4==0:
            poly('#ffffff',[tick(a,39),tick(a-.125,32),tick(a,25),tick(a+.125,32)])
        else:
            line('#ffffff',[tick(a,30),tick(a,34)],1.6)
    finish('dial')


def insignia():
    # 坐标为 40 单位的镂空徽记，运行时由状态与系别着色。
    white = '#ffffff'
    def draw(pts, w=2):
        line(white,pts,w)
    def mark(pts):
        poly(white,pts)
    def cut(pts):
        poly((0,0,0,0),pts)
    paper(40,40)
    mark([(1,31),(10,17),(14,21),(22,6),(39,31),(25,22),(29,31),(20,24),(13,31),(14,24)])
    draw([(6,34),(34,34)],1.4)
    finish('Earth')
    paper(40,40)
    mark([(17,38),(9,34),(5,27),(6,22),(11,16),(20,7),(22,1),(32,17),(34,24),(31,31),(24,36),
          (28,28),(27,20),(22,14),(21,19),(13,25),(12,31)])
    mark([(20,36),(16,30),(23,22),(25,29)])
    finish('Water')
    paper(40,40)
    mark([(17,38),(7,33),(4,25),(10,12),(12,21),(17,14),(19,6),(17,1),(26,8),(29,18),(35,13),
          (36,25),(32,32),(24,37),(28,29),(22,17),(20,24),(14,30)])
    finish('Fire')
    paper(40,40)
    mark([(2,13),(21,13),(26,10),(24,7),(18,9),(21,5),(26,4),(30,7),(29,13),(25,16),(10,16)])
    mark([(2,19),(31,19),(35,13),(37,19),(34,23),(24,23),(29,29),(27,35),(20,37),(15,33),(21,33),
          (24,30),(20,24),(10,24)])
    mark([(2,29),(16,27),(12,31)])
    finish('Wind')
    paper(40,40)
    mark([(2,3),(9,6),(29,26),(26,29),(6,9)])
    mark([(38,3),(31,6),(11,26),(14,29),(34,9)])
    for s in [-1,1]:
        draw([(20+s*13,22),(20+s*3,32)],3)
        draw([(20+s*8,27),(20+s*16,35)],4)
    finish('battle')
    paper(40,40)
    mark([(4,37),(6,30),(15,25),(15,22),(12,18),(12,12),(18,8),(17,3),(23,3),(22,7),
          (28,11),(28,19),(25,24),(25,26),(35,30),(37,37)])
    cut([(13,26),(20,31),(27,26),(18,37)])
    finish('hero')
    paper(40,40)
    mark([(3,12),(12,5),(20,10),(28,5),(37,12),(34,21),(29,19),(31,35),(9,35),(11,19),(6,21)])
    cut([(12,9),(20,14),(28,9),(20,20)])
    cut([(12,24),(28,24),(28,26),(12,26)])
    finish('armor')
    paper(40,40)
    mark([(5,6),(32,6),(32,27),(28,27),(27,32),(10,32),(6,37),(6,29)])
    cut([(11,13),(27,13),(27,15),(11,15)])
    cut([(11,19),(24,19),(24,21),(11,21)])
    draw([(3,4),(34,4)],3)
    draw([(10,35),(28,35),(31,32),(31,30),(35,30),(35,13)],2)
    finish('scroll')
    paper(40,40)
    mark([(1,6),(8,9),(16,5),(20,1),(25,6),(33,9),(39,6),(35,12),(31,13),(31,33),(35,33),
          (35,36),(24,36),(24,16),(16,16),(16,36),(5,36),(5,33),(9,33),(9,13),(5,12)])
    finish('gate')


def supplies():
    """地图行囊入口纹章。物品本身由 Item.Dat 关联 BMg，不制版。"""
    paper(40,40)
    poly('white', [(11,3),(20,6),(29,3),(25,11),(33,20),(36,29),(31,35),
                   (20,37),(8,35),(4,29),(7,20),(15,11)])
    for y in [11,15]:
        line((0,0,0,0),[(9,y),(31,y)],2)
    poly((0,0,0,0),[(20,18),(27,25),(20,32),(13,25)])
    finish('bag')


if __name__ == '__main__':
    landscape()
    ornaments()
    insignia()
    supplies()
