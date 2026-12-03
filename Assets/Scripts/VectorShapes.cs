using UnityEngine;

public static class VectorShapes
{
    static Material lineMat;
    static Material spriteGlowMat;

    static readonly int GlowIntensityId = Shader.PropertyToID("_GlowIntensity");
    static readonly int EdgeGlowId = Shader.PropertyToID("_EdgeGlow");
    static readonly int EdgeRadiusId = Shader.PropertyToID("_EdgeRadius");
    static readonly int EdgeColorId = Shader.PropertyToID("_EdgeColor");
    static readonly int AmbientLiftId = Shader.PropertyToID("_AmbientLift");

    static Material GetMat()
    {
        if (lineMat == null)
        {
            lineMat = Resources.Load<Material>("Materials/GlowLine");
            if (lineMat == null)
            {
                Shader shader = Shader.Find("Custom/LineGlow2D");
                if (shader == null) shader = Shader.Find("Sprites/Default");
                lineMat = new Material(shader);
            }
        }
        return lineMat;
    }

    public static Material GetSpriteGlowMat()
    {
        if (spriteGlowMat == null)
        {
            spriteGlowMat = Resources.Load<Material>("Materials/GlowSprite");
            if (spriteGlowMat == null)
            {
                Shader shader = Shader.Find("Custom/SpriteGlow2D");
                if (shader == null) shader = Shader.Find("Sprites/Default");
                spriteGlowMat = new Material(shader);
            }
        }
        return spriteGlowMat;
    }

    public static void ApplySpriteGlow(SpriteRenderer sr)
    {
        if (sr == null) return;
        sr.sharedMaterial = GetSpriteGlowMat();
    }

    public static void ApplyGunGlow(SpriteRenderer sr, Color tint)
    {
        if (sr == null) return;
        sr.sharedMaterial = GetSpriteGlowMat();

        MaterialPropertyBlock mpb = new MaterialPropertyBlock();
        sr.GetPropertyBlock(mpb);
        mpb.SetFloat(GlowIntensityId, 1.25f);
        mpb.SetFloat(EdgeGlowId, 1.1f);
        mpb.SetFloat(EdgeRadiusId, 16f);
        mpb.SetFloat(AmbientLiftId, 0.22f);
        mpb.SetColor(EdgeColorId, Color.Lerp(tint, Color.white, 0.45f));
        sr.SetPropertyBlock(mpb);
    }
    public static LineRenderer Loop(Transform parent, Vector2[] pts, Color color, float width, int order, bool closed = true)
    {
        GameObject go = new GameObject("Line");
        go.transform.SetParent(parent, false);

        LineRenderer lr = go.AddComponent<LineRenderer>();
        lr.useWorldSpace = false;
        lr.loop = closed;
        lr.positionCount = pts.Length;
        for (int i = 0; i < pts.Length; i++)
            lr.SetPosition(i, pts[i]);

        lr.startWidth = lr.endWidth = width;
        lr.startColor = lr.endColor = color;
        lr.material = GetMat();
        lr.sortingOrder = order;
        lr.numCornerVertices = 2;
        return lr;
    }

    public static Vector2[] Square(float half) => new[]
    {
        new Vector2(-half, -half), new Vector2(-half,  half),
        new Vector2( half,  half), new Vector2( half, -half)
    };

    public static Vector2[] Diamond(float half) => new[]
    {
        new Vector2(-half, 0), new Vector2(0,  half),
        new Vector2( half, 0), new Vector2(0, -half)
    };

    public static Vector2[] Triangle(float half) => new[]
    {
        new Vector2(-half, -half), new Vector2(half, 0), new Vector2(-half, half)
    };

    public static Vector2[] Circle(float radius, int segments = 24)
    {
        Vector2[] pts = new Vector2[segments];
        float step = Mathf.PI * 2f / segments;
        for (int i = 0; i < segments; i++)
        {
            float a = step * i;
            pts[i] = new Vector2(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius);
        }
        return pts;
    }
}