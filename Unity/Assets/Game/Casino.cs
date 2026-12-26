using UnityEngine;
using UnityEngine.UI;
using static UnityEngine.TextAnchor;

namespace Dealer
{
    public sealed partial class PokerApp
    {
        Panel Art(Transform parent,int cell,float x,float y,float size)
        {
            float d=1f/3;
            return Box(parent,x,y,size,size,"FFFFFF",0,null,"Casino",
                new Rect((cell%3)*d,(2-cell/3)*d,d,d));
        }

        Text Shine(Transform t,string title,float x,float y,float w,float h,int fontSize,string tint=White,TextAnchor anchor=MiddleCenter)
        {
            var label=Label(t,title,x,y,w,h,fontSize,tint,anchor,bold);
            var shadow=label.gameObject.AddComponent<Shadow>();
            shadow.effectDistance=new Vector2(0,-1.5f);
            shadow.effectColor=C("03071AC0");
            return label;
        }

        Panel Plated(Transform t,float x,float y,float w,float h,bool primary,bool disabled=false)
        {
            Box(t,x,y+5,w,h,primary?"1C735C":"050E1D",18);
            if (primary) return Box(t,x,y,w,h,Mint,18);
            var edge=Box(t,x,y,w,h,disabled?"42566C":"718CA5",18);
            Box(edge.transform,2,2,w-4,h-4,disabled?"172438":"203752",16,disabled?"10192B":"11253C");
            return edge;
        }

        void Divider(string title,float y,int size)
        {
            Box(page,24,y+21,154,2,"FACC69",0,"EE901100").horizontal=true;
            Box(page,542,y+21,154,2,"EE901100",0,"FACC69").horizontal=true;
            Icon(page,"diamond",178,y+13,17,Gold);
            Icon(page,"diamond",525,y+13,17,Gold);
            Shine(page,title,198,y,324,44,size,"FFDD8D");
        }
    }
}
