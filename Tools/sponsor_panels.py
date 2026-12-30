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
