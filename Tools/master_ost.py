"""Master local stereo sources in Scratch/OST with FFmpeg. No source downloads."""
from pathlib import Path
import json, subprocess, uuid, re
source=Path("Scratch/OST")
dest=Path("Game/Assets/FeatherLine/Resources/ArcAudio")
tracks=["FeatherLine","FirstLight","Velocity","Afterglow","OffCourt","Footwork","RisingStar","RoadToGlory","CentreCourt","DecidingPoint","OneMoreRally","AboveTheNet"]
# Source, offset, seconds. Independent tails so skipping a presentation is safe.
cuts=[(0,0,8),(8,16,5),(5,42,19),(9,33,11),(7,63,12),(10,17,15),(11,56,17)]
def render(name,src,start,duration,short):
    out=dest/(name+".ogg")
    if out.exists() and out.stat().st_mtime>=src.stat().st_mtime:return
    cmd=["ffmpeg","-nostdin","-hide_banner","-ss",str(start),"-t",str(duration),"-i",str(src)]
    fades=f"afade=in:d=0.04,afade=out:st={duration-(.7 if short else 2)}:d={.7 if short else 2}"
    filters=fades+",loudnorm=I=-17:LRA=12:TP=-1.8"
    info=subprocess.run(cmd+["-af",filters+":print_format=json","-f","null","-"],capture_output=True,check=True)
    values=json.loads(re.search(rb'{[^{}]+input_i[^{}]+}',info.stderr)[0])
    if float(values['input_i'])<-45: raise ValueError(name)
    filters+=":linear=true:measured_I={input_i}:measured_TP={input_tp}:measured_LRA={input_lra}:measured_thresh={input_thresh}:offset={target_offset}".format(**values)
    subprocess.run(cmd+["-loglevel","error","-af",filters,"-ar","48000","-c:a","libvorbis","-q:a","7","-y",str(out)],check=True)
    meta=out.with_suffix(".ogg.meta")
    if not meta.exists():
        data=(dest/"HalfCourt.wav.meta").read_text()
        data=re.sub("guid: [a-f0-9]+","guid: "+uuid.uuid4().hex,data)
        meta.write_text(data.replace("loadType: 0","loadType: "+("1" if short else "2")).replace("quality: 1","quality: 0.85"))
    print(name,duration,values['input_i'],out.stat().st_size,flush=True)
if __name__=="__main__":
    for i,title in enumerate(tracks):
        src=source/(title+".wav")
        render(title,src,0,155,False)
        for j,(track,start,duration) in enumerate(cuts):
            if track==i:render("Cut"+str(j),src,start,duration,True)
