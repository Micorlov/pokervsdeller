using UnityEngine;
using UnityEngine.UI;
using static UnityEngine.Mathf;

namespace Dealer
{
    // Project spinning cylinders onto the overlay in one batch. Heights use
    // constant acceleration and two progressively smaller rebounds on the felt.
    public sealed class ChipFlight : MaskableGraphic
    {
        static readonly Color Brass=new Color(1,.69f,.17f), Cream=new Color(1,.94f,.75f);
        static readonly Color[] Enamel={new Color(.76f,.06f,.12f),new Color(.04f,.23f,.58f),
            new Color(.12f,.105f,.16f),new Color(.76f,.39f,.025f)};
        int count;
        float seconds;
        public void Play(int number,float elapsed)
        {
            raycastTarget=false;
            count=number;
            seconds=elapsed;
            SetVerticesDirty();
        }

        public static float Bounce(float time)
        {
            if(time<=0 || time>=1) return 0;
            float u=time<.70f?time/.70f:time<.92f?(time-.70f)/.22f:(time-.92f)/.08f;
            return 4*u*(1-u)*(time<.70f?1:time<.92f?.0988f:.01306f);
        }
        static Color Lit(Color c,float k)=>new Color(c.r*k,c.g*k,c.b*k,1);
        static void Disc(VertexHelper vh,Vector2 center,float r,float tilt,float spin,float roll,Color enamel)
        {
            const int N=32;
            float f=Abs(Cos(tilt)),thickness=r*.22f*Abs(Sin(tilt));
            Vector2 x=new Vector2(Cos(roll),Sin(roll)), y=new Vector2(-x.y,x.x);
            Vector2 top=center+y*(thickness*.5f);
            Vector2 Point(float a)=>x*(Cos(a)*r)+y*(Sin(a)*r*f);
            void Quad(Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color col)
            {
                int k=vh.currentVertCount;
                vh.AddVert(a,col,Vector2.zero);vh.AddVert(b,col,Vector2.zero);
                vh.AddVert(c,col,Vector2.zero);vh.AddVert(d,col,Vector2.zero);
                vh.AddTriangle(k,k+1,k+2);vh.AddTriangle(k,k+2,k+3);
            }
            const float step=PI*2/N;
            float sheen=.82f+.18f*Cos(spin);
            for(int i=N/2;i<N;i++)
            {
                Vector2 a=top+Point(i*step),b=top+Point((i+1)*step);
                bool notch=Repeat(i+spin/step,4)<1;
                Quad(a,b,b-y*thickness,a-y*thickness,Lit(notch?Brass:enamel,.5f+.35f*Sin(i*.32f)));
            }
            for(int i=0;i<N;i++)
            {
                float a=spin+step*i;
                Vector2 p=Point(a),q=Point(a+step);
                float light=.77f+.23f*Cos(a+roll-1.9f);
                Quad(top+p,top+q,top+q*.88f,top+p*.88f,Lit(Brass,light*1.3f));
                Quad(top+p*.89f,top+q*.89f,top+q*.64f,top+p*.64f,Lit(i%4==0?Cream:enamel,light));
                Quad(top+p*.65f,top+q*.65f,top+q*.56f,top+p*.56f,Lit(Brass,light));
                int n=vh.currentVertCount;
                vh.AddVert(top+p*.57f,Lit(enamel,light),Vector2.zero);
                vh.AddVert(top+q*.57f,Lit(enamel,light),Vector2.zero);
                vh.AddVert(top,Lit(enamel,sheen),Vector2.zero);
                vh.AddTriangle(n,n+1,n+2);
            }
            Quad(top+y*r*f*.43f,top+x*r*.29f,top-y*r*f*.43f,top-x*r*.29f,Cream);
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            float h=rectTransform.rect.height;
            for(int i=0;i<count;i++)
            {
                float u=(seconds-.038f*i)/.74f;
                if(u<=0 || u>=1) continue;
                float side=i%2==0?-1:1;
                float spread=318+14*Sin(2.4f*i);
                float launch=SmoothStep(0,1,(u-.16f)/.84f);
                float x=Lerp(side*spread,31,SmoothStep(0,1,(u-.68f)/.32f));
                float y=Lerp(h*.01f,h*.5f-47,1-Pow(1-launch,2));
                float z=Bounce(Min(1,u*2.7f));
                float lift=Sin(PI*launch);
                float scale=SmoothStep(0,1,u/.086f)*SmoothStep(1,0,(u-.875f)/.125f);
                if(side<0 && y>h*.5f-285 && y<h*.5f-96) scale*=.55f;
                var p=new Vector2(x,y);
                if(u<.34f) WinLight.Bloom(vh,p,27,10,Color.black,.48f*scale,12);
                Disc(vh,p+Vector2.up*(z*63+lift*75),scale*(18+6*lift),1.02f+launch*9+z*3,
                    i+u*7,side*(.1f+launch*2),Enamel[i%4]);
            }
        }
    }
}
