"""Rebuild the embedded, renamed Chinese fonts locally from licensed originals."""
from fontTools.ttLib import TTFont
from fontTools import subset
from fontTools.varLib.instancer import instantiateVariableFont
from pathlib import Path

src=Path('Scratch/Type')
base=Path('Game/Assets/FeatherLine')
chars=set(''.join(f.read_text(encoding='utf8') for f in base.rglob('*.cs')))
chars.update(chr(i) for i in range(32,127))
chars={c for c in chars if c.isprintable()}
def save(f,name,weight,chars=chars):
 missing=chars-set(map(chr,f.getBestCmap()))
 if missing: raise ValueError((name,sorted(missing)))
 s=subset.Subsetter();s.populate(text=''.join(sorted(chars)));s.subset(f)
 if 'fvar' in f:instantiateVariableFont(f,{'wght':weight},inplace=True)
 for rec in f['name'].names:
  if rec.nameID in (1,2,3,4,6,16,17):
   rec.string=('Regular' if rec.nameID in (2,17) else name).encode(rec.getEncoding())
 f.save(base/f'Resources/Type/{name}.ttf')
 print(name,'glyphs',len(f.getBestCmap()))

for name,weight in [('CourtSC',450),('CourtMenu',550),('CourtDisplay',780)]:
 save(TTFont(src/'Noto.full.ttf'),name,weight)
save(TTFont(src/'Montserrat.ttf'),'CourtLatin',550,{chr(i) for i in range(32,127)}|{'×','–','·'})
