"""Rebuild the embedded, renamed Chinese fonts locally from licensed originals."""
from fontTools.ttLib import TTFont
from fontTools import subset
from fontTools.varLib.instancer import instantiateVariableFont
from pathlib import Path
from fontTools.pens.recordingPen import DecomposingRecordingPen
from fontTools.pens.ttGlyphPen import TTGlyphPen
from PIL import Image, ImageDraw, ImageFont

src=Path('Scratch/Type')
base=Path('Game/Assets/FeatherLine')
chars=set(''.join(f.read_text(encoding='utf8') for f in base.rglob('*.cs')))
chars.update(chr(i) for i in range(32,127))
chars={c for c in chars if c.isprintable()}
# Unity legacy Text uses one face per paragraph. Share Latin outlines and
# advances across all three Chinese weights, including inline keyboard hints.
latin_chars={chr(i) for i in range(32,127)}|set('×–·←↑→↓−‹›')
def compose(f,latin):
 assert f['head'].unitsPerEm==latin['head'].unitsPerEm
 glyphs=latin.getGlyphSet()
 source=latin.getBestCmap()
 target=f.getBestCmap()
 for code in sorted(set(source)&set(target)):
  key=source[code]
  drawing=DecomposingRecordingPen(glyphs)
  glyphs[key].draw(drawing)
  pen=TTGlyphPen(None)
  drawing.replay(pen)
  # Map to a fresh glyph to avoid changing a shared CJK punctuation alias.
  name='latin%04X'%code
  f['glyf'][name]=pen.glyph()
  f['hmtx'][name]=latin['hmtx'][key]
  if 'vmtx' in f:f['vmtx'][name]=f['vmtx'][target[code]]
  for table in f['cmap'].tables:
   if table.isUnicode() and code in table.cmap:table.cmap[code]=name
 for rec in f['name'].names:
  if rec.nameID==0:
   rec.string=(rec.toUnicode()+' / '+latin['name'].getDebugName(0)).encode(rec.getEncoding())

def save(f,name,weight,chars=chars,latin=None):
 missing=chars-set(map(chr,f.getBestCmap()))
 if missing: raise ValueError((name,sorted(missing)))
 s=subset.Subsetter();s.populate(text=''.join(sorted(chars)));s.subset(f)
 if 'fvar' in f:instantiateVariableFont(f,{'wght':weight},inplace=True)
 if latin:compose(f,latin)
 for rec in f['name'].names:
  if rec.nameID in (1,2,3,4,6,16,17):
   rec.string=('Regular' if rec.nameID in (2,17) else name).encode(rec.getEncoding())
 f.save(base/f'Resources/Type/{name}.ttf')
 print(name,'glyphs',len(f.getBestCmap()))

save(TTFont(src/'Montserrat.ttf'),'CourtLatin',550,latin_chars)
latin=TTFont(base/'Resources/Type/CourtLatin.ttf')
for name,weight in [('CourtSC',450),('CourtMenu',550),('CourtDisplay',780)]:
 save(TTFont(src/'Noto.full.ttf'),name,weight,latin=latin)

# The LED shader samples four columns of 256 x 128 cells, top row first.
atlas=Image.new('L',(1024,1024))
draw=ImageDraw.Draw(atlas)
digits=ImageFont.truetype(str(base/'Resources/Type/CourtLatin.ttf'),68)
caption=ImageFont.truetype(str(base/'Resources/Type/BarlowSemiCondensed-Bold.ttf'),31)
second=ImageFont.truetype(str(base/'Resources/Type/BarlowSemiCondensed-Bold.ttf'),25)
for seconds in range(26):
 x,y=seconds%4*256,seconds//4*128
 for label,cx,cy,font in [('READY',70,45,caption),('TO SERVE',70,76,second),(str(seconds),197,60,digits)]:
  l,t,r,b=draw.textbbox((0,0),label,font=font)
  draw.text((x+cx-(l+r)//2,y+cy-(t+b)//2),label,font=font,fill=255)
atlas.save(base/'Resources/ServiceDigits.png')
