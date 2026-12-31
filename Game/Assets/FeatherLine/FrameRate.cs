using UnityEngine;
using UnityEngine.UI;

namespace FeatherLine {
    public sealed partial class CourtView {
        readonly string[] fpsPositions={"关闭","左上角","右上角","左下角","右下角"};
        int fpsPosition=4,firstFrame;
        double sampleStart;
        Text fpsLabel;
        void ReadFps(){
            fpsPosition=Mathf.Clamp(PlayerPrefs.GetInt(pref+"fpsPosition",4),0,4);
        }
        // Outside both menu layers, so transitions never duplicate the counter.
        void RefreshFps(){
            if(!overlay)return;
            if(fpsPosition==0||newYear!=null){
                if(fpsLabel)fpsLabel.enabled=false;
                sampleStart=0;return;
            }
            if(!fpsLabel){
                var node=new GameObject("FPS",typeof(RectTransform),typeof(CanvasRenderer),typeof(Text),typeof(Shadow));
                node.transform.SetParent(overlay.transform,false);
                fpsLabel=node.GetComponent<Text>();fpsLabel.font=numberFont;
                fpsLabel.raycastTarget=false;fpsLabel.alignment=TextAnchor.MiddleCenter;
                fpsLabel.color=new Color(.91f,.96f,1,.85f);
                var shadow=node.GetComponent<Shadow>();shadow.effectColor=new Color(0,0,0,.85f);
                shadow.effectDistance=new Vector2(1,-1);
            }
            fpsLabel.enabled=true;
            var r=fpsLabel.rectTransform;
            if(r.GetSiblingIndex()!=overlay.transform.childCount-1)r.SetAsLastSibling();
            bool right=fpsPosition==2 || fpsPosition==4,top=fpsPosition<=2;
            r.anchorMin=r.anchorMax=r.pivot=new Vector2(right?1:0,top?1:0);
            float scale=Mathf.Max(unit,.75f);
            r.sizeDelta=new Vector2(96,21)*scale;
            r.anchoredPosition=new Vector2(right?-10:10,top?-2:2)*scale;
            fpsLabel.fontSize=Mathf.RoundToInt(16*scale);
            double now=Time.realtimeSinceStartupAsDouble;
            if(sampleStart==0){
                sampleStart=now;firstFrame=Time.frameCount;fpsLabel.text="-- FPS";
            }else if(now-sampleStart>=.5){
                fpsLabel.text=Mathf.RoundToInt((float)((Time.frameCount-firstFrame)/(now-sampleStart)))+" FPS";
                sampleStart=now;firstFrame=Time.frameCount;
            }
        }
    }
}
