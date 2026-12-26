Shader "Poker/DealerSkin"
{
    Properties
    {
        _MainTex ("Portrait", 2D) = "white" {}
        _Hands ("Forearms", 2D) = "white" {}
        _Poses ("Facial poses", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "Queue"="AlphaTest" "RenderType"="TransparentCutout" }
        Cull Off ZWrite On ZTest LEqual
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            sampler2D _MainTex, _Poses, _Hands;
            float4 _Mouth, _Eyes, _Emotion;
            float _Venue, _Lamp, _Rail, _Mip;
            struct Attributes { float4 position:POSITION; float3 normal:NORMAL; float2 uv:TEXCOORD0; float2 region:TEXCOORD1; float4 layers:TEXCOORD2; };
            struct Varyings { float4 position:SV_POSITION; float2 pixel:TEXCOORD0; float2 region:TEXCOORD1; float3 normal:TEXCOORD2; float worldY:TEXCOORD3; float4 layers:TEXCOORD4; };

            float falloff(float2 p, float2 radii)
            {
                float2 d = p / radii;
                return 1-smoothstep(.18,1,dot(d,d));
            }

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.position=UnityObjectToClipPos(v.position);
                o.worldY=mul(unity_ObjectToWorld,v.position).y;
                o.normal=UnityObjectToWorldNormal(v.normal);
                o.pixel=v.uv*1254;
                o.region=v.region; o.layers=v.layers;
                return o;
            }

            half3 tile(float2 p, float index)
            {
                float row = floor(index/3);
                float2 uv = (float2(index-row*3,row)*418+p)/1254;
                return tex2D(_Poses,float2(uv.x,1-uv.y)).rgb;
            }

            // Continuous mouth space. Fit upper lip, oral cavity and lower lip
            // independently so the teeth stay under the upper jaw as the chin drops.
            half3 articulate(float2 p, half3 rest)
            {
                float pressure = _Mouth.w;
                float roundness = _Mouth.y*(1-pressure);
                float opening = _Mouth.x*(1-smoothstep(.28,.81,pressure));
                float span = 1+.088*_Mouth.z-.26*roundness;
                float2 q = p-float2(635,466);
                q.x /= span;
                float edge = saturate(abs(q.x)/60);
                float arc = 1-edge*edge;
                float gap = opening*28;
                float top = -3*opening-6*edge*edge;
                float y = q.y-top;
                float height = max(1,gap*arc);
                float refTop = 293-5*edge*edge;
                float refGap = 34*arc;
                float anchor = min(height*.72,9);
                float inside = y<anchor ? y : anchor+(y-anchor)*(refGap-anchor)/max(1,height-anchor);
                float sy = y<0 ? refTop+y : y>height ? refTop+refGap+(y-height) : refTop+inside;
                half3 openLip = tile(float2(223+q.x,sy),5);
                // Compression belongs to the lips. Extending it through the
                // philtrum would sample a second nose from the closed pose.
                float compress=pressure*.24*(1-smoothstep(15,35,abs(q.y)));
                float2 closedUV = float2(220+q.x,299+q.y*(1+compress));
                half3 shut = tile(closedUV,0);
                float active = saturate(opening*6+pressure*1.7+roundness);
                half3 lips = lerp(rest,shut,active);
                lips = lerp(lips,openLip,smoothstep(.015,.30,opening));
                // A narrow rounded vowel and lower-lip bite have distinct silhouettes.
                float2 roundUV = float2(223+q.x*.87,310+q.y-gap*.25);
                lips = lerp(lips,tile(roundUV,7),smoothstep(.34,.98,roundness)*(1-smoothstep(.32,.65,opening)));
                lips = lerp(lips,tile(float2(223+q.x*.94,299+q.y),8),
                    smoothstep(.21,.41,pressure)*(1-smoothstep(.46,.67,pressure))*saturate(opening*8));
                return lips;
            }

            // Use the red satin's chroma as a fabric mask in portrait space.
            // Keep the original lighting and seams, excluding lipstick, hands and nails.
            half3 wardrobe(float2 p,half3 rgb)
            {
                if (_Venue<.5 || p.y<590 || p.y>1275 || p.x<322 || p.x>949) return rgb;
                float red = rgb.r;
                float fabric = smoothstep(.55,.84,(red-rgb.g)/max(.03,red));
                float2 uv = p + float2(0,16*sin(p.x*.018)+.05*(p.x-600));
                float luster = rgb.b*.6 + rgb.g*.4;
                half3 cloth;
                if (_Venue<1.5)
                {
                    // Vegas amethyst sequins
                    float2 grid=frac(uv/13)-.5;
                    float sequin=saturate(1-5*dot(grid,grid));
                    cloth=half3(.63,.17,.97)*red+luster+sequin*red*.34;
                }
                else if (_Venue<2.5)
                {
                    // Riviera sapphire velvet
                    cloth=half3(.06,.32,.94)*red+luster*1.25+red*red*.12;
                }
                else
                {
                    // Black silk with a gold lattice
                    float2 lattice=abs(frac(float2(uv.x+uv.y,uv.x-uv.y)/54)-.5);
                    float thread=1-smoothstep(.02,.1,min(lattice.x,lattice.y));
                    cloth=red*half3(.24,.22,.25)+luster*.65+thread*sqrt(red)*half3(.99,.68,.23);
                }
                return lerp(rgb,cloth,fabric);
            }

            half4 frag(Varyings i) : SV_Target
            {
                float2 p=i.pixel;
                float part=i.region.x;
                float3 n=normalize(i.normal);
                float3 fill=_Venue<.5 ? float3(1,.61,.29) : _Venue<1.5 ? float3(1,.20,.76) :
                            _Venue<2.5 ? float3(.40,.75,1) : float3(1,.72,.28);
                float3 lamp=normalize(float3(-.42+.28*_Lamp,.48,-.9));
                float key=saturate(dot(n,lamp));
                float edge=pow(1-saturate(-n.z),3);
                float3 rim=fill*edge*saturate(n.x+.24)*(.27+.06*_Lamp);
                float shine=pow(saturate(dot(n,normalize(lamp+float3(0,0,-1)))),32);
                float3 light=.921+.114*key+_Lamp*.012;
                if(part>14.5)
                {
                    float signX=p.x<627 ? 1 : -1;
                    float margin=min(p.x,1254-p.x);
                    float2 q=float2(p.x+signX*max(0,62-margin)*.65,min(p.y,1053));
                    half3 elbow=tex2Dlod(_MainTex,float4(q.x/1254,1-q.y/1254,0,_Mip)).rgb;
                    float glow=1-smoothstep(14,46,margin);
                    return half4(elbow*(.94+.055*key)+.12*glow*fill,1);
                }
                if(part>13.5)
                {
                    // Pull colour from an opaque neighbouring strand, never the room.
                    // Continue the nearest wave inward, without stretching it into stripes.
                    float2 q=float2(p.x<630 ? p.x+70 : p.x-59,clamp(p.y,124,546));
                    q.x=p.x<630 ? clamp(q.x,377,464) : clamp(q.x,816,852);
                    half3 root=tex2Dlod(_MainTex,float4(q.x/1254,1-q.y/1254,0,1.3)).rgb;
                    half4 hair=tex2Dlod(_MainTex,float4(p.x/1254,1-p.y/1254,0,_Mip));
                    float strand=smoothstep(.22,.88,hair.a);
                    float2 rootUV=float2(clamp(p.x,396,850),clamp(p.y,67,511));
                    rootUV.x=lerp(rootUV.x,clamp(p.x,529,691),1-smoothstep(70,162,p.y));
                    half3 fiber=tex2Dlod(_MainTex,float4(rootUV.x/1254,1-rootUV.y/1254,0,_Mip)).rgb;
                    float crown=1-smoothstep(62,144,p.y);
                    float coverage=smoothstep(.025,.34,abs(i.region.y));
                    coverage=max(coverage,smoothstep(.05,.95,hair.a));
                    return half4(lerp(lerp(root,fiber,crown),hair.rgb,strand)*(.83+.14*key),coverage);
                }
                if(part>11.5)
                {
                    half4 hand=tex2Dlod(_Hands,float4(p.x/1254,1-p.y/1254,0,_Mip));
                    clip(hand.a-.07);
                    clip(i.region.y+.02);
                    return half4(hand.rgb*(.94+.08*key)+rim*.36+.024*shine,smoothstep(.05,.9,hand.a));
                }
                if(part>10.5)
                {

                    clip(1-dot((p-float2(635,422))/float2(186,304),(p-float2(635,422))/float2(175,284)));

                    float2 q=float2(p.x<627?422:832,clamp(p.y,336,524));
                    half3 hair=tex2D(_MainTex,float2(q.x,1254-q.y)/1254).rgb;
                    // Continue the painted nape between neck and side lock. The
                    // hoops are excluded so they cannot appear a second time.
                    half4 nape=tex2Dlod(_MainTex,float4(p.x/1254,1-p.y/1254,0,_Mip));
                    float away=abs(p.x-635);
                    float reveal=smoothstep(52,78,away)*smoothstep(462,490,p.y)*smoothstep(.2,.9,nape.a);
                    reveal*=1-smoothstep(108,122,away)*(1-smoothstep(500,514,p.y));
                    half3 cavity=hair*(.36+.19*key);
                    return half4(lerp(cavity,nape.rgb*(.84+.10*key),reveal)+rim*.15,1);
                }
                if(part>9.5)
                {
                    float2 c=abs(p/1254-.5);
                    float edge=max(c.x,c.y);
                    float grid=abs(frac((c.x+c.y)*12)-.5);
                    half3 card=lerp(half3(.05,.105,.21),half3(.58,.37,.15),.55*(1-smoothstep(.01,.12,grid)));
                    return half4(edge>.462?half3(.99,.89,.69):card,1);
                }
                if(part>8.5)
                {
                    half4 card=tex2D(_Hands,float2(p.x,1254-p.y)/1254);
                    return half4(lerp(half3(.45,.39,.30),card.rgb,card.a)*.96,1);
                }
                if(part>5.5)
                {
                    if(_Rail>.5) discard;
                    float weave=.5+.5*cos(p.x*.075+p.y*.011);
                    half3 cloth=wardrobe(float2(550,980),half3(.47,.027,.06));
                    return half4(cloth*(.56+.34*key+.10*weave)+rim+shine*.12,1);
                }
                if(part>3.5)
                {
                    return half4(half3(1,.63,.16)*(.36+.64*key)+shine*.68+rim,1);
                }
                if(part>.5 && part<2.5)
                {
                    // The parting and the individual locks clear the temples.
                    float t=smoothstep(486,607,p.y);
                    float x=p.x<630 ? p.x-lerp(201,298,t) : (lerp(965,841,t)-p.x);
                    float strand=part>1.5?smoothstep(0,48,x)*(p.x>625 ? 1-smoothstep(826,881,p.x)*smoothstep(513,602,p.y):1):1;
                    if(part<1.5)
                    {
                        float cut=115+46*smoothstep(265,375,p.y);
                        float hairline=153+28*exp(-pow(abs((p.x-623)/35),2));
                        float side=abs(p.x-630)/cut;
                        strand=smoothstep(-8,10,max(hairline-p.y,(side-1)*110));
                    }
                    float2 q=p;
                    clip(i.region.y-.012);
                    half4 hair=tex2Dlod(_MainTex,float4(float2(q.x,1254-q.y)/1254,0,_Mip));
                    // Feather the shell's silhouette and let painted strands carry the rim.
                    float opacity=strand*smoothstep(.05,.89,hair.a)*smoothstep(.012,part>1.5?.34:.16,i.region.y);
                    // Reduce isolated coverage at the outermost flyaways.
                    float contour=smoothstep(.24,.81,hair.a);
                    opacity*=contour;
                    clip(opacity-.04);
                    float lum=dot(hair.rgb,half3(.3,.59,.11));
                    half3 tress=wardrobe(p,hair.rgb);
                    return half4(tress*(.92+.095*key)+rim*lerp(.22,1.1,lum)+shine*.09*lum,opacity);
                }
                float upper=i.layers.x,lower=i.layers.y,leg=i.layers.z;
                if(_Rail>.5 && upper+lower<.38 && p.y>900) clip(i.worldY+.276);
                if(leg>.38 || p.y>1270)
                {
                    half3 base=p.y>3010?half3(.09,.04,.026):p.y<1990?wardrobe(float2(550,980),half3(.42,.014,.047)):half3(.64,.34,.21);
                    return half4(base*(.62+.45*key)+rim,1);
                }
                float2 eye = p - (p.x<630 ? float2(562,326) : float2(696,321));
                // A wider vertical falloff lets the lash line follow a downcast
                // gaze without folding over the iris at the edge of a glance.
                float2 uv = p-float2(_Eyes.y*falloff(eye,float2(40,19)),
                    _Eyes.z*.76*falloff(eye,float2(46,26)));
                float jaw=554.0-.0061*(p.x-639)*(p.x-639);
                if(p.y>484 && p.y<581)
                    uv.y=lerp(uv.y,max(uv.y,jaw+7),(1-smoothstep(54,103,i.layers.w))*(1-smoothstep(71,109,abs(p.x-639))));
                half3 skin=half3(.88,.566,.384)*(.65+.41*key)+half3(.04,.005,.001)*edge;
                half4 color=tex2Dlod(_MainTex,float4(float2(uv.x,1254-uv.y)/1254,0,_Mip));
                float coat=smoothstep(.08,.95,color.a);
                float lateral=abs(p.x-627);
                float outline=smoothstep(602,640,p.y)*(1-smoothstep(950,1040,p.y))*smoothstep(326,375,lateral);
                float opacity=lerp(1,smoothstep(.10,.72,color.a),outline);
                clip(opacity-.04);
                // Extend nearby painted skin to the arm's edge instead of a flat tone.
                half3 border=half3(.85,.526,.341);
                if(coat<.995 && lateral>380 && p.y>600 && p.y<1070)
                {
                    float2 inset=p+float2(p.x<627?26:-26,20*(1-smoothstep(690,790,p.y)));
                    half4 nearby=tex2Dlod(_MainTex,float4(inset.x/1254,1-inset.y/1254,0,_Mip));
                    border=lerp(border,nearby.rgb,smoothstep(.7,1,nearby.a)*smoothstep(380,420,lateral)*smoothstep(600,630,p.y));
                }
                if(upper+lower>.10 && p.y>1002)
                {
                    float2 elbow=float2(min(p.x,1254-p.x)-101,p.y-1092);
                    if(p.y>1092) clip(1-dot(elbow/float2(92,71),elbow/float2(92,71)));
                    float2 st=float2(clamp(p.x,115,1139),clamp(p.y,787,1051));
                    half3 arm=tex2Dlod(_MainTex,float4(st.x/1254,1-st.y/1254,0,_Mip)).rgb;
                    float lowerArm=smoothstep(1002,1064,p.y);
                    half3 tint=lerp(lerp(border,arm,lowerArm),color.rgb,coat);
                    return half4(tint*light+rim*lerp(.58,.38,lowerArm)+shine*.052*(1-lowerArm),opacity);
                }
                if(p.y>995 && upper+lower<=.1)
                {
                    float2 st=float2(617+(p.x-627)*.91,22+max(0,p.y-1020)*1.15);
                    half4 cloth=tex2D(_Hands,float2(st.x,1254-st.y)/1254);
                    color=lerp(color,cloth,smoothstep(1019,1078,p.y));
                }
                float back=part>2.5?0:1-smoothstep(-185,-132,i.layers.w);
                half3 reverse=p.y<461?half3(.47,.24,.1):(p.y<777 || upper>.05 || abs(p.x-625)>303)?border:wardrobe(float2(550,980),half3(.51,.022,.041));
                color.rgb=lerp(reverse,color.rgb,coat*(1-back));
                if(p.y<430 && p.y>255 && abs(p.x-630)<124 && part<.5)
                    color.rgb=lerp(color.rgb,tex2D(_MainTex,float2(uv.x,1254-uv.y)/1254).rgb,falloff(eye,float2(61,32)));
                float shadow=falloff(p-float2(638+9*_Emotion.z,549),float2(132,71));
                color.rgb*=1-.17*shadow*(1-smoothstep(80,124,i.layers.w));
                float lid = falloff(eye,float2(68,36));
                if (lid>0)
                {
                    float2 q = eye + (p.x<630 ? float2(151,161) : float2(281,157));
                    half3 halfClosed = tile(q+(uv-p)*.64,2);
                    half3 closed = tile(q,1);
                    float shut=saturate(_Eyes.x+_Eyes.w*.058+_Emotion.x*.064);
                    // Short crossfades avoid a double iris; a squint alone stays below them.
                    half3 blink = lerp(halfClosed,closed,smoothstep(.50,.88,shut));
                    color.rgb = lerp(color.rgb,blink,lid*smoothstep(.12,.42,shut));
                    float2 iris=eye-_Eyes.yz*float2(1,.76);
                    float lightSpot=falloff(iris-float2(-3+2*_Emotion.z,-3),float2(2.4,2.0));
                    color.rgb+=lightSpot*.36*(1-shut);
                    color.rgb*=1-.08*_Eyes.w*falloff(eye+float2(0,5),float2(30,8));
                }
                float2 lip = (p-float2(636,478))/float2(96,57);
                float mask = (1-smoothstep(.53,1,dot(lip,lip)))*smoothstep(431,443,p.y);
                if (mask>0)
                {
                    color.rgb = lerp(color.rgb,articulate(p,color.rgb),mask);
                }
                color.rgb = wardrobe(p,color.rgb);
                float glint=falloff(p-float2(655,783),float2(19,23));
                float sparkle=pow(saturate(_Lamp),7)*glint;
                float2 ring=p-(p.x<632?float2(495,453):float2(789,447));
                float sheen=falloff(ring-float2(17*_Emotion.z,34*_Emotion.w),float2(35,7));
                float metal=smoothstep(.25,.46,color.r-color.b);
                float armSoft=smoothstep(554,653,p.y)*(1-smoothstep(780,990,p.y))*smoothstep(220,310,abs(p.x-627));
                float3 lit=color.rgb*lerp(light,float3(1,1,1),armSoft)+rim*.58*(1-armSoft)+shine*.052*(1-armSoft)+(sparkle*.49+metal*sheen*.22)*float3(1,.85,.56);
                return half4(lit,opacity);
            }
            ENDCG
        }
    }
}
