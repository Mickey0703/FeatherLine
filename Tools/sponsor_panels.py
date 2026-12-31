"""Bake the fictional rear-end LED artwork using the embedded game typefaces."""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont

root=Path(__file__).resolve().parents[1]/"Game/Assets/FeatherLine/Resources"
for i,(name,tag,bg,accent) in enumerate([
    ("Aster","OPTICS","#0c2344","#68ddff"),
    ("Kivo","PERFORMANCE","#651737","#ff966a"),
    ("Orbis","MOTION LAB","#103735","#7ce2c6"),
    ("Tempo","SPORT","#282355","#d0baff")]):
    board=Image.new("RGB",(1024,464),bg)
    pen=ImageDraw.Draw(board)
    for j in range(3):
        x=72+49*j
        if i==0:
            pen.polygon([(x,300),(x+61,164),(x+90,164),(x+30,300)],fill=accent)
        elif i==1:
            pen.line([(x,148),(x+68,232),(x,316)],fill=accent,width=22)
        elif i==2:
            pen.arc((71+23*j,135+23*j,265-23*j,329-23*j),45,345,fill=accent,width=15)
        else:
            pen.rounded_rectangle((x+32,190-24*j,x+62,274+24*j),radius=14,fill=accent)
    font=ImageFont.truetype(str(root/"Type"/("BarlowCondensed-ExtraBoldItalic.ttf" if i%2 else "CourtLatin.ttf")),184 if i%2 else 156)
    pen.text((305,195),name.upper(),font=font,anchor="lm",fill="#f5f7fb")
    small=ImageFont.truetype(str(root/"Type/CourtLatin.ttf"),43)
    pen.text((314,318)," ".join(tag),font=small,anchor="lm",fill=accent)
    board.save(root/(name+".png"))

# Bespoke courtside marks. Work at final screen aspect, with space at both ends.
def label(x,y,text,size,ink,italic=False):
    face="BarlowCondensed-ExtraBoldItalic.ttf" if italic else "CourtLatin.ttf"
    font=ImageFont.truetype(str(root/"Type"/face),size)
    pen.text((x,y),text,font=font,anchor="mm",fill=ink)

for name,bg in [("Strata","#102438"),("Cove","#d3eee9"),("Sora","#162b41"),("Nami","#241951")]:
    board=Image.new("RGB",(1024,464),bg)
    pen=ImageDraw.Draw(board)
    if name=="Strata":
        for i in range(5):
            y=48+i*18
            pen.line([(320,y+80),(463,y),(550,y+53),(621,y+16),(708,y+80)],"#58c7ec",9)
        label(512,298,"S T R A T A",122,"#ffffff")
    elif name=="Cove":
        for i in range(3):
            pen.arc((42+31*i,99+31*i,308-31*i,365-31*i),35,325,"#096561",20)
        label(638,217,"cove",248,"#092e3d")
    elif name=="Sora":
        for j in range(3):
            y=126+j*65
            pen.polygon([(78,y+64),(213,y),(343,y+64),(213,y+32)],fill=("#c5e1ec","#86b3ca","#507da0")[j])
        label(655,227,"SORA",151,"#d4e5ef")
    else:
        import math
        for j in range(7):
            pen.line([(x,340+j*17+int(47*math.sin(x*.011+j*.14))) for x in range(1024)],"#b190ff",8)
        label(512,164,"N A M I",168,"#f2eeff")
    board.save(root/(name+".png"))

# The hanging fascia is 2.28 m by 0.46 m. Extend the background, never the logo.
for name in ("Final","Rail","Strata","Sora","Nami","Cove"):
    src=Image.open(root/(name+".png")).convert("RGB")
    src.thumbnail((1140,230),Image.Resampling.LANCZOS)
    board=Image.new("RGB",(1140,230),src.getpixel((0,0)))
    x=(board.width-src.width)//2
    board.paste(src,(x,0))
    for edge,start,end in [(0,0,x),(src.width-1,x+src.width,board.width)]:
        board.paste(src.crop((edge,0,edge+1,src.height)).resize((end-start,230)),(start,0))
    board.save(root/(name+"Wide.png"))
