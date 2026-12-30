using UnityEngine;
using UnityEngine.UI;

namespace FeatherLine {
 public sealed partial class CourtView {
    // Pick the role at the call site. Font size never changes the role.
    Font ui,menuFont,chineseTitle,latinFont,displayFont,playerNameFont,compactNameFont,scoreFont,scoreBold,numberFont;
    Font rankingFont=>compactNameFont;
    Font roomCodeFont=>latinFont;
    // A single visual gap; keep all six digits intact for paste, copy and transport.
    static string RoomCode(string digits)=>digits!=null && digits.Length==6?digits.Insert(3," "):digits;
    // Logical pixels, before display scaling and scoreboard animation.
    Font DataFace(int size)=>size>=24?scoreBold:scoreFont;
    void LoadTypography(){
        ui=Resources.Load<Font>("Type/CourtSC");
        chineseTitle=Resources.Load<Font>("Type/CourtDisplay");
        menuFont=Resources.Load<Font>("Type/CourtMenu");
        latinFont=Resources.Load<Font>("Type/CourtLatin");
        numberFont=Resources.Load<Font>("Type/CourtMono");
        scoreFont=Resources.Load<Font>("Type/D-DIN");
        scoreBold=Resources.Load<Font>("Type/D-DIN-Bold");
        displayFont=Resources.Load<Font>("Type/BarlowCondensed-ExtraBoldItalic");
        playerNameFont=Resources.Load<Font>("Type/BarlowSemiCondensed-Bold");
        compactNameFont=Resources.Load<Font>("Type/BarlowSemiCondensed-SemiBold");
    }
    void Words(float x,float y,float width,string value,int size,Color color,TextAnchor align=TextAnchor.MiddleLeft,Font face=null){
        Type(x,y,width,size*1.6f,value,size,face??ui,color,align);
    }
    // Chinese faces contain the same Montserrat glyphs as CourtLatin. Mixed lines keep native wrapping.
    Font InterfaceFace(string value,Font face){
        if(face==playerNameFont || face==compactNameFont){
            foreach(char c in value??"")if(c>127 && c!='·')return menuFont;
            return face;
        }
        if(!latinFont || string.IsNullOrEmpty(value) || (face!=ui && face!=menuFont && face!=chineseTitle))return face;
        foreach(char ch in value)
            if(ch>127 && "×–·←↑→↓−‹›".IndexOf(ch)<0)return face;
        return latinFont;
    }
    void Type(float x,float y,float width,float height,string value,int px,Font font,Color tint,
              TextAnchor align=TextAnchor.MiddleLeft){
        font=font==scoreFont?DataFace(px):InterfaceFace(value,font);
        var e=Block<Text>(x,y,width,height,tint);
        e.lineSpacing=1;e.font=font;e.fontStyle=FontStyle.Normal;
        e.fontSize=Mathf.RoundToInt(px*unit);e.alignment=align;
        e.horizontalOverflow=HorizontalWrapMode.Overflow;e.verticalOverflow=VerticalWrapMode.Overflow;
        e.text=value;
    }
    float NameWidth(string text,int size=NameSize,Font font=null){
        if(font==null)font=playerNameFont;
        font=font==scoreFont?DataFace(size):InterfaceFace(text,font);
        int px=Mathf.Max(1,Mathf.RoundToInt(size*unit));
        font.RequestCharactersInTexture(text,px,FontStyle.Normal);
        float width=0;
        foreach(char c in text)
            width+=font.GetCharacterInfo(c,out var glyph,px,FontStyle.Normal)?glyph.advance:px;
        return Mathf.Ceil(width/unit)+4;
    }
    // Keep Chinese labels, athlete names, Latin units and numerical runs on one baseline.
    void Runs(float x,float y,float w,float h,int size,Color color,TextAnchor align,params (string text,Font face)[] parts){
        float length=0;
        do{
            length=0;
            foreach(var part in parts)length+=NameWidth(part.text,size,part.face)-4;
            if(length<=w || size<=12)break;
            size--;
        }while(true);
        if(align==TextAnchor.MiddleRight)x+=w-length;
        if(align==TextAnchor.MiddleCenter)x+=(w-length)*.5f;
        foreach(var part in parts){
            float width=NameWidth(part.text,size,part.face)-4;
            Type(x,y,width,h,part.text,size,part.face,color);
            x+=width;
        }
    }
 }
}
