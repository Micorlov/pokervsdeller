using UnityEngine;
using UnityEngine.UI;

namespace Dealer
{
    // Soft light, glints and the rare-hand burst share one untextured UI mesh.
    public sealed class WinLight : MaskableGraphic
    {
        int category, mask;
        float progress;
        static readonly Color Amber = new Color(1,.66f,.19f);
        static readonly Color Pearl = new Color(1,.96f,.73f);

        public void Configure(int rank,int selected)
        {
            category=rank;
            mask=selected;
            raycastTarget=false;
        }

        public void Animate(float t)
        {
            progress=t;
            SetVerticesDirty();
        }

        internal static void Bloom(VertexHelper vh,Vector2 center,float w,float h,Color tint,float alpha,int sides=20)
        {
            int first=vh.currentVertCount;
            tint.a=alpha;
            vh.AddVert(center,tint,Vector2.zero);
            tint.a=0;
            for(int j=0;j<sides;j++)
            {
                float a=j*(2*Mathf.PI/sides);
                vh.AddVert(center+new Vector2(w*Mathf.Cos(a),h*Mathf.Sin(a)),tint,Vector2.zero);
            }
            for(int j=0;j<sides;j++) vh.AddTriangle(first,first+1+j,first+1+(j+1)%sides);
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            float h=rectTransform.rect.height;
            float envelope=Mathf.Sin(Mathf.PI*progress);
            Vector2 origin=new Vector2(0,372-h/2);
            if(category>=6)
            {
                Bloom(vh,origin,360,300,Amber,.26f*envelope);
                Bloom(vh,new Vector2(0,h*.06f),350,150,Amber,.16f*envelope);
            }
            for(int i=0;i<5;i++)
            {
                if((mask & (1<<i))==0) continue;
                float pulse=Mathf.Clamp01(1-Mathf.Abs(1.4f*progress-.1f*i-.35f)*3);
                Vector2 card=origin+Vector2.right*((i-2)*136);
                Bloom(vh,card,115,62,Amber,pulse*.74f);
                Vector2 glint=card+Vector2.right*52;
                Bloom(vh,glint,48,6,Pearl,pulse,4);
                Bloom(vh,glint,7,50,Pearl,pulse,4);
            }
            if(category>=6)
            {
                // Reflections race along the upper and lower edges of the hand.
                float scan=Mathf.SmoothStep(0,1,progress/.76f)*780-390;
                for(int i=0;i<2;i++)
                {
                    var p=new Vector2(i==0?scan:-scan,origin.y-(i==0?0:176));
                    Bloom(vh,p,143,7,Amber,.84f*envelope);
                    Bloom(vh,p,70,3,Pearl,.98f*envelope);
                    Bloom(vh,p,6,43,Pearl,.76f*envelope);
                }
            }
            if(category<7) return;
            bool royal=category==9;
            if(royal)
            {
                // Frame the hand in warm light, leaving controls and ranks readable.
                Bloom(vh,new Vector2(0,h*.19f),355,390,Amber,.25f*envelope);
                for(int i=0;i<2;i++)
                    Bloom(vh,new Vector2(i==0?-344:344,0),95,h*.56f,Amber,envelope*.8f);
            }
            for(int i=0;i<(royal?82:34);i++)
            {
                float u=(progress-(i%7)*.031f)*1.24f;
                if(u<=0 || u>=1) continue;
                float vx=Mathf.Sin(i*2.4f)*325;
                float vy=(.52f+.46f*Mathf.Repeat(i*.618f,1))*(royal?1.42f:.86f)*h;
                var p=origin+new Vector2(vx*u,u*(vy-u*h*.52f));
                if(p.y>-.055f*h && p.y<.075f*h && Mathf.Abs(p.x)<258) continue;
                if(p.y>h*.49f) continue;
                float fade=Mathf.Sin(u*Mathf.PI);
                var tint=i%3==0 ? Pearl : Amber;
                Bloom(vh,p,12,12,tint,fade*.58f,8);
                Bloom(vh,p,4,9,tint,fade,4);
                if(royal)
                {
                    Bloom(vh,p,12,3,Pearl,fade,4);
                    var velocity=new Vector2(vx,vy-u*h*1.04f);
                    for(int k=1;k<=3;k++) Bloom(vh,p-velocity*(.006f*k),4-k,5-k,tint,fade*(.55f-.12f*k),5);
                }
            }
        }
    }
}
