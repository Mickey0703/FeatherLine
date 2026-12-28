using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace FeatherLine {
 public sealed partial class CourtView {
    // Keep the last rendered page intact while the new page enters. Both
    // pools are reused, so navigation does not create a texture or clone UI.
    CanvasGroup currentPage,previousPage;
    RectTransform backdrop,shade;
    void CreateBackdrop(){
        backdrop=(RectTransform)PageLayer().transform;
        backdrop.name="Fixed menu backdrop";backdrop.SetAsFirstSibling();
        RectTransform Layer(Texture texture,Color tint){
            var node=new GameObject("Shade",typeof(RectTransform),typeof(CanvasRenderer),typeof(RawImage));
            var image=node.GetComponent<RawImage>();image.texture=texture;image.color=tint;image.raycastTarget=false;
            var r=image.rectTransform;r.SetParent(backdrop,false);
            r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.sizeDelta=Vector2.zero;
            return r;
        }
        Layer(vignette,Color.white);
        shade=Layer(fade,new Color(.022f,.024f,.054f,.96f));
        shade.anchorMax=Vector2.up;shade.pivot=new Vector2(0,.5f);
    }
    void UpdateBackdrop(){
        bool visible=page!=Page.Play && !feature;
        if(backdrop.gameObject.activeSelf!=visible)backdrop.gameObject.SetActive(visible);
        if(visible)shade.sizeDelta=new Vector2(Mathf.Max(860,canvasW*.67f)*unit,0);
    }
    List<Graphic> spareItems=new List<Graphic>();
    float slideStart;
    bool sliding;
    int heldRow;
    float repeatAt;
    CanvasGroup PageLayer(){
        var go=new GameObject("Menu layer",typeof(RectTransform),typeof(CanvasGroup));
        var r=(RectTransform)go.transform;
        r.SetParent(overlay.transform,false);
        r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.sizeDelta=Vector2.zero;
        return go.GetComponent<CanvasGroup>();
    }
    void BeginSlide(Page next){
        heldRow=0;
        if(currentPage==null)return;
        EndSlide();
        if(next==page || quiet || verify && !pairsCheck || next==Page.Play || page==Page.Play || itemCount==0)return;
        if(previousPage==null)previousPage=PageLayer();
        var old=previousPage;previousPage=currentPage;currentPage=old;
        currentPage.gameObject.SetActive(true);
        currentPage.transform.SetAsLastSibling();
        var pool=items;items=spareItems;spareItems=pool;
        slideStart=NowUI;sliding=true;
    }
    void EndSlide(){
        if(!sliding)return;
        sliding=false;
        previousPage.gameObject.SetActive(false);
        currentPage.alpha=1;
        ((RectTransform)currentPage.transform).anchoredPosition=Vector2.zero;
    }
    void DrawSlide(){
        if(!sliding)return;
        float t=(NowUI-slideStart)/.27f;
        if(t>=1 || quiet){EndSlide();return;}
        float blend=Mathf.SmoothStep(0,1,t);
        previousPage.alpha=1-blend;currentPage.alpha=blend;
    }
    int MenuStep(){
        int sign=(Input.GetKey(KeyCode.DownArrow)?1:0)-(Input.GetKey(KeyCode.UpArrow)?1:0);
        return RepeatRow(sign,NowUI,Input.GetKeyDown(KeyCode.DownArrow)||Input.GetKeyDown(KeyCode.UpArrow));
    }
    int RepeatRow(int sign,float now,bool press){
        if(sign==0){heldRow=0;return 0;}
        if(press || heldRow!=sign){heldRow=sign;repeatAt=now+.34f;return sign;}
        if(now<repeatAt)return 0;
        repeatAt=now+.092f;return sign;
    }
 }
}
