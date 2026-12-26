using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.IO;
using System.Collections.Generic;

namespace Dealer
{
    // Standalone test runner for an isolated player build. No PlayerPrefs or network.
    public sealed partial class DealerActor
    {
        public bool CheckBlink()
        {
            float now=DealerReview.Clock;
            blinkStart=now-3;
            blinkAt=now;
            UpdateBlink(now,0,0);
            float closing=UpdateBlink(now+.05f,0,0);
            Respond(Round.Practice());
            return closing>0 && closing<1 && UpdateBlink(now+.095f,0,0)==1 &&
                UpdateBlink(now+.35f,0,0)==0;
        }

        public bool CheckFace(bool thoughtful)
        {
            // Sample the pause in the story and the punchline in the joke.
            return thoughtful ? body.GetBlendShapeWeight(11)>45 && body.GetBlendShapeWeight(4)>45 :
                body.GetBlendShapeWeight(7)>25 && body.GetBlendShapeWeight(11)<2;
        }

        // Find enclosed transparent components above the shoulders. Flood from
        // the outside so open space along wisps is not a defect.
        public static int HairHoles(Color32[] data,int w)
        {
            int lo=w*53/100, start=w*lo, total=data.Length-start;
            var todo=new int[total];var seen=new bool[total];
            int head=0,tail=0;
            void Add(int i)
            {
                if(i<0 || i>=total || seen[i] || data[i+start].a>=140) return;
                seen[i]=true;todo[tail++]=i;
            }
            for(int x=0;x<w;x++){Add(x);Add(total-w+x);}
            for(int i=0;i<total;i+=w){Add(i);Add(i+w-1);}
            void Fill()
            {
                while(head<tail)
                {
                    int i=todo[head++];
                    Add(i-w);Add(i+w);
                    if(i%w>0) Add(i-1);
                    if(i%w<w-1) Add(i+1);
                }
            }
            Fill();int largest=0;
            for(int i=0;i<total;i++)
            {
                if(seen[i]||data[start+i].a>=140)continue;
                int old=tail;Add(i);Fill();
                largest=Mathf.Max(largest,tail-old);
            }
            return largest;
        }
        public string InspectFrame(int step,bool reduced)
        {
            if(!target.IsCreated() || !skin.shader.isSupported || body.sharedMesh.vertexCount<45000) return "render target or skin";
            foreach(var j in joints)
                if(!float.IsFinite(j.position.sqrMagnitude)) return "nonfinite pose";
            foreach(int arm in new[]{5,12})
                for(int i=arm;i<=arm+1;i++)
                    if(Mathf.Abs(Vector3.Distance(joints[i].position,joints[i+1].position)-
                        Vector3.Distance(DealerModel.Rest[i],DealerModel.Rest[i+1]))>.0001f) return "bone stretch";
            if(!reduced)
            {
                if(step==1 && !(DealTime>.12f && DealTime<1.6f)) return "deal clock";
                if(step==2 && skin.GetVector(Eyes).w<.5f) return "gaze";
                if(step==3 && body.GetBlendShapeWeight(0)<2 && body.GetBlendShapeWeight(1)<2) return "expression";
            }
            else if(lens.enabled || Bone(DealerModel.Joint.Slip).localScale.sqrMagnitude>0) return "reduced mode";
            return "";
        }
    }

    public class DealerReview : MonoBehaviour
    {
        string dir;
        int count,failed;
        Color32[] previous;
        readonly string[] labels={"rest","deal","look","result","speech"};
        void Check(DealerActor actor,int room,int size,int step,bool reduced)
        {
            var rt=(RenderTexture)actor.texture;
            var prior=RenderTexture.active;
            var composite=RenderTexture.GetTemporary(rt.width,rt.height,0,RenderTextureFormat.ARGB32);
            RenderTexture.active=composite;GL.Clear(false,true,Color.clear);
            Graphics.Blit(rt,composite,actor.material);
            RenderTexture.active=composite;
            var raw=new Texture2D(rt.width,rt.height,TextureFormat.RGBA32,false);
            raw.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);
            RenderTexture.active=prior;
            RenderTexture.ReleaseTemporary(composite);
            var data=raw.GetPixels32();
            if(step<0)
            {
                int gap=DealerActor.HairHoles(data,rt.width);
                File.AppendAllText(dir+"/series.csv",$"{room},{-step-1},{gap}\n");
                Destroy(raw);
                return;
            }
            int solid=0,edge=0,face=0,pink=0,diff=0,w=rt.width;
            for(int i=0;i<data.Length;i++)
            {
                var c=data[i];
                if(previous!=null && (previous[i].a!=c.a || previous[i].r!=c.r || previous[i].g!=c.g || previous[i].b!=c.b)) diff++;
                if(c.a<152) continue;
                solid++;
                int x=i%w,y=i/w;
                if(c.g<8 && c.r>243 && c.b>244) pink++;
                if(x==0 || x==w-1 || y==0 || y==w-1) edge++;
                if(x>.45f*w && x<.55f*w && y>.65f*w && y<.76f*w) face++;
            }
            string issue=actor.InspectFrame(step,reduced);
            if(face<.009*w*w || solid<.26*w*w || solid>.79*w*w) issue+=" coverage";
            int holes=DealerActor.HairHoles(data,w);
            if(holes>=4)issue+=" hair";
            if(size==754 || holes>=4) File.WriteAllBytes(dir+"/mask-"+room+"-"+size+"-"+step+".png",raw.EncodeToPNG());
            if(edge>0) issue+=" clipping";
            if(pink>0) issue+=" material";
            if(previous!=null && (reduced ? diff!=0:diff<250)) issue+=" motion";
            bool ok=issue.Length==0;
            count++; if(!ok) failed++;
            var row=$"{PokerApp.Venues[room]},{w},{reduced},{labels[step]},{solid},{edge},{pink},{holes},{diff},{(ok?"PASS":"FAIL")},{issue}";
            File.AppendAllText(dir+"/result.csv",row+"\n");
            if(!ok) Debug.Log("BAD "+row);
            previous=data;
            Destroy(raw);
        }
        public static float Clock=>Time.frameCount/30f;
        public static int talkFrame=-9999;
        public static float Seconds=>(Time.frameCount-talkFrame)/30f;
        static float duration=1.85f;
        public static bool Speaking=>Seconds>=0 && Seconds<duration;
        IEnumerator Start()
        {
            dir=System.Environment.GetEnvironmentVariable("REVIEW");
            File.WriteAllText(dir+"/result.csv","room,pixels,still,phase,opaque,border,magenta,largestHairHole,changed,status,issue\n");
            Application.runInBackground=true;
            Time.captureFramerate=30;
            Random.InitState(45709);
            var canvas=new GameObject("Stage",typeof(Canvas)).GetComponent<Canvas>();
            canvas.renderMode=RenderMode.ScreenSpaceOverlay;
            var roomBg=new GameObject("Room",typeof(RawImage)).GetComponent<RawImage>();
            roomBg.transform.SetParent(canvas.transform,false);
            roomBg.rectTransform.sizeDelta=new Vector2(1600,800);
            roomBg.uvRect=new Rect(.12f,.55f,.76f,.45f);
            var voice=gameObject.AddComponent<AudioSource>();
            voice.volume=0;
            var line=Resources.Load<AudioClip>("Voice/welcome");
            int index=0;
            foreach(int size in new[]{754,280,380,520,480})
            for(int room=0;room<4;room++)
            {
                bool still=size==480,film=size==754;
                previous=null;
                var stage=new GameObject("Area",typeof(RectTransform)).transform;
                stage.SetParent(canvas.transform,false);
                var actor=new GameObject("Actor",typeof(DealerActor)).GetComponent<DealerActor>();
                actor.transform.SetParent(stage,false);
                actor.rectTransform.sizeDelta=new Vector2(size,size);
                actor.Bind(voice,still,1,1);
                actor.DressFor(room);
                roomBg.texture=Resources.Load<Texture2D>(PokerApp.Venues[room]);
                var hand=Round.Practice();
                hand.held=10;
                hand.Draw(new System.Random(40));
                if(room==1){hand.seats[0].payout=0;hand.seats[hand.DealerIndex].payout=50;}
                if(room==2)hand.winners=2;
                for(int f=0;f<(film?144:105);f++)
                {
                    if(f==10 && !still)actor.DealCards();
                    if(f==62)actor.WatchCards(room%2==0?-1:1);
                    if(f==77)actor.Respond(hand,room==3);
                    if(f==92){talkFrame=Time.frameCount;voice.clip=line;}
                    yield return new WaitForEndOfFrame();
                    int step=f==8?0:f==33?1:f==70?2:f==87?3:f==103?4:-1;
                    if(step>=0) Check(actor,room,size,step,still);
                    if(film && step<0 && System.Environment.GetEnvironmentVariable("SCAN")!=null)
                        Check(actor,room,size,-1-f,still);
                    if(film && System.Environment.GetEnvironmentVariable("SKIP")==null)
                    {
                        var shot=ScreenCapture.CaptureScreenshotAsTexture();
                        if(step>=0) File.WriteAllBytes(dir+"/"+PokerApp.Venues[room]+"-"+labels[step]+".png",shot.EncodeToPNG());
                        File.WriteAllBytes(dir+"/frames/"+index.ToString("0000")+".jpg",shot.EncodeToJPG(97));
                        Destroy(shot);index++;
                    }
                }
                talkFrame=-9999;voice.Stop();Destroy(stage.gameObject);
                yield return null;
            }
            Debug.Log($"DEALER REVIEW {count-failed}/{count}");
            var portrait=new GameObject("Dialogue",typeof(DealerActor)).GetComponent<DealerActor>();
            portrait.transform.SetParent(canvas.transform,false);
            portrait.rectTransform.sizeDelta=new Vector2(754,754);
            portrait.Bind(voice,false,1,1);
            portrait.DressFor(0);
            roomBg.texture=Resources.Load<Texture2D>(PokerApp.Venues[0]);
            foreach(string key in new[]{"storyProud","mayaGrin"})
            {
                voice.clip=Resources.Load<AudioClip>("Voice/"+key);
                duration=voice.clip.length;
                talkFrame=Time.frameCount;
                for(int f=0;f<Mathf.CeilToInt(duration*30)+18;f++)
                {
                    yield return new WaitForEndOfFrame();
                    if(f==90 && !portrait.CheckFace(key=="storyProud"))
                    {
                        Debug.LogError("Missing second phrase expression on "+key);
                        failed++;
                    }
                }
            }
            if(!portrait.CheckBlink())
            {
                Debug.LogError("Result interrupted a blink");
                failed++;
            }
            Debug.Log($"DEALER REVIEW total failures {failed}");
            Application.Quit(failed==0?0:2);
        }
    }
}
