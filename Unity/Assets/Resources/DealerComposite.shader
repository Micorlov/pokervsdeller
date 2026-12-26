Shader "Poker/DealerComposite"
{
    Properties { [PerRendererData] _MainTex("Portrait",2D)="black"{} }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off ZTest Always
        Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            half4 frag(v2f_img i):SV_Target
            {
                float2 p=i.uv;
                half4 c=tex2D(_MainTex,p);
                // Estimate local hair density with bilinear taps. Keep colour
                // premultiplied and resolve only the outer band of the groom.
                float side=abs(p.x-.5);
                UNITY_BRANCH if(p.y>.515 && side<.34 && (side>.14 || p.y>.84))
                {
                    float2 d=abs(_MainTex_TexelSize.xy)*1.75;
                    half4 mass=0;
                    [unroll] for(int j=-2;j<=2;j++)
                    [unroll] for(int k=-2;k<=2;k++)
                        mass+=tex2Dlod(_MainTex,float4(p+float2(j,k)*d,0,0));
                    half density=mass.a*.04;
                    half coverage=smoothstep(.18,.51,density);
                    half a=max(coverage,c.a*smoothstep(.26,.46,density));
                    half4 base=c*min(1.,a/max(c.a,.001));
                    c=half4(base.rgb+mass.rgb*(max(0,a-base.a)/max(.001,mass.a)),a);
                }
                return c;
            }
            ENDCG
        }
    }
}
