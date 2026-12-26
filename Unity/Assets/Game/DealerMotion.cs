using UnityEngine;
using static UnityEngine.Mathf;
using J = Dealer.DealerModel.Joint;

namespace Dealer
{
    public sealed partial class DealerActor
    {
        // Exact critically damped step for a held target. No overshoot if a frame stalls.
        public struct Tracking
        {
            public Vector3 position, speed;
            public Vector3 Follow(Vector3 goal,float rate,float dt)
            {
                var distance=position-goal;
                var q=speed+rate*distance;
                float decay=Exp(-rate*dt);
                speed=(speed-q*(rate*dt))*decay;
                return position=goal+(distance+q*dt)*decay;
            }
        }

        Tracking head, spine, eyes, hair, leftHoop, rightHoop;
        float nextShift, poise, shiftTarget, inhale, rest, previousAudioTime;
        float voiceStart=-10, cadence, warmth, questioning;
        bool wasPlaying, reflectiveLine, playfulLine;
        float phraseBreak, reflective, playful, pauseLook, answer, welcome;
        int lastPoseFrame=-1;
        Material composite;
        DealerShadow contact;
        static readonly int LightPhase=Shader.PropertyToID("_Lamp");
        static readonly int Emotion=Shader.PropertyToID("_Emotion");
        static float Ease(float start,float end,float t)=>SmoothStep(0,1,(t-start)/(end-start));
        static float Pulse(float t,float start,float apex,float end)=>
            Ease(start,apex,t)*(1-Ease(apex,end,t));
        Transform Bone(J id)=>joints[(int)id];
        void Rotate(J id,float x,float y,float z)=>Bone(id).localRotation=Quaternion.Euler(x,y,z);
        void Shape(int index,float strength)=>body.SetBlendShapeWeight(index,100*Clamp01(strength));

        void InitPerformance()
        {
            composite=new Material(Resources.Load<Shader>("DealerComposite"));
            material=composite;
            if(height>.99f)
            {
                var shadow=new GameObject("Contact on rail",typeof(RectTransform));
                var r=shadow.GetComponent<RectTransform>();
                r.SetParent(rectTransform.parent,false);
                r.anchorMin=r.anchorMax=rectTransform.anchorMin;
                r.sizeDelta=rectTransform.sizeDelta;
                r.anchoredPosition=rectTransform.anchoredPosition;
                r.SetSiblingIndex(rectTransform.GetSiblingIndex());
                contact=shadow.AddComponent<DealerShadow>();
            }
            PlaceArms(-20,0,0);
        }

        public void Transfer(Transform stage)
        {
            if(contact) contact.transform.SetParent(stage,false);
            rectTransform.SetParent(stage,false);
        }

        Vector4 Dialogue(float now,float dt)
        {
            bool playing=voice.isPlaying;
            float seconds=playing && voice.clip ? (float)voice.timeSamples/voice.clip.frequency : 0;
            if(voice.clip!=last || (playing && (!wasPlaying || seconds+.09f<previousAudioTime)))
            {
                last=voice.clip;line=null;
                if(last) tracks.TryGetValue(last.name,out line);
                voiceStart=now-seconds;
                phraseBreak=line?.PhraseBreak() ?? -1;
                string key=last?last.name:"";
                reflectiveLine=key=="storyStairs" || key=="storyBrave" || key=="storyPhone" ||
                    key=="storyWinter" || key=="storyAddress" || key=="storyFirst" || key=="storyProud";
                playfulLine=key=="mayaTell" || key=="mayaCaught" || key=="mayaGrin" || key=="mayaBlush" ||
                    key=="mayaWit" || key=="mayaSpade" || key=="mayaTrade" || key=="lose3" || key=="mayaQueen";
                questioning=key=="hint" || key=="hold" || key=="deal" || key=="tap" || key=="return" ||
                    key=="mayaCharm" || key=="mayaFive" || key=="mayaStreak" || key=="mayaWit" ||
                    key=="mayaTell" || key=="mayaHelp" || key=="mayaCaught" || key=="mayaCoffee" ||
                    key=="mayaTrade" || key=="mayaCompany" || key=="mayaPodium" || key=="mayaCoffees" ||
                    key=="storyWindow" || key=="storyDate" ? 1:0;
                warmth=key=="welcome" || key=="win2" || key=="rareHand" || key=="doubleWin" || key=="gift" ||
                    key=="mayaHello" || key=="mayaGlad" || key=="mayaFirst" || key=="mayaRally" ||
                    key=="mayaDuel" || key=="mayaClose" || key=="mayaReturn" || key=="mayaFlirt" ||
                    key=="mayaWarm" || key=="mayaKind" || key=="mayaKeep" || key=="mayaSpeech" ||
                    key=="mayaSweep" || key=="mayaBold" || key=="mayaSplit" || key=="mayaCharm" ||
                    key=="mayaCaught" || key=="mayaGrin" || key=="mayaTrade" || key=="mayaBlush" ||
                    key=="mayaListen" || key=="mayaQuietSmile" || key=="mayaSaved" || key=="mayaTie" ||
                    key=="mayaRooting" || key=="mayaSecret" || key=="mayaCompany" || key=="mayaHearts" ||
                    key=="mayaSand" || key=="mayaPostcards" || key=="mayaWriting" || key=="mayaLastLine" ||
                    key=="mayaHeart" || key=="mayaSpade" || key=="mayaCoffees" || key=="mayaApology" ||
                    key=="mayaPodium" || key=="storyDoor" || key=="storyCrooked" || key=="storyBuyer" ||
                    key=="storyLeft" || key=="storyPancake" || key=="storyRecipe" || key=="storyKnocks" || key=="storyOvation" || key=="storyLamp" || key=="storySign" ||
                    key=="storyApplause" || key=="storyRedraw" || key=="storyFriend" || key=="storyDate" ? 1:0;
            }
            wasPlaying=playing;
            previousAudioTime=seconds;
            bool talking=playing && line!=null;
            float power=0;
            var lips=talking?line.Sample(seconds,out power):Vector4.zero;
            float accent=Max(0,power-stress);
            stress=Lerp(stress,power,1-Exp(-dt*9));
            lead=Lerp(lead,accent,1-Exp(-dt*21));
            cadence=Lerp(cadence,Clamp(lead*4-stress*.55f,-.36f,1),1-Exp(-dt*15));
            listen=Lerp(listen,talking?1:0,1-Exp(-dt*6));

            // Anchor the second thought to the recording. Keep the mouth on
            // its own audio clock while the cheeks and brows settle more slowly.
            float onset=Pulse(seconds,0,.36f,1.55f);
            float gap=seconds-phraseBreak;
            float pause=phraseBreak>0 ? Pulse(gap,-.29f,.03f,.55f) : 0;
            float reply=phraseBreak>0 ? Pulse(gap,.04f,.56f,1.52f) : 0;
            float ending=talking ? Ease(-.97f,-.24f,seconds-last.length) : 0;
            float blend=1-Exp(-dt*(talking?9:3.6f));
            reflective=Lerp(reflective,talking && reflectiveLine?1:0,blend);
            playful=Lerp(playful,talking && playfulLine?Max(.22f*onset,Max(reply,.84f*ending)):0,blend);
            answer=Lerp(answer,talking?questioning*Max(.7f*onset,.88f*ending):0,blend);
            welcome=Lerp(welcome,talking?warmth*(.23f+.67f*Max(onset,Max(reply,ending))):0,blend);
            pauseLook=Lerp(pauseLook,talking?pause*(reflectiveLine?1:playfulLine?.53f:.23f):0,1-Exp(-dt*17));
            return lips;
        }

        void LateUpdate()
        {
            if(still)
            {
                // A slow profile redraw can consume the entire time budget before
                // the portrait camera has rendered even once.
                if (!target.IsCreated()) lastPoseFrame=-1;
                if (lastPoseFrame<0) lastPoseFrame=Time.frameCount;
                lens.enabled=Time.frameCount-lastPoseFrame<2;
                return;
            }
            AnimatePose();
        }

        void AnimatePose()
        {
            if(lastPoseFrame==Time.frameCount) return;
            lastPoseFrame=Time.frameCount;
            float t=Time.unscaledTime,dt=Min(.08f,Time.unscaledDeltaTime);
            float cast=DealTime, age=t-glance, response=t-reactedAt;
            Vector4 lips=Dialogue(t,dt);
            float attention=Pulse(response,0,.28f,1.62f);
            float question=answer, pleased=welcome;
            // Brows answer first; the smile gathers later and lingers.
            float afterglow=Pulse(response,.12f,.54f,2.35f);
            float smile=Clamp01(afterglow*delight+.52f*pleased+.26f*playful);
            float lift=Pulse(response,.02f,.22f,1.15f)*surprise;
            if(!voice.isPlaying && lift>.08f)
                lips=new Vector4(lift*.26f,.34f*lift,0,0);

            // Hold the player's eyes, with occasional brief glances when idle.
            // Speech or a reaction brings her straight back to the player.
            bool engaged=listen>.5f || attention>.25f;
            if(t>nextLook || (engaged && Abs(gazeTarget)>.3f))
            {
                bool away=!engaged && cast>1.7f && age>1 && Abs(gazeTarget)<.3f && UnityEngine.Random.value<.24f;
                gazeTarget=away ? UnityEngine.Random.Range(.6f,1f)*(UnityEngine.Random.value<.5f?-1:1) :
                    UnityEngine.Random.Range(-.2f,.2f);
                nextLook=t+(away?UnityEngine.Random.Range(.38f,.72f):UnityEngine.Random.Range(.9f,2.4f));
            }
            if(t>nextShift)
            {
                shiftTarget=UnityEngine.Random.Range(.35f,1f)*(shiftTarget>0?-1:1);
                nextShift=t+UnityEngine.Random.Range(2.8f,5.7f);
            }
            poise=Lerp(poise,shiftTarget,1-Exp(-dt*2.1f));
            look=MoveTowards(look,gazeTarget,dt*15);
            float dealing=Ease(0,.16f,cast)*(1-Ease(1.28f,1.68f,cast));
            SampleCapture(t-born,dealing,cast,attention);
            // Retarget without bouncing up to the player between rapid taps.
            float targetFocus=Max(dealing,1-Ease(lookUntil,lookUntil+.30f,t));
            cardFocus=MoveTowards(cardFocus,targetFocus,dt*(targetFocus>cardFocus?13:5));
            float focus=cardFocus;
            float blink=UpdateBlink(t,focus,reflective);
            float aside=pauseLook*(1-focus)*(1-attention);
            float aim=dealing>.02f ? Lerp(-.73f,.76f,cast/1.32f) : direction;
            float side=focus*aim;
            var gaze=eyes.Follow(new Vector3(6.7f*side+3.4f*look*(1-focus)-4.3f*aside,
                5*focus+4.2f*aside+.58f*reflective,0),53,dt);

            // Inhalation is shorter than exhalation. Slow down during a phrase.
            inhale=Repeat(inhale+dt*(.224f-.043f*listen+.014f*Sin(t*.69f)),1);
            float breath=Pulse(inhale,0,.38f,1);
            float reset=Pulse(Repeat(t*.13f+.2f,1),.42f,.75f,.98f);
            rest=Lerp(rest,reset*(1-dealing),1-Exp(-dt*4));
            float tilt=.52f*poise*(1-.71f*focus);
            float lean=2.7f*focus+3.25f*question+2.2f*pleased-2.1f*attention*impressed;
            var torso=spine.Follow(new Vector3(-lean-.92f*breath,-2.2f*side+2.25f*tilt,
                -1.18f*tilt+1.12f*question+.74f*side)+performance[0]*.68f,11,dt);
            Bone(J.Pelvis).localPosition=DealerModel.Rest[0]+
                new Vector3(.0075f*tilt,.00225f*breath,-.00195f*lean)+performance[2]*.009f;
            Bone(J.Pelvis).localRotation=Quaternion.Euler(performance[7]*.25f);
            Bone(J.ClavicleR).localRotation=Quaternion.Euler(performance[5]*.65f);
            Bone(J.ClavicleL).localRotation=Quaternion.Euler(performance[6]*.65f);
            for(int k=0;k<2;k++)
            {
                int arm=k==0?5:12,clavicle=39+k;
                var offset=DealerModel.Rest[arm]-DealerModel.Rest[clavicle];
                joints[arm].localPosition=DealerModel.Rest[clavicle]-DealerModel.Rest[1]+
                    joints[clavicle].localRotation*offset;
            }
            Bone(J.Chest).localRotation=Quaternion.Euler(torso);
            // The eyes arrive first. The upper spine carries part of the head turn.
            float nod=Pulse(response,.08f,.38f,.86f)*confidence*5.8f-
                Pulse(response,.54f,.84f,1.35f)*confidence*1.6f;
            Vector3 aimAngles=new Vector3(
                -7.6f*focus-2.85f*cadence-nod+5*lift+.6f*breath-3.6f*aside-1.8f*reflective,
                -8.4f*side-3*tilt-.8f*look+attention*(4*tension-3*impressed)+3.2f*aside,
                -1.85f*tilt+question*4.6f-2.7f*pleased+attention*(split*5.6f-confidence*3.1f-2*impressed));
            var turn=head.Follow(aimAngles+performance[1]*(.88f-.52f*focus)-torso*.82f,19,dt);
            // Counter-rotate the eyes so contact survives head turns and nods.
            var facing=turn+torso;
            float contactGaze=1-focus;
            gaze.x=Clamp(gaze.x+Clamp(facing.y*.42f,-3.2f,3.2f)*contactGaze,-7.5f,7.5f);
            gaze.y=Clamp(gaze.y+Clamp(facing.x*.28f,-1.6f,1.6f)*contactGaze,-2,5.2f);
            Bone(J.Neck).localRotation=Quaternion.Euler(turn*.31f);
            Bone(J.Head).localRotation=Quaternion.Euler(turn*.69f);
            var delayed=hair.Follow(turn,8.8f,dt)-turn;
            Bone(J.Hair).localRotation=Quaternion.Euler(delayed*.36f-turn*.24f);
            Bone(J.SideLock).localRotation=Quaternion.Euler(delayed*.48f-turn*.31f);
            Vector3 gravity=new Vector3(-turn.x,-turn.y*.42f,-turn.z)-head.speed*.075f;
            Bone(J.EarringR).localRotation=Quaternion.Euler(rightHoop.Follow(gravity,15,dt));
            Bone(J.EarringL).localRotation=Quaternion.Euler(leftHoop.Follow(gravity,13,dt));

            // A restrained smile starts at one corner. Let rounded vowels
            // and closed consonants take precedence over lateral stretching.
            float asym=.42f*question+.52f*afterglow*confidence+.49f*playful;
            float spread=1-.76f*Max(lips.y,lips.w);
            Shape(0,(.68f*smile+.18f*lips.z)*spread);
            Shape(1,.82f*lift+.16f*cadence);
            Shape(2,.98f*lips.x);
            Shape(3,attention*(split*.81f+confidence*.32f)+.61f*question+.24f*cadence);
            Shape(4,.56f*attention*tension+.4f*lips.w+.78f*reflective);
            Shape(5,smile*.84f+stress*.23f);
            Shape(6,(.37f*pleased+.14f*stress)*spread);
            Shape(7,(asym+.14f*smile)*spread);
            Shape(8,(focus+aside)*.46f+blink*.56f+.18f*reflective);
            Shape(9,breath);
            Shape(10,.45f*attention*tension+.24f*dealing);
            Shape(11,reflective*(.68f+.28f*aside));
            Shape(12,(.82f*smile+.19f*playful)*(1-blink)*(1-Clamp01(lift)));
            skin.SetVector(Mouth,lips);
            skin.SetVector(Eyes,new Vector4(blink,gaze.x,gaze.y,focus));
            skin.SetVector(Emotion,new Vector4(smile,lift,turn.y*.05f,Sin(t*.73f+room)));
            skin.SetFloat(LightPhase,Sin(t*1.51f+room)*.45f+Sin(t*.71f)*.55f);
            if(cast>=0)
            {
                float drift=Pulse(cast,0,.25f,1.57f);
                lens.transform.localRotation=Quaternion.Euler(0,(room%2==0?1:-1)*drift*1.45f,0);
                lens.transform.localPosition=lens.transform.localRotation*Vector3.back*1.4f;
            }
            PlaceArms(cast,attention,question);
        }
    }
}
