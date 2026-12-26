using UnityEngine;

namespace Dealer
{
    public sealed partial class PokerApp
    {
        DealerActor actor, priorActor;
        readonly Material[] lighting = new Material[4];
        public static readonly string[] Venues = { "Miami", "Vegas", "Monaco", "Dubai" };
        static readonly string[] Trim = { "FF9A91", "C797FF", "B0CDFF", "FFD184" };
        int Venue => view==View.Practice ? 0 : player.room;

        Panel HostStage(float height, bool table)
        {
            float size = table ? height*.26f-7 : Mathf.Min(596,height*1.52f);
            float center = table ? W/2 : 537;
            var stage = Box(page,0,96,W,height,"FFFFFF",0,null,Venues[Venue],
                table ? new Rect(0,0,1,1) : new Rect(.06f,.78f,.88f,.215f));
            if(!player.reduced)
            {
                if(!lighting[Venue])
                {
                    var material=new Material(Resources.Load<Shader>("LivingRoom"));
                    material.SetFloat("_Venue",Venue);
                    lighting[Venue]=material;
                }
                stage.material=lighting[Venue];
            }
            if(table)
            {
                FeltOverlay(stage.transform,W,height*.285f,height*.715f);
                // Place the patrons at the far tables. The two pools of reflected light
                // sit behind the croupier, never over the active cards.
                for(int side=0;side<2;side++)
                {
                    int pair=(Venue+side+1)%4;
                    float y=height*(Venue==0?.185f:.176f);
                    float partySize=Mathf.Min(90,height*.067f);
                    float x=side==0?123:597;
                    if(Venue==1) x+=side==0?-25:25;
                    if(Venue==3) x+=side==0?-17:17;
                    var uv=new Rect(.005f+.5f*(pair%2),.505f-.5f*(pair/2),.49f,.49f);
                    Box(stage.transform,x-partySize*.5f,y-partySize*.85f,partySize,partySize,
                        Venue==0?"E7C4E0FF":Venue==1?"CDABEFFF":"D6C8DDFF",0,null,"Guests",uv);
                    Box(stage.transform,x-partySize*.5f,y-.038f*partySize,partySize,.51f*partySize,
                        "CB977931",0,"5D3E2600","Guests",new Rect(uv.x,uv.y+.44f,.49f,-.44f));
                }
                if(!player.reduced)
                    Node(stage.transform,"Skyline",0,0,W,height*.26f).gameObject.AddComponent<Neon>().city=Venue;
            }
            else
                Box(stage.transform,0,0,W,height,"060D3200",0,"040923E0").horizontal = true;
            if(priorActor && priorActor.Matches(Venue,player.reduced,size,table))
            {
                actor=priorActor;
                actor.Transfer(stage.transform);
                return stage;
            }
            var body = Node(stage.transform,"Dealer",center-size/2,8,size,size);
            actor = body.gameObject.AddComponent<DealerActor>();
            actor.Bind(speech,player.reduced,Mathf.Min(1,(height-8)/size),Mathf.Min(1,.5f+(W-center)/size));
            actor.DressFor(Venue);
            return stage;
        }
    }
}
