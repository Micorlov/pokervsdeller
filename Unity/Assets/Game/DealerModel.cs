using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Dealer
{
    // Tailored to the existing atlases. Units in the pattern are portrait pixels.
    // The mesh itself uses metres, with the lens looking along Unity's +Z axis.
    public sealed class DealerModel
    {
        public enum Joint { Pelvis, Chest, Neck, Head, Hair, ShoulderR, ElbowR, WristR,
            Index, Middle, Ring, Little, ShoulderL, ElbowL, WristL, Thumb, ThighR, KneeR,
            FootR, ThighL, KneeL, FootL, IndexTip, MiddleTip, RingTip, LittleTip, SideLock, EarringR, EarringL, Slip,
            ThumbR, LeftIndex, LeftMiddle, LeftRing, LeftLittle, LeftIndexTip, LeftMiddleTip, LeftRingTip, LeftLittleTip,
            ClavicleR, ClavicleL }
        public static readonly int[] Parents = { -1,0,1,2,3,1,5,6,7,7,7,7,1,12,13,14,0,16,17,0,19,20,8,9,10,11,3,3,3,14,7,14,14,14,14,31,32,33,34,1,1 };
        public static readonly Vector3[] Rest = {
            P(626,1410,-85), P(626,945,-20), P(630,586,-30), P(632,426,-34), P(488,380,0),
            P(305,680,-25), P(98,1139,231), P(369,1130,417),
            P(558,1108,461), P(546,1133,464), P(533,1151,459), P(513,1172,455),
            P(949,680,-25), P(1156,1139,231), P(880,1142,337), P(788,1116,363),
            P(470,1500,-100),P(477,2310,-144),P(476,3055,-160),
            P(784,1500,-100),P(777,2310,-144),P(778,3055,-160),
            P(643,1104,456),P(629,1135,461),P(604,1165,469),P(573,1187,460),
            P(787,355,18),P(493,400,104),P(789,394,104),P(603,1112,456),
            P(452,1134,384),P(692,1218,346),P(659,1221,341),P(623,1220,338),P(584,1203,331),
            P(659,1230,396),P(622,1233,393),P(588,1228,385),P(555,1211,375),
            P(565,637,-29),P(689,637,-29)
        };
        internal static Vector3 P(float x,float y,float depth) => new Vector3(x-627,627-y,-depth)*.00052f;
        public const float HalfSize = 627*.00052f;
        readonly List<Vector3> vertices=new List<Vector3>();
        readonly List<Vector2> uv=new List<Vector2>(), region=new List<Vector2>();
        readonly List<int> indices=new List<int>();
        readonly List<BoneWeight> weights=new List<BoneWeight>();
        static Mesh shared;
        public static Mesh Geometry
        {
            get
            {
                if(!shared) shared=new DealerModel().Make();
                return shared;
            }
        }
        enum Part { Figure, Hairline, Lock, Eye, Hoop, Comb, Skirt, Leg, Shoe, Stack, Slip, UnderHair, DeckHand, ThrowHand, HairCore, Elbow }
        readonly List<Vector4> layers=new List<Vector4>();
        static float Smooth(float a,float b,float x) => SmoothStep(0,1,InverseLerp(a,b,x));
        static BoneWeight Weight(int a,int b,float w) =>
            new BoneWeight{boneIndex0=a,boneIndex1=b,weight0=1-w,weight1=w};

        // A loft consists of closed elliptical cross sections. Each tuple specifies
        // the station, lower and upper extent, centre depth and sagittal radius.
        void Loft(Part part,int joint,int count,int steps,
            params (float at,float lo,float hi,float z,float radius)[] path)
        {
            bool horizontal=part==Part.Stack || part==Part.ThrowHand || part==Part.DeckHand;
            bool right=part==Part.ThrowHand;

            int start=vertices.Count, rows=(path.Length-1)*steps;
            for(int j=0;j<=rows;j++)
            {
                int s=Min(path.Length-2,j/steps);
                float t=j/(float)steps-s;
                var a=path[s];var b=path[s+1];
                float at=Lerp(a.at,b.at,t), lo=Lerp(a.lo,b.lo,t), hi=Lerp(a.hi,b.hi,t);
                float center=Lerp(a.z,b.z,t), radius=Lerp(a.radius,b.radius,t);
                for(int i=0;i<count;i++)
                {
                    float angle=2*PI*i/count;
                    float q=Sin(angle), front=Cos(angle);
                    if(part==Part.Stack)
                    {
                        q=Sign(q)*Pow(Abs(q),.28f);
                        front=Sign(front)*Pow(Abs(front),.28f);
                    }
                    float span=Lerp(lo,hi,.5f+.5f*q);
                    float u=horizontal?at:span, v=horizontal?span:at;
                    float x=u,y=v,z=center+front*radius;
                    var bone=Weight(joint,0,0);
                    if(horizontal)
                    {
                        x=right ? 6+u*.596f : 496+u*.60f;
                        y=right ? 1128+(v-710)*.68f : 1140+(v-1043)*.67f;
                        z+=right?62:54;
                        if(joint==6)
                        {
                            bone=Weight(6,7,Smooth(455,719,u));
                            if(u>743 && v>715) bone=Weight(7,30,Smooth(750,926,u)*Smooth(721,798,v));
                        }
                        if(joint==13) bone=Weight(13,14,1-Smooth(520,769,u));
                        if(joint>=8 && joint<=11)
                        {
                            float hinge=1068-49*(joint-8);
                            bone=u<hinge-41 ? Weight(7,joint,Smooth(805,hinge-41,u)) :
                                Weight(joint,joint+14,Smooth(hinge-41,hinge+44,u));
                        }
                        if(joint==15) bone=Weight(14,15,1-Smooth(375,576,u));
                        if(joint==14 && v>1085)
                        {
                            int f=Clamp(RoundToInt((334-u)/85),0,3);
                            bone=Weight(31+f,35+f,1-Smooth(1114,1200,v));
                        }
                    }
                    if(part==Part.HairCore)
                    {
                        float damp=Smooth(132,222,Abs(x-631))*Smooth(163,412,y);
                        bone=Weight(3,x<630?4:26,damp*.76f);
                        float wave=Sin(y*.055f+.4f)+.5f*Sin(y*.096f+1.2f);
                        x+=wave*7*damp;
                    }
                    if(part==Part.Elbow) bone=Weight(joint,joint+1,Smooth(1005,1110,y));
                    if(part==Part.Lock) bone=Weight(joint,1,Smooth(425,joint==4?978:663,y)*.91f);
                    if(part==Part.Hairline)
                    {
                        float side=Smooth(140,216,Abs(x-630))*Smooth(206,490,y);
                        bone=Weight(3,x<630?4:26,side*.69f);
                    }
                    layers.Add(Vector4.zero);
                    vertices.Add(P(x,y,z));
                    uv.Add(new Vector2(u,v)/1254f);
                    region.Add(new Vector2((float)part,front));
                    weights.Add(bone);
                    if(j==0) continue;
                    int l=start+(j-1)*count+i, r=start+(j-1)*count+(i+1)%count;
                    if(horizontal) { Triangle(l,l+count,r); Triangle(r,l+count,r+count); }
                    else { Triangle(l,r,l+count);Triangle(r,r+count,l+count); }
                }
            }
            for(int i=1;i<count-1;i++)
            {
                Triangle(start,start+i+1,start+i);
                int end=start+rows*count;
                Triangle(end,end+i,end+i+1);
            }
        }

        void Triangle(int a,int b,int c) { indices.Add(a); indices.Add(b); indices.Add(c); }

        void Anatomy()
        {
            var asset=Resources.Load<TextAsset>("TableFigure");
            using var input=new System.IO.BinaryReader(new System.IO.MemoryStream(asset.bytes));
            int count=input.ReadInt32(),faces=input.ReadInt32();
            for(int i=0;i<count;i++)
            {
                float x=input.ReadSingle(),y=input.ReadSingle(),z=input.ReadSingle();
                int a=(int)input.ReadSingle(), b=(int)input.ReadSingle();
                float mix=input.ReadSingle();
                var layer=new Vector4(input.ReadSingle(),input.ReadSingle(),input.ReadSingle(),z);
                // Return to the fitted arm before the painted shoulder opens out,
                // otherwise the two silhouettes meet in a horizontal ledge.
                float shoulder=Smooth(507,643,y)*(1-Smooth(645,738,y))*Smooth(187,322,Abs(x-626));
                float outside=Smooth(305,412,Abs(x-626));
                // Smooth the change of curvature between acromion and deltoid.
                float cap=Exp(-Pow((y-710)/64,2));
                float arm=Exp(-Pow((y-785)/60,2));
                x+=Sign(x-626)*(32*shoulder+outside*(24*cap-12*arm));
                y-=26*shoulder;
                // Ease the acromion across the shoulder-to-arm skinning seam.
                float u=Abs(x-627);
                float ridge=Smooth(615,700,y)*(1-Smooth(862,950,y))*Smooth(343,398,u);
                float bound=388+.51f*(y-644);
                float d=u-bound;
                x-=Sign(x-627)*ridge*.5f*(d+Sqrt(d*d+26*26));
                vertices.Add(P(x,y,z));
                uv.Add(new Vector2(x,y)/1254);
                region.Add(new Vector2(0,Clamp01((z+20)/118)));
                layers.Add(layer);
                weights.Add(Weight(a,b,mix));
            }
            for(int i=0;i<faces;i++)
            {
                int a=input.ReadUInt16(),b=input.ReadUInt16(),c=input.ReadUInt16();
                Triangle(a,c,b);
            }
        }

        // Relax only the deltoid loops of the subdivided bind mesh. Smooth
        // depth together with the outline, preserving UVs and the joint lengths.
        void RelaxShoulders()
        {
            var sums=new Vector3[vertices.Count];
            var degree=new int[vertices.Count];
            var band=new float[vertices.Count];
            for(int i=0;i<vertices.Count;i++)
            {
                var p=uv[i]*1254;
                band[i]=Smooth(534,684,p.y)*(1-Smooth(790,954,p.y))*Smooth(244,358,Abs(p.x-627));
            }
            for(int pass=0;pass<10;pass++)
            {
                Array.Clear(sums,0,sums.Length);
                for(int f=0;f<indices.Count;f+=3)
                {
                    int a=indices[f],b=indices[f+1],c=indices[f+2];
                    sums[a]+=vertices[b]+vertices[c];
                    sums[b]+=vertices[c]+vertices[a];
                    sums[c]+=vertices[a]+vertices[b];
                    if(pass==0){degree[a]+=2;degree[b]+=2;degree[c]+=2;}
                }
                for(int i=0;i<vertices.Count;i++)
                    if(band[i]>0 && degree[i]>0)
                        vertices[i]=Vector3.Lerp(vertices[i],sums[i]/degree[i],.43f*band[i]);
            }
        }

        void Accessories()
        {
            // Convex corneas sit inside the anatomical eye sockets.
            foreach(int x in new[]{562,696})
            {
                int y=x<630?326:321;
                Loft(Part.Eye,3,24,3,(y-29,x-3,x+3,139,3),(y-21,x-24,x+24,139,17),
                    (y,x-37,x+37,139,26),(y+21,x-24,x+24,139,17),(y+29,x-3,x+3,139,3));
            }
            Loft(Part.Eye,3,24,2,(426,614,654,115,9),(454,553,713,122,13),
                (479,553,713,122,12),(507,615,655,109,5));
            // Solid inner groom. Front wisps retain alpha, the mass behind
            // the temples and the two partings is depth-tested and opaque.
            Loft(Part.HairCore,3,84,3,(15,598,650,32,5),(30,554,704,47,19),
                (57,493,751,57,42),(105,445,793,57,50),(164,398,825,64,52),
                (225,362,843,64,51),(278,332,873,55,51),(347,310,884,58,49),
                (397,308,880,57,42),(450,320,875,55,42),(518,295,863,52,41),
                (570,314,840,28,30),(586,372,818,-26,25),(613,466,787,-67,17));
            Loft(Part.UnderHair,3,64,4,(62,570,710,-82,38),(140,463,780,-103,129),
                (322,427,821,-146,158),(501,419,834,-150,124),(655,432,817,-155,130),
                (696,464,791,-191,88),(735,491,729,-192,25));
            Loft(Part.Hairline,3,92,4,(0,603,688,-32,20),(29,497,760,-35,132),
                (93,415,834,-21,200),(165,370,854,-3,222),(246,317,891,0,232),
                (311,302,904,8,235),(360,287,910,6,234),(404,271,924,-12,216));
            Loft(Part.Lock,4,48,4,(263,351,502,64,87),(387,268,505,81,109),
                (528,235,539,86,108),(675,222,533,147,96),(812,230,507,180,121),
                (919,237,418,206,125),(1021,246,375,182,80),(1084,267,331,158,4));
            Loft(Part.Lock,26,38,4,(241,770,890,68,89),(359,772,921,76,97),
                (495,743,937,81,81),(602,746,960,97,82),(673,823,911,121,22));
            for(int k=0;k<2;k++)
            {
                int start=vertices.Count;
                for(int a=0;a<48;a++)
                for(int b=0;b<8;b++)
                {
                    float t=a*PI/24,h=b*PI/4;
                    float x=(k==0?497:788)+(19+4*Cos(h))*Cos(t);
                    float y=(k==0?455:447)+(47+5*Cos(h))*Sin(t);
                    vertices.Add(P(x,y,146+6*Sin(h)+13*Cos(t)));
                    layers.Add(Vector4.zero); weights.Add(Weight(27+k,0,0));
                    region.Add(new Vector2((float)Part.Hoop,1)); uv.Add(new Vector2(x,y)/1254);
                    int l=start+8*a,r=start+8*((a+1)%48),c=(b+1)%8;
                    Triangle(l+b,r+b,l+c); Triangle(l+c,r+b,r+c);
                }
            }
            // An elbow carries both humerus and forearm influences, filling
            // the concave notch left by the two independently shaded surfaces.
            for(int side=0;side<2;side++)
            {
                float X(float d)=>side==0?d:1254-d;
                Loft(Part.Elbow,side==0?5:12,36,3,
                    (962,X(107),X(140),145,12),(996,X(60),X(145),166,36),
                    (1026,X(40),X(142),181,44),(1063,X(25),X(144),194,52),
                    (1095,X(20),X(144),213,56),(1120,X(24),X(143),236,50),
                    (1150,X(42),X(135),241,33),(1171,X(65),X(115),240,14));
            }
            Loft(Part.DeckHand,13,32,3,(188,1080,1195,355,37),(349,1031,1215,347,75),
                (540,1000,1191,329,67),(745,970,1162,292,65),(1079,909,1170,246,89),
                (1195,926,1162,232,81),(1254,983,1127,229,33));
            Loft(Part.Stack,14,28,2,(29,1040,1124,397,14),(57,978,1134,395,56),
                (310,978,1134,395,56),(370,1035,1125,392,18));
            Loft(Part.DeckHand,15,22,3,(228,983,1021,454,9),(305,939,1037,445,28),
                (416,918,1070,391,41),(551,969,1129,348,59));
            Loft(Part.DeckHand,14,32,2,(27,1106,1146,431,8),(139,1087,1219,422,39),
                (310,1077,1233,411,40),(423,1103,1209,363,28));
            Loft(Part.ThrowHand,6,36,3,(0,658,776,235,38),(73,603,809,248,90),
                (177,579,825,269,94),(510,634,796,368,63),(690,632,810,413,57),
                (846,586,813,449,68),(922,601,809,448,53),(984,657,772,449,19));
            Loft(Part.ThrowHand,8,16,3,(850,604,707,452,39),(998,602,687,456,34),
                (1162,676,748,447,27),(1234,715,764,441,9));
            Loft(Part.ThrowHand,9,16,3,(833,646,753,461,37),(1000,664,749,466,35),
                (1154,746,831,460,27),(1200,789,846,449,8));
            Loft(Part.ThrowHand,10,16,3,(828,682,781,464,39),(969,712,788,468,35),
                (1074,799,866,460,25),(1120,836,879,449,7));
            Loft(Part.ThrowHand,11,16,3,(790,734,815,453,32),(922,755,822,458,33),
                (996,814,868,447,23),(1031,849,879,442,7));
            Loft(Part.Skirt,0,48,4,(1148,364,894,-12,241),(1320,311,942,-33,270),
                (1533,244,1009,-44,285),(1750,259,993,-46,269),(2060,283,970,-47,229));
        }

        Mesh Make()
        {
            Anatomy();
            RelaxShoulders();
            Accessories();
            // The next card sits in front of the stack but underneath the fingers.
            int first=vertices.Count;
            for(int j=0;j<4;j++)
            {
                float x=j%2,y=j/2;
                vertices.Add(P(529+148*x-13*y,1085+54*y,501+16*y));
                uv.Add(new Vector2(x,y)); layers.Add(Vector4.zero);
                region.Add(new Vector2((float)Part.Slip,1));
                weights.Add(Weight((int)Joint.Slip,0,0));
            }
            Triangle(first,first+1,first+2); Triangle(first+2,first+1,first+3);
            var mesh=new Mesh{name="Maya | hm08 fitted rig"};
            if(vertices.Count>=65535) mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;

            mesh.SetVertices(vertices); mesh.SetUVs(2,layers); mesh.SetUVs(0,uv);mesh.SetUVs(1,region);
            mesh.SetTriangles(indices,0); mesh.RecalculateNormals();
            mesh.boneWeights=weights.ToArray();
            var offsets=new Matrix4x4[Rest.Length];
            for(int i=0;i<offsets.Length;i++) offsets[i]=Matrix4x4.Translate(-Rest[i]);
            mesh.bindposes=offsets;
            string[] shapes={"Corner smile","Brows up","Jaw open","One brow","Lip press","Cheeks","Smile left","Smile right","Lid follow","Inhale","Brow pinch",
                "Inner brow lift","Lower lid lift"};
            for(int j=0;j<shapes.Length;j++)
            {
                var delta=new Vector3[vertices.Count];
                for(int i=0;i<delta.Length;i++)
                {
                    var p=uv[i]*1254;
                    if(j==9 && region[i].x<.5f && layers[i].x+layers[i].y<.3f)
                    {
                        float w=Smooth(526,707,p.y)*(1-Smooth(821,1110,p.y))*Max(0,region[i].y);
                        delta[i]=new Vector3((p.x-625)*.012f,5,-10)*(.00052f*w);
                        continue;
                    }
                    if((region[i].x>.5f && region[i].x!=3) || region[i].y<.15f || p.y>637) continue;
                    float x=p.x-632,y=p.y;
                    float Area(float dx,float dy,float w,float h)=>Exp(-dx*dx/(w*w)-dy*dy/(h*h));
                    float corner=Area(Abs(x)-54,y-455,33,29);
                    float brow=Area(Abs(x)-65,y-282,52,24);
                    var d=j switch{
                        0=>new Vector3(Sign(x)*8,15,-4)*corner,
                        1=>Vector3.up*brow*16,
                        2=>new Vector3(0,-20,6)*Area(x,y-531,89,53),
                        3=>Vector3.up*brow*(x>0?14:-5),
                        4=>new Vector3(-Sign(x)*5,-12,-2)*corner,
                        5=>new Vector3(0,9,-8)*Area(Abs(x)-80,y-390,41,38),
                        6=>new Vector3(-6,10,-2)*Area(x+55,y-453,28,29),
                        7=>new Vector3(6,10,-2)*Area(x-55,y-453,28,29),
                        8=>Vector3.down*6*Area(Abs(x)-67,y-310,37,17),
                        10=>new Vector3(-Sign(x)*4,-8,0)*Area(Abs(x)-39,y-291,29,21),
                        11=>new Vector3(-Sign(x)*3,12,0)*Area(Abs(x)-35,y-289,33,23),
                        12=>new Vector3(0,4,-2)*Area(Abs(x)-73,y-(x>0?336:341),31,13),
                        _=>Vector3.zero
                    };
                    delta[i]=d*.00052f;
                }
                mesh.AddBlendShapeFrame(shapes[j],100,delta,null,null);
            }
            mesh.UploadMeshData(false);
            return mesh;
        }
    }
}
