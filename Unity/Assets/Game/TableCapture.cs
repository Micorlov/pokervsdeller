using System.IO;
using UnityEngine;

namespace Dealer
{
    // CMU Graphics Lab takes retargeted in Tools/dealer_capture.py. Each
    // vector triplet is a rotation in degrees or a displacement in BVH units.
    public sealed class TableCapture
    {
        const int Channels=10;
        readonly Vector3[] samples;
        public readonly int frames;
        public TableCapture(BinaryReader input)
        {
            frames=input.ReadInt32();
            if(frames<4 || frames>4096) throw new InvalidDataException("Invalid motion length");
            samples=new Vector3[frames*Channels];
            for(int i=0;i<samples.Length;i++)
                samples[i]=new Vector3(input.ReadInt16(),input.ReadInt16(),input.ReadInt16())/2048;
        }
        public Vector3 At(int channel,float time)
        {
            float f=Mathf.Repeat(time*30,frames);
            int i=Mathf.FloorToInt(f)%frames;
            return Vector3.LerpUnclamped(samples[i*Channels+channel],
                samples[((i+1)%frames)*Channels+channel],f-Mathf.Floor(f));
        }
        static TableCapture[] takes;
        public static TableCapture[] Clips
        {
            get
            {
                if(takes!=null) return takes;
                using var stream=new MemoryStream(Resources.Load<TextAsset>("TableCapture").bytes);
                using var reader=new BinaryReader(stream);
                var clips=new TableCapture[4];
                for(int i=0;i<clips.Length;i++) clips[i]=new TableCapture(reader);
                if(stream.Position!=stream.Length) throw new InvalidDataException("Unexpected capture data");
                return takes=clips;
            }
        }
    }

    public sealed partial class DealerActor
    {
        readonly Vector3[] performance=new Vector3[10];
        void SampleCapture(float elapsed,float dealing,float cast,float response)
        {
            var clips=TableCapture.Clips;
            float talk=listen*(1-dealing);
            for(int i=0;i<performance.Length;i++)
            {
                var atRest=Vector3.Lerp(clips[0].At(i,elapsed),clips[3].At(i,elapsed+.83f),.28f+.16f*Mathf.Sin(elapsed*.37f));
                var speaking=clips[1].At(i,elapsed+room*2.5f);
                var reach=clips[2].At(i,cast*.91f+.07f);
                performance[i]=Vector3.Lerp(Vector3.Lerp(atRest,speaking,talk),reach,dealing*.84f)
                    *(1-.35f*response);
            }
        }
    }
}
