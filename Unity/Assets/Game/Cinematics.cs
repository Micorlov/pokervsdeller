using System.Collections;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Dealer
{
    public sealed partial class PokerApp
    {
        // Admission only runs for a new table selected from the lobby. Resume,
        // rematch and redraw go straight to the existing hand.
        bool entering;
        IEnumerator Arrival(RectTransform owner)
        {
            var scene=Node(owner,"Arrival",0,0,W,H);
            var group=scene.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts=false;
            var tint=Trim[Venue];
            Box(scene,0,0,W,H,"020613BC",0,"020617F8");
            float y=H*.47f;
            var poster=Node(scene,"Panorama",0,y-161,W,322);
            var skyline=Box(poster,0,0,W,322,"FFFFFF",0,null,"Rooms",
                new Rect(0,.875f-.25f*Venue-.122f,1,.244f));
            Box(poster,0,0,W,322,"03041500",0,"030616EB");
            Box(poster,0,0,W,3,tint);
            Box(poster,0,319,W,3,tint);
            var city=Shine(poster,Career.Cities[Venue].ToUpperInvariant(),16,193,688,118,68);
            var beam=Box(poster,0,317,180,7,"FFD58B00",0,"FFFCDF").rectTransform;
            beam.GetComponent<Panel>().horizontal=true;
            var tail=Box(poster,0,317,180,7,"FFFCDF",0,"FFD58B00");
            tail.horizontal=true;
            for(float time=0;time<.72f;time+=Time.unscaledDeltaTime)
            {
                if(!owner || !owner.gameObject.activeInHierarchy) yield break;
                float t=time/.72f;
                group.alpha=1-SmoothStep(0,1,(t-.56f)/.44f);
                float drift=1-Pow(1-t,3);
                poster.anchoredPosition=new Vector2(W/2,-y-56*(1-drift));
                beam.anchoredPosition=new Vector2(-90+t*970,-320);
                tail.rectTransform.anchoredPosition=beam.anchoredPosition+Vector2.right*180;
                city.rectTransform.localScale=Vector3.one*(.87f+.13f*drift);
                skyline.rectTransform.localScale=new Vector3(1.17f-.17f*drift,1,1);
                yield return null;
            }
            if(scene) Destroy(scene.gameObject);
        }

        IEnumerator WinningTitle(RectTransform owner,int rank)
        {
            var badge=Node(owner,"Rare hand",21,H-455,678,57);
            var fade=badge.gameObject.AddComponent<CanvasGroup>();
            fade.blocksRaycasts=false;
            Box(badge,0,0,678,57,"FFE8A6",22,"BA782D");
            Box(badge,2,2,674,53,"3A2947",21,"110E27");
            var label=Shine(badge,Showdown.Describe(round.seats[0].score).ToUpperInvariant(),74,0,530,56,29);
            for(int i=0;i<2;i++)
            {
                Icon(badge,rank==9?"trophy":"diamond",i==0?25:618,11,35,Gold);
                Box(badge,i==0?70:542,27,66,2,i==0?"FFD479":"FFD47900",0,i==0?"FFD47900":"FFD479").horizontal=true;
            }
            for(float s=0;s<1;s+=Time.unscaledDeltaTime/(rank==9?2.2f:1.55f))
            {
                if(!owner || !owner.gameObject.activeInHierarchy) yield break;
                fade.alpha=SmoothStep(0,1,s/.10f)*SmoothStep(1,0,(s-.79f)/.21f);
                label.color=Color.Lerp(C(Gold),Color.white,Pow(Max(0,Sin(PI*2*s)),4));
                badge.localScale=Vector3.one*(1+.035f*Sin(PI*s*3)*(1-s));
                yield return null;
            }
            if(badge) Destroy(badge.gameObject);
        }
    }
}
