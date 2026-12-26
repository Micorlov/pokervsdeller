Shader "Poker/Living room"
{
    Properties { [PerRendererData] _MainTex ("Room", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off ZTest Always
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float _Venue;
            struct Screen { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
            Screen vert(appdata_base v)
            {
                Screen o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.uv=v.texcoord.xy;
                return o;
            }
            float pool(float2 p,float2 center,float2 radii)
            {
                float2 d=(p-center)/radii;
                float k=saturate(1-dot(d,d));
                return k*k;
            }
            float window(float2 p,float4 rect)
            {
                float2 edge=min(p-rect.xy,rect.zw-p);
                return saturate(min(edge.x,edge.y)*300);
            }
            half4 frag(Screen i):SV_Target
            {
                float2 p=float2(i.uv.x,1-i.uv.y);
                float2 dx=ddx(i.uv),dy=ddy(i.uv);
                if(p.y>.34) return tex2Dgrad(_MainTex,i.uv,dx,dy);
                float t=_Time.y;
                float2 st=i.uv;
                float3 radiance=0;
                float3 gold=float3(1,.67,.25);
                float3 blue=float3(.32,.71,1);
                float phase=sin(t*1.75+4*p.x);
                float lantern=.5+.5*sin(t*2.64+sin(t*3.91));
                float s=min(p.x,1-p.x);
                float2 side=float2(s,p.y);
                float3 accent;
                if(_Venue<.5)
                {
                    // Palm movement attenuates toward the roots. Wave crests pick up the sunset.
                    float breeze=sin(18*p.x+t*1.3)+.55*sin(51*p.x+2.4*t);
                    st.x+=.0039*breeze*pool(side,float2(.171,.089),float2(.102,.073));
                    float water=window(p,float4(.26,.165,.40,.202));
                    float wave=sin(850*p.y+2.2*t+3*sin(90*p.x+t))+sin(1351*p.y-t+40*p.x);
                    st.y+=water*wave*.0011;
                    radiance+=water*gold*.23*saturate(wave);
                    radiance+=pool(p,float2(.291,.144),float2(.162,.095))*float3(1,.47,.16)*(.13+.09*phase);
                    accent=float3(1,.42,.32);
                }
                else if(_Venue<1.5)
                {
                    // The wheel revolves about the fixed hub, behind the stationary trestle.
                    float2 wheel=(p-float2(.827,.122))/float2(.056,.046);
                    float distance=length(wheel);
                    float a=t*.173;
                    float2 carrier=float2(wheel.x*cos(a)+wheel.y*sin(a),wheel.y*cos(a)-wheel.x*sin(a));
                    float disk=1-smoothstep(.93,1.12,distance);
                    disk*=1-smoothstep(.42,.85,wheel.y);
                    st.xy+=(carrier-wheel)*float2(.056,-.046)*disk;
                    float chase=pow(saturate(.5+.5*cos(10*(atan2(wheel.y,wheel.x)-a)-t*2)),4);
                    radiance+=float3(.95,.31,.81)*chase*(1-smoothstep(.02,.15,abs(distance-1)))*.56;
                    float beam=p.x-.174-sin(t*.77)*(.126-p.y)*.59;
                    radiance+=blue*.45*(1-smoothstep(.0,.008,abs(beam)))*window(p,float4(.106,.055,.26,.126));
                    radiance+=pool(side,float2(.069,.192),float2(.068,.07))*gold*(.05+.2*lantern);
                    accent=float3(.9,.16,1);
                }
                else if(_Venue<2.5)
                {
                    // Wall sconces, refracted caustics and a passing harbour light.
                    float2 lamp=float2(.15,.121);
                    radiance+=gold*pool(side,lamp,float2(.098,.062))*(.13+.22*lantern);
                    radiance+=gold*pool(side,float2(.292,.113),float2(.066,.057))*(.08+.24*(1-lantern));
                    float2 boat=float2(.18+frac(t*.048)*.078,.153);
                    radiance+=window(side,float4(.186,.083,.243,.169))*pool(side,boat,float2(.013,.003))*float3(1,.84,.54);
                    float c=cos(64*s+t+sin(121*p.y-1.2*t));
                    radiance+=pool(side,float2(.219,.125),float2(.049,.078))*blue*pow(saturate(c),5)*.14;
                    accent=blue;
                }
                else
                {
                    float2 tower=p-float2(.81,.163);
                    float strip=1-smoothstep(.002,.006+max(0,.016+tower.y*.106),abs(tower.x));
                    float sweep=abs(tower.y+.133*frac(t*.28));
                    radiance+=strip*(1-smoothstep(.002,.023,sweep))*float3(1,.81,.45)*.74;
                    radiance+=pool(p,float2(.809,.039),float2(.02,.011))*float3(1,.13,.04)*pow(saturate(sin(t*3.7)),9);
                    radiance+=pool(side,float2(.231,.181),float2(.058,.086))*gold*(.07+.24*lantern);
                    accent=gold;
                }
                float floorLight=pool(side,float2(.225,.222),float2(.085,.06));
                radiance+=floorLight*accent*(.05+.11*phase+.07*lantern);
                float railY=.265+.026*pow(1-s*2,6);
                radiance+=pool(p,float2(-.11+1.22*frac(.154*t),railY),float2(.115,.012))*accent*.42;
                half3 rgb=tex2Dgrad(_MainTex,st,dx,dy).rgb;
                return half4(rgb+radiance*(1-.63*rgb),1);
            }
            ENDCG
        }
    }
}
