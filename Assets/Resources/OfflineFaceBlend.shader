Shader "SplashMates/OfflineFaceBlend"
{
    Properties
    {
        _BaseMap("Original head",2D)="white" {}
        _FaceMap("Local face atlas",2D)="white" {}
        _BaseColor("Head tint",Color)=(1,1,1,1)
        _Smoothness("Smoothness",Range(0,1))=0.18
        _Cull("Cull",Float)=2
        _Cutoff("Cutoff",Float)=0
        _SkinTint("Measured skin match",Vector)=(1,1,1,1)
        _DebugView("Diagnostic view",Float)=0
        _PhotoForwardWS("Original face direction",Vector)=(0,0,-1,0)
    }
    SubShader
    {
        Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
        Pass
        {
            Name "FaceForward"
            Tags {"LightMode"="UniversalForward"}
            Cull [_Cull]
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #pragma shader_feature_local_fragment _ALPHATEST_ON
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_FaceMap); SAMPLER(sampler_FaceMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST; half4 _BaseColor; half4 _SkinTint; float4 _PhotoForwardWS; half _Smoothness; half _Cutoff; half _DebugView;
            CBUFFER_END
            struct Attributes {float4 positionOS:POSITION;float3 normalOS:NORMAL;float2 uv:TEXCOORD0;float2 faceUV:TEXCOORD1;half4 color:COLOR;};
            struct Varyings {float4 positionCS:SV_POSITION;float3 positionWS:TEXCOORD0;half3 normalWS:TEXCOORD1;float4 uv:TEXCOORD2;half mask:TEXCOORD3;half fog:TEXCOORD4;};
            Varyings Vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs position=GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS=position.positionCS;output.positionWS=position.positionWS;
                output.normalWS=TransformObjectToWorldNormal(input.normalOS);
                output.uv=float4(TRANSFORM_TEX(input.uv,_BaseMap),input.faceUV);
                output.mask=input.color.r;output.fog=ComputeFogFactor(position.positionCS.z);return output;
            }
            half4 Frag(Varyings input):SV_Target
            {
                half4 original=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,input.uv.xy)*_BaseColor;
                clip(original.a-_Cutoff);
                half4 photo=SAMPLE_TEXTURE2D(_FaceMap,sampler_FaceMap,input.uv.zw);
                original.rgb*=_SkinTint.rgb;
                half coverage=saturate(photo.a*input.mask);
                // A frontal photograph provides no reliable samples for edge-on surface slivers.
                float3 geometricNormal=normalize(cross(ddx(input.positionWS),ddy(input.positionWS)));
                coverage*=smoothstep(.05,.2,abs(dot(geometricNormal,normalize(_PhotoForwardWS.xyz))));
                if(_DebugView>4.5)return half4(original.rgb,1);
                if(_DebugView>3.5)return half4(coverage.xxx,1);
                if(_DebugView>2.5)return half4(input.uv.zw,0,1);
                if(_DebugView>.5 && _DebugView<1.5)return half4(lerp(half3(.18,.18,.18),photo.rgb,coverage),1);
                SurfaceData surface=(SurfaceData)0;
                surface.albedo=_DebugView>1.5?half3(.5,.5,.5):lerp(original.rgb,photo.rgb,coverage);
                surface.specular=half3(.04,.04,.04);surface.smoothness=_Smoothness;
                surface.normalTS=half3(0,0,1);surface.occlusion=1;surface.alpha=1;
                InputData lighting=(InputData)0;lighting.positionWS=input.positionWS;lighting.positionCS=input.positionCS;
                lighting.normalWS=NormalizeNormalPerPixel(input.normalWS);
                lighting.viewDirectionWS=GetWorldSpaceNormalizeViewDir(input.positionWS);
                lighting.shadowCoord=TransformWorldToShadowCoord(input.positionWS);
                lighting.bakedGI=SampleSH(lighting.normalWS);lighting.shadowMask=half4(1,1,1,1);
                lighting.vertexLighting=VertexLighting(input.positionWS,lighting.normalWS);
                lighting.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(input.positionCS);
                half4 color=UniversalFragmentPBR(lighting,surface);color.rgb=MixFog(color.rgb,input.fog);return color;
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
