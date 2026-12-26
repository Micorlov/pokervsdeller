using UnityEngine;
using static UnityEngine.TextAnchor;

namespace Dealer
{
    public sealed partial class PokerApp
    {
        static readonly string[] FeltNames={"Venue","Jade","Merlot","Ocean"};
        static readonly string[] FeltColors={"","087D60","93244B","155FA3"};
        static readonly string[] BackNames={"Classic","Ruby","Emerald","Violet"};
        static readonly string[] BackColors={"233D5A","B32042","078464","693CB4"};
        static readonly string[] FaceNames={"Portrait","Simple","Midnight"};

        void FeltOverlay(Transform parent,float width,float y,float height)
        {
            if (player.feltStyle==0) return;
            string tint=FeltColors[player.feltStyle];
            float blend=height*.06f;
            Box(parent,0,y,width,blend,tint+"00",0,tint+"B0");
            Box(parent,0,y+blend,width,height-blend,tint+"B0",0,tint+"70");
        }

        void StyledBack(Transform card,float w,int style)
        {
            float h=w*1.46f;
            string ink=BackColors[style];
            Box(card,0,0,w,h,"FFE7AC",w*.09f,"B58447");
            Box(card,w*.03f,w*.03f,w*.94f,h-w*.06f,ink,w*.07f,Dark);
            Box(card,w*.09f,w*.09f,w*.82f,h-w*.18f,"FBD69B",w*.042f,"BD8E5C");
            Box(card,w*.105f,w*.105f,w*.79f,h-w*.21f,ink,w*.035f,Dark);
            for (int i=0;i<2;i++)
            {
                float y=i==0?.17f:1.16f;
                for (int j=0;j<3;j++) Icon(card,"diamond",w*(.255f+j*.18f),w*y,w*.13f,Gold);
            }
            Icon(card,Suits[style],w*.22f,w*.45f,w*.56f,"FFE7A8");
        }

        void StyleOptions(string heading,float y,string[] options,int selected,System.Action<int> select)
        {
            Label(page,heading,24,y,672,58,29,White,MiddleLeft,bold);
            int step=684/options.Length;
            for (int i=0;i<options.Length;i++)
            {
                int choice=i;
                bool active=i==selected;
                var tile=Plated(page,24+step*i,y+66,step-12,90,active);
                Label(tile.transform,options[i],7,0,step-26,90,25,active?OnMint:White,MiddleCenter,bold);
                Tap(tile,()=>{select(choice); Save(); Redraw();});
            }
        }

        void Style()
        {
            IconButton("chevron-left",24,16,Back);
            Label(page,"Table style",122,12,366,82,42,White,MiddleLeft,bold);
            ActionButton("Reset",509,17,187,72,()=>{
                player.feltStyle=player.backStyle=player.faceStyle=0;
                player.fourColors=false;
                Save();
                Redraw();
            },false);
            float h=318+extra*.30f;
            var frame=Box(page,24,121,672,h+6,"EAC782",25,"826637").transform;
            var preview=Box(frame,3,3,666,h,"FFFFFF",22,null,Venues[Venue],new Rect(0,.29f,1,.435f)).transform;
            FeltOverlay(preview,666,0,h);
            for (int i=0;i<5;i++)
            {
                var card=Node(preview,"Preview",31+i*124,h/2-77,108,158);
                if (i==0) CardBack(card,108);
                else Face(card,(i-1)*13+13-i,108);
            }
            Shine(preview,"PREVIEW   /   "+Career.Cities[Venue].ToUpperInvariant(),10,6,646,57,20,Gold);
            Shine(preview,"Saved automatically for all rooms",10,h-65,646,54,22);
            float y=151+h, step=181+extra*.15f;
            StyleOptions("Table felt",y,FeltNames,player.feltStyle,i=>player.feltStyle=i);
            StyleOptions("Card backs",y+step,BackNames,player.backStyle,i=>player.backStyle=i);
            StyleOptions("Card faces",y+2*step,FaceNames,player.faceStyle,i=>player.faceStyle=i);
            ActionButton("Four-color deck    "+(player.fourColors?"On":"Off"),24,y+3*step+4,672,92,()=>{
                player.fourColors=!player.fourColors;
                Save();
                Redraw();
            },false);
            ActionButton("Done",24,H-113,672,90,Back);
        }
    }
}
