using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using static UnityEngine.Mathf;

namespace Dealer
{
    [Serializable]
    public sealed class SpeechTrack
    {
        public string clip;
        public int[] frames;
        const int Rate = 50;

        // Jaw opening, lip rounding, spread, compression. The fifth channel is
        // the speech envelope, used by the cheeks, eyebrows and head.
        static Vector4 Shape(int value) => new Vector4(value&63, value>>6&63,
            value>>12&63, value>>18&63) / 63f;

        // Longest quiet interval between voiced phrases. Skip leading/trailing
        // silence and short consonant closures. Run once when a line starts.
        public float PhraseBreak()
        {
            int previous=-1, longest=Rate/4;
            float midpoint=-1;
            for(int i=0;i<frames.Length;i++)
            {
                if((frames[i]>>24)<7) continue;
                int quiet=i-previous-1;
                if(previous>=0 && quiet>longest)
                {
                    midpoint=(i+previous)*.5f/Rate;
                    longest=quiet;
                }
                previous=i;
            }
            return midpoint;
        }

        public Vector4 Sample(float seconds, out float energy)
        {
            energy = 0;
            float position = seconds * Rate;
            int i = FloorToInt(position);
            if (i < 0 || i >= frames.Length-1) return Vector4.zero;
            int a=frames[i], b=frames[i+1];
            energy = Lerp(a>>24,b>>24,position-i)/63f;
            return Vector4.Lerp(Shape(a),Shape(b),position-i);
        }
    }

    [Serializable] public sealed class SpeechLibrary { public SpeechTrack[] tracks; }
    [Serializable] public sealed class HostMesh { public float[] vertices; public int[] indices; }

    // Composite the depth-tested character over the room and beneath the HUD.
    public sealed partial class DealerActor : RawImage
    {
        static Dictionary<string,SpeechTrack> tracks;
        static readonly int Mouth = Shader.PropertyToID("_Mouth");
        static readonly int Eyes = Shader.PropertyToID("_Eyes");

        AudioSource voice;
        AudioClip last;
        SpeechTrack line;
        GameObject studio;
        Camera lens;
        RenderTexture target;
        SkinnedMeshRenderer body;
        Transform[] joints;
        float born, confidence, tension, split, impressed;
        public bool Matches(int venue,bool reduced,float width,bool table) =>
            table && height>.99f && still==reduced && room==venue &&
            Abs(rectTransform.rect.width-width)<.01f &&
            Abs(target.width-Resolution())<1;
        int Resolution()=>Clamp(CeilToInt(rectTransform.rect.width*canvas.scaleFactor*1.6f/32)*32,448,1024);
        int room;
        Material skin;
        float height, edge, glance = -10, direction, blinkAt, release = .18f, nextLook, look, gazeTarget;
        bool still;
        float castAt = -20, stress, listen, lead;
        float blinkStart=-10, lookUntil=-10, cardFocus;
        static readonly float[] Releases = { .225f, .485f, .73f, .987f, 1.27f };
        public static float ReleaseTime(int card) => Releases[card];
        public float DealTime => Time.unscaledTime-castAt;

        public static float WristPulse(float seconds)
        {
            float peak = 0;
            foreach (float releaseAt in Releases)
            {
                float offset = seconds-releaseAt;
                float x = Clamp01(1+(offset<0 ? offset/.06f : -offset/.10f));
                peak = Max(peak,x*x*(3-2*x));
            }
            return peak;
        }

        public void DealCards()
        {
            WatchCards(-.45f);
            blinkAt = Time.unscaledTime+1.56f;
            reactedAt=-10;
            castAt = Time.unscaledTime;
        }

        float reactedAt=-10, delight, surprise;

        public void DressFor(int room)
        {
            this.room=room;
            skin.SetFloat("_Venue",room);
            if(still) { lens.enabled=true; lastPoseFrame=-1; }
        }

        public void Respond(Round hand, bool duelOver=false)
        {
            if(still) return;
            reactedAt=Time.unscaledTime;
            lookUntil=reactedAt-.3f;
            bool houseWins=hand.seats[hand.DealerIndex].payout>0;
            bool heroWins=hand.seats[0].payout>0;
            bool rare=heroWins && (duelOver || Poker.Category(hand.seats[0].score)>=6);
            delight=hand.winners>1?.48f:houseWins?1:0;
            surprise=hand.winners>1?0:rare?1.25f:heroWins?.85f:.42f;
            split=hand.winners>1?1:0;
            confidence=houseWins && split==0 ? 1:0;
            tension=heroWins && !rare && split==0 ? 1:0;
            impressed=rare?1:0;
            if (heroWins && split==0) delight=duelOver?.60f:.34f;
            blinkAt=reactedAt+(confidence>0?.68f:split>0?.94f:1.14f);
        }
        public void Bind(AudioSource source, bool reduced, float visible, float right)
        {
            if(tracks==null)
            {
                tracks=new Dictionary<string,SpeechTrack>();
                foreach(var track in JsonUtility.FromJson<SpeechLibrary>(Resources.Load<TextAsset>("SpeechTiming").text).tracks)
                    tracks.Add(track.clip,track);
            }
            voice=source; height=visible; edge=right; still=reduced;
            raycastTarget=false;
            born=Time.unscaledTime;
            nextShift=born+1.9f;
            blinkAt=born+UnityEngine.Random.Range(1.1f,3f);
            nextLook=blinkAt-.4f;
            studio=new GameObject("Dealer studio");
            var root=studio.transform;
            root.position=Vector3.right*32;
            var cameraObject=new GameObject("Portrait camera",typeof(Camera));
            cameraObject.transform.SetParent(root,false);
            cameraObject.transform.localPosition=Vector3.back*1.4f;
            lens=cameraObject.GetComponent<Camera>();
            lens.orthographic=true;
            lens.orthographicSize=DealerModel.HalfSize*(visible>.99f?1.074f:1.012f);
            lens.nearClipPlane=.1f; lens.farClipPlane=3;
            lens.clearFlags=CameraClearFlags.SolidColor;
            lens.backgroundColor=Color.clear;
            lens.cullingMask=1<<30;
            lens.allowHDR=false;
            lens.useOcclusionCulling=false;
            lens.depth=-8;
            int pixels=Resolution();
            target=new RenderTexture(pixels,pixels,24,RenderTextureFormat.ARGB32);
            target.name="Dealer portrait";
            target.wrapMode=TextureWrapMode.Clamp;
            target.filterMode=FilterMode.Bilinear;
            lens.targetTexture=target;
            texture=target;
            var mannequin=new GameObject("Croupier",typeof(SkinnedMeshRenderer));
            mannequin.layer=30;
            mannequin.transform.SetParent(root,false);
            joints=new Transform[DealerModel.Rest.Length];
            for(int i=0;i<joints.Length;i++)
            {
                int parent=DealerModel.Parents[i];
                var joint=new GameObject(((DealerModel.Joint)i).ToString()).transform;
                joint.SetParent(parent<0?mannequin.transform:joints[parent],false);
                joint.localPosition=DealerModel.Rest[i]-(parent<0?Vector3.zero:DealerModel.Rest[parent]);
                joints[i]=joint;
            }
            body=mannequin.GetComponent<SkinnedMeshRenderer>();
            skin=new Material(Resources.Load<Shader>("DealerSkin"));
            skin.SetFloat("_Rail",1);
            skin.SetFloat("_Mip",Max(0,Log(1254f/pixels,2)-.35f));
            skin.mainTexture=Resources.Load<Texture2D>("Host");
            skin.SetTexture("_Hands",Resources.Load<Texture2D>("DealerHands"));
            skin.SetTexture("_Poses",Resources.Load<Texture2D>("HostPoses"));
            body.sharedMaterial=skin;
            body.sharedMesh=DealerModel.Geometry;
            body.bones=joints;
            body.rootBone=joints[0];
            body.localBounds=new Bounds(Vector3.zero,Vector3.one*2.4f);
            body.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            body.receiveShadows=false;
            body.updateWhenOffscreen=true;
            InitPerformance();
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var r=rectTransform.rect;
            void Corner(float x,float y) => vh.AddVert(new Vector3(r.xMin+x*r.width,r.yMax-y*r.height),
                color,new Vector2(x,1-y));
            Corner(0,0);Corner(edge,0);Corner(edge,height);Corner(0,height);
            vh.AddTriangle(0,1,2);vh.AddTriangle(0,2,3);
        }

        protected override void OnDisable()
        {
            if(studio) studio.SetActive(false);
            base.OnDisable();
        }
        protected override void OnEnable()
        {
            base.OnEnable();
            if(studio) { studio.SetActive(true); lens.enabled=true; }
        }
        protected override void OnDestroy()
        {
            if(lens) lens.targetTexture=null;
            if(studio) Destroy(studio);
            if(target) { target.Release(); Destroy(target); }
            if(skin) Destroy(skin);
            if(composite) Destroy(composite);
            base.OnDestroy();
        }

        public void WatchCards(float side, float hold=.60f)
        {
            float now = Time.unscaledTime;
            // Several taps in a row should redirect one look, not trigger a blink per card.
            if (now-glance>2.5f && now-blinkStart>1.65f && blinkAt<now+.85f)
                blinkAt=now+.035f;
            glance = now;
            lookUntil=now+hold;
            direction = side;
        }


        // Scheduling a future blink must never overwrite the one in progress.
        float UpdateBlink(float now, float focus, float reflective)
        {
            if(now>=blinkAt && now-blinkStart>.85f)
            {
                blinkStart=now;
                release=UnityEngine.Random.Range(.135f,.19f)+.065f*reflective-.025f*focus;
                blinkAt=now+UnityEngine.Random.Range(2.55f,5.85f);
            }
            float t=now-blinkStart, opening=release;
            if (t<=0 || t>=.11f+opening) return 0;
            if (t<.08f) return SmoothStep(0,1,t/.08f);
            if (t<.11f) return 1;
            return 1-SmoothStep(0,1,(t-.11f)/opening);
        }

    }
}
