Shader "Custom/XRay"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,0.5)
        _MainTex ("Albedo (RGB)", 2D) = "white" {}
        _Glossiness ("Smoothness", Range(0,1)) = 0.5
        _Metallic ("Metallic", Range(0,1)) = 0.0
        
        [Header(X-Ray Box)]
        _XRayCenter ("X-Ray Center (World)", Vector) = (0,0,0,0)
        _XRaySize ("X-Ray Size", Vector) = (1,1,1,0)
        _XRayPower ("X-Ray Power", Range(1, 10)) = 2.0
        _XRayEdgeFalloff("X-Ray Edge Falloff", Range(0.001, 1)) = 0.1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        LOD 200

        CGPROGRAM
        #pragma surface surf Standard alpha:fade

        sampler2D _MainTex;

        struct Input
        {
            float2 uv_MainTex;
            float3 worldPos;
            float3 viewDir;
        };

        half _Glossiness;
        half _Metallic;
        fixed4 _Color;
        
        float4 _XRayCenter;
        float4 _XRaySize;
        float _XRayPower;
        float _XRayEdgeFalloff;

        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            // --- Box Check ---
            // Calculate the pixel's position relative to the center of the box
            float3 delta = abs(IN.worldPos - _XRayCenter.xyz);
            // Scale the delta by the inverse of the box size
            float3 scale = 1.0 / _XRaySize.xyz;
            delta.x *= scale.x;
            delta.y *= scale.y;
            delta.z *= scale.z;

            // The 'dist' is the maximum component-wise distance from the center.
            // If it's less than 0.5, the point is inside the box.
            float dist = max(delta.x, max(delta.y, delta.z));
            
            // Smoothly fade the edge of the box
            float box_alpha = 1.0 - saturate((dist - (0.5 - _XRayEdgeFalloff)) / _XRayEdgeFalloff);

            // --- Rim Light Effect (Fresnel) ---
            float dotProduct = 1.0 - saturate(dot(normalize(IN.viewDir), normalize(o.Normal)));
            float rim_alpha = pow(dotProduct, _XRayPower);

            // --- Final Alpha ---
            // The final alpha is a combination of the box and the rim light.
            // When inside the box, alpha is high. Outside, it's just the rim light.
            fixed4 c = tex2D (_MainTex, IN.uv_MainTex) * _Color;
            o.Albedo = c.rgb;
            o.Metallic = _Metallic;
            o.Smoothness = _Glossiness;
            o.Alpha = saturate(rim_alpha + box_alpha) * _Color.a;
        }
        ENDCG
    }
    FallBack "Transparent/Diffuse"
}