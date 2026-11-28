using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// 細い尾と丸い先端を頂点で描画するため、画像素材を必要としない。
[RequireComponent(typeof(CanvasRenderer))]
public class LiquidDropGraphic : MaskableGraphic
{
    private readonly List<Vector2> m_outline = new List<Vector2>();

    protected override void OnPopulateMesh(VertexHelper vertices)
    {
        vertices.Clear();
        Rect rect = rectTransform.rect;
        if (rect.width <= 0f || rect.height <= 0f) return;
        float centerX = rect.center.x;
        float radius = Mathf.Min(rect.width, rect.height) * 0.5f;
        float headY = rect.yMin + radius;
        float shoulderY = rect.yMax - Mathf.Min(24f, rect.height * 0.2f);
        m_outline.Clear();
        m_outline.Add(new Vector2(centerX, rect.yMax));
        m_outline.Add(new Vector2(centerX - rect.width * 0.14f, shoulderY));
        for (int index = 0; index <= 16; index++)
        {
            float angle = Mathf.PI + Mathf.PI * index / 16f;
            m_outline.Add(new Vector2(centerX + Mathf.Cos(angle) * radius,
                headY + Mathf.Sin(angle) * radius));
        }
        m_outline.Add(new Vector2(centerX + rect.width * 0.14f, shoulderY));
        vertices.AddVert(rect.center, color, Vector2.zero);
        foreach (Vector2 point in m_outline) vertices.AddVert(point, color, Vector2.zero);
        for (int index = 0; index < m_outline.Count; index++)
            vertices.AddTriangle(0, index + 1, (index + 1) % m_outline.Count + 1);
    }
}
