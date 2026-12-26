using UnityEngine;
using UnityEngine.UI;
using static UnityEngine.Mathf;

namespace Dealer
{
    // Far-field effects are confined to the windows. The table is a separate layer.
    public sealed class Neon : MaskableGraphic
    {
        public int city;
        static readonly Color Gold=new Color(1,.7f,.31f), Pearl=new Color(1,.98f,.83f);
        protected override void Awake(){base.Awake(); raycastTarget=false;}
        void Update()=>SetVerticesDirty();
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            float t=Time.unscaledTime, h=rectTransform.rect.height;
            Vector2 At(float u,float v)=>new Vector2((u-.5f)*720,h*(.5f-v/.26f));
            void Light(Vector2 p,float w,float r,Color color,float a)=>WinLight.Bloom(vh,p,w,r,color,a,10);
            if(city==0)
            {
                // Distant gulls, staggered wing beats with glides between them.
                for(int j=0;j<4;j++)
                {
                    float f=Repeat(.042f*t+.25f-j*.049f,1);
                    float u=.142f+f*.70f;
                    Vector2 p=At(u,.096f+j*.007f+.013f*Sin(f*6+j*.38f));
                    float alpha=SmoothStep(0,.88f,f*7)*SmoothStep(1,0,(f-.8f)*5);
                    var ink=new Color(.19f,.08f,.13f,alpha);
                    float beat=Sin(t*5+j)*Max(0,Sin(t*1.24f+j));
                    for(int k=-1;k<=1;k+=2)
                    {
                        int n=vh.currentVertCount;
                        vh.AddVert(p,ink,Vector2.zero);
                        vh.AddVert(p+new Vector2(3.5f*k,2+beat),ink,Vector2.zero);
                        vh.AddVert(p+new Vector2(9*k,1+beat*4),ink,Vector2.zero);
                        vh.AddVert(p-Vector2.up*2,ink,Vector2.zero);
                        vh.AddTriangle(n,n+1,n+3);vh.AddTriangle(n+1,n+2,n+3);
                    }
                }
            }
            else if(city==1)
            {
                for(int j=0;j<20;j++)
                {
                    float a=j*PI*.1f+t*.173f;
                    var p=At(.827f+.056f*Cos(a),.122f+.046f*Sin(a));
                    Light(p,8,8,j%2==0?new Color(.41f,.89f,1):new Color(1,.22f,.88f),.7f);
                    Light(p,2,2,Pearl,.95f);
                }
            }
            else if(city==2)
            {
                // Pinpoint crystal glints on paired wall sconces and chandelier.
                for(int j=0;j<16;j++)
                {
                    float x=(j%4<2?.149f:.292f)+.013f*Cos(j*2.4f);
                    float a=Pow(Max(0,Sin(1.95f*t+j*3.84f)),14);
                    var p=At(j%2==0?x:1-x,.108f+.013f*Sin(j*3.51f));
                    Light(p,8,8,Gold,a); Light(p,17,1.3f,Pearl,a);Light(p,1.4f,18,Pearl,a);
                }
            }
            else
            {
                // A distant firework on alternating sides of the skyline.
                for(int j=0;j<2;j++)
                {
                    float a=Repeat(t+3.3f*j,6.6f)/1.78f;
                    if(a>=1) continue;
                    Vector2 origin=At(j==0?.744f:.313f,j==0?.092f:.11f);
                    for(int n=0;n<22;n++)
                    {
                        float angle=2.4f*n, speed=24+20*Repeat(n*.38197f,1);
                        var speedXY=new Vector2(Cos(angle),Sin(angle))*speed;
                        Vector2 p=origin+speedXY*(1-Exp(-3*a))-Vector2.up*(26*a*a);
                        float f=1-a;
                        Light(p,3,3,Gold,.86f*f);
                        Light(p,1.6f,1.6f,Pearl,f);
                        Light(Vector2.Lerp(p,origin,.15f),2,2,Gold,f*f*.7f);
                    }
                }
            }
            for(int j=0;j<2;j++)
            {
                float a=.5f+.5f*Sin(1.7f*t+j*3.4f);
                Light(At(j==0?.17f:.83f,.175f),67,h*.135f,
                    city==1?new Color(.7f,.18f,1):Gold,.06f+.12f*a);
            }
        }
    }
}
