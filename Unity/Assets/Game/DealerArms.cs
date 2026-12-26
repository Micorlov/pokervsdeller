using UnityEngine;
using static UnityEngine.Mathf;
using J=Dealer.DealerModel.Joint;

namespace Dealer
{
    public sealed partial class DealerActor
    {
        // Resolve the intersection of two spheres in the plane of the resting
        // elbow. The hand can stay on the rail even as the chest turns.
        public static Vector3 SolveElbow(Vector3 shoulder,Vector3 wrist,Vector3 guide,float upper,float lower)
        {
            Vector3 line=wrist-shoulder;
            float d=Max(.00001f,line.magnitude);
            Vector3 axis=line/d;
            float along=Clamp((upper*upper-lower*lower+d*d)/(2*d),-upper,upper);
            Vector3 pole=Vector3.ProjectOnPlane(guide-shoulder,axis);
            if(pole.sqrMagnitude<1e-9f) pole=Vector3.Cross(axis,Abs(axis.y)>.95f?Vector3.right:Vector3.up);
            return shoulder+along*axis+pole.normalized*Sqrt(Max(0,upper*upper-along*along));
        }

        void Arm(J first, Vector3 targetOffset,Quaternion handRotation,float raised)
        {
            int i=(int)first;
            var bind=DealerModel.Rest;
            var upper=bind[i+1]-bind[i];
            var lower=bind[i+2]-bind[i+1];
            var root=body.transform;
            var shoulder=root.InverseTransformPoint(joints[i].position);
            // Project captured arm gestures into a small workspace over the rail.
            bool dealingHand=first==J.ShoulderR;
            float hold=1-.89f*Ease(-.02f,.146f,DealTime)*(1-Ease(1.29f,1.66f,DealTime));
            var displacement=performance[dealingHand?3:4];
            targetOffset+=Vector3.Scale(displacement,dealingHand?new Vector3(4,3,2):new Vector3(2,1.2f,1))*hold;
            handRotation*=Quaternion.Euler(performance[dealingHand?8:9]*(dealingHand?.41f:.24f)*hold);
            var wrist=bind[i+2]+.00052f*targetOffset;
            var guide=bind[i+1]+raised*Vector3.up+.28f*(wrist-bind[i+2]);
            var elbow=SolveElbow(shoulder,wrist,guide,upper.magnitude,lower.magnitude);
            joints[i].rotation=root.rotation*Quaternion.FromToRotation(upper,elbow-shoulder);
            // Split axial twist through the radius and ulna without displacing the wrist.
            var bend=Quaternion.FromToRotation(lower,wrist-elbow);
            var local=Quaternion.Inverse(bend)*handRotation;
            var axis=lower.normalized;
            float roll=2*Rad2Deg*Atan2(Vector3.Dot(new Vector3(local.x,local.y,local.z),axis),local.w);
            joints[i+1].rotation=root.rotation*bend*Quaternion.AngleAxis(.5f*DeltaAngle(0,roll),axis);
            joints[i+2].rotation=root.rotation*handRotation;
        }

        void PlaceArms(float time,float response,float question)
        {
            float reach=Ease(0,.146f,time)*(1-Ease(1.29f,1.66f,time));
            float pinch=0,draw=0,carry=0,recover=0,side=0;
            for(int i=0;i<5;i++)
            {
                float d=time-Releases[i];
                if(d<-.15f || d>.14f) continue;
                pinch+=Pulse(d,-.15f,-.094f,-.028f);
                draw+=Pulse(d,-.098f,.004f,.107f);
                recover+=Pulse(d,.012f,.067f,.14f);
                side+=(i-2)*.5f*Pulse(d,-.085f,.014f,.11f);
                if(d>=-.102f && d<0) carry=Ease(-.096f,0,d);
            }
            float flick=WristPulse(time);
            float pause=(1-reach)*(.65f*rest+.46f*response+.25f*question);
            float home=(1-reach)*(1-.50f*pause);
            float emphasize=Pulse(Time.unscaledTime-voiceStart,.17f,.62f,1.23f)*listen*(1-reach);
            float open=emphasize*(.25f+.75f*questioning)+response*(.48f*confidence+.62f*impressed);
            // Rest on the near edge of the deck. Lift the wrist before pulling a
            // card out with the index and middle fingers; the other fingers trail.
            Arm(J.ShoulderR,new Vector3(-20*home+10*pinch-68*draw+20*side-29*pause-41*open,
                    24+8*reach-11*pinch+19*draw+27*recover+22*pause+38*open,
                    -9*home-32*draw-13*pause-14*open),
                Quaternion.Euler(2*home-7*pinch+5*flick,5*home+8*draw-6*side,
                    3*home+1.4f*reach-3*pinch-5.2f*flick+3.7f*recover+3*pause+7*open),
                .008f*reach+.004f*pause);
            Arm(J.ShoulderL,new Vector3(17*home-14*reach+4*draw+9*pause,15+22*reach+8*pinch+10*pause,
                -10*reach-6*pause),Quaternion.Euler(-3*reach,1.8f*rest,1.3f*home+1.7f*draw-1.6f*pause),.004f*reach);

            for(int finger=0;finger<4;finger++)
            {
                float delay=0;
                foreach(float at in Releases)
                    delay+=Pulse(time-at-finger*.009f,-.062f,.015f,.11f);
                joints[8+finger].localRotation=Quaternion.Euler(0,delay*(3+finger),
                    2*pause-open*finger*2-(2.6f-finger)*pinch-(5-finger)*delay+2.7f*recover);
                joints[22+finger].localRotation=Quaternion.Euler(0,delay*2,-6*pinch+delay*(7-finger)+2*home);
            }
            for(int f=0;f<4;f++)
            {
                joints[31+f].localRotation=Quaternion.Euler(2*pinch,0,(.6f+f*.3f)*draw);
                joints[35+f].localRotation=Quaternion.Euler(-1.8f*reach,0,-(1.2f+.35f*f)*pinch-.6f*draw);
            }
            Rotate(J.ThumbR,3*open,6*pinch,3*draw);
            Rotate(J.Thumb,2*pinch+1.5f*draw,-5*pinch,4*reach+3*pinch+1.5f*draw);
            var card=Bone(J.Slip);
            card.localScale=carry>0?Vector3.one:Vector3.zero;
            if(carry>0)
            {
                var stack=DealerModel.Rest[(int)J.Slip]-DealerModel.Rest[(int)J.WristL];
                var finger=GripInStudio();
                var held=Bone(J.WristL).InverseTransformPoint(body.transform.TransformPoint(finger));
                card.localPosition=Vector3.Lerp(stack,held,carry);
                card.localRotation=Quaternion.Euler(13*carry,0,-10*carry+side*12);
            }
            if(contact)
                contact.SetAnchors(Viewport(Bone(J.ElbowR).position),Viewport(Bone(J.ElbowL).position),
                    Viewport(Bone(J.WristR).position),Viewport(Bone(J.WristL).position));
        }

        Vector3 GripInStudio()
        {
            Vector3 Tip(J id,Vector3 rest)=>Bone(id).TransformPoint(rest-DealerModel.Rest[(int)id]);
            var p=Tip(J.IndexTip,DealerModel.P(688,1123,531));
            var q=Tip(J.MiddleTip,DealerModel.P(659,1176,544));
            return body.transform.InverseTransformPoint((p+q)*.5f)+new Vector3(-.021f,-.008f,.021f);
        }

        Vector2 Viewport(Vector3 point)
        {
            var p=lens.WorldToViewportPoint(point);
            return new Vector2(p.x-.5f,p.y-.5f);
        }

        public Vector3 ReleasePoint()
        {
            // Sample after arm IK in this same frame, not at the beginning of the deal.
            AnimatePose();
            var projected=Viewport(body.transform.TransformPoint(GripInStudio()));
            return rectTransform.TransformPoint(projected*rectTransform.rect.width);
        }
    }
}
