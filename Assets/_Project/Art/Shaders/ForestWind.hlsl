#ifndef FOREST_WIND_INCLUDED
#define FOREST_WIND_INCLUDED

// Viento de las ramas. _ClearCoatMask: filas del atlas (la v va de la base a la punta dentro de cada una). _ClearCoatSmoothness: metros que se mueve la punta.
float3 ForestWind(float3 positionOS, float2 uv)
{
    float v = uv.y * max(_ClearCoatMask, 1.0);
    // La punta de una rama cae justo en el borde de su fila: el pellizco evita que cuente como la base de la siguiente.
    float tip = saturate(v - floor(v - 0.004));
    tip *= tip;
    float3 p = TransformObjectToWorld(positionOS);
    float3 root = TransformObjectToWorld(float3(0.0, 0.0, 0.0));
    float t = _Time.y;
    // Rachas: una onda ancha que cruza el bosque y a ratos casi se para.
    float2 along = float2(0.83, 0.56);
    float front = dot(p.xz, along);
    float gust = 0.45 + 0.35 * sin(front * 0.16 - t * 0.85) + 0.20 * sin(front * 0.043 - t * 0.31 + 1.7);
    float sway = sin(front * 0.55 - t * 1.55 + root.x * 0.7) * 0.65 + 0.35;
    // Temblor de cada rama por su cuenta.
    float shiver = sin(t * 5.3 + p.x * 2.1 + p.y * 3.7) * 0.6 + sin(t * 8.1 + p.z * 3.3 - p.y * 2.2) * 0.4;
    float amount = _ClearCoatSmoothness * tip;
    float push = amount * gust * sway, shake = amount * 0.22 * (0.35 + gust) * shiver;
    p.xz += along * push + float2(-along.y, along.x) * shake;
    p.y += amount * 0.35 * shake / max(_ClearCoatSmoothness, 0.001) - abs(push) * 0.25;
    return TransformWorldToObject(p);
}

#endif
