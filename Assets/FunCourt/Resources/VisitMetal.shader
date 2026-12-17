Shader "FunCourt/VisitMetal"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            Cull Off
            ZWrite On
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct Input { float4 vertex : POSITION; float3 normal : NORMAL; float4 color : COLOR; };
            struct Pixel { float4 pos : SV_POSITION; half3 normal : TEXCOORD0; half3 eye : TEXCOORD1; half4 color : COLOR; };
            Pixel vert(Input v)
            {
                Pixel p;
                p.pos=UnityObjectToClipPos(v.vertex);
                p.eye=UnityWorldSpaceViewDir(mul(unity_ObjectToWorld,v.vertex).xyz);
                p.normal=UnityObjectToWorldNormal(v.normal);
                p.color=v.color;
                return p;
            }
            half4 frag(Pixel p) : SV_Target
            {
                half3 n=normalize(p.normal);
                half3 eye=normalize(p.eye);
                if(dot(n,eye)<0)n=-n;
                half3 light=normalize(half3(-.45,.75,-.52));
                half3 h=normalize(light+eye);
                half d=saturate(dot(n,light));
                half shine=pow(saturate(dot(n,h)),26.0);
                half rim=pow(1.0-saturate(dot(n,eye)),3.0);
                half3 paint=p.color.rgb*(.39+.77*d)+.34*shine+.11*rim;
                return half4(lerp(paint,p.color.rgb,p.color.a),1);
            }
            ENDCG
        }
    }
}
