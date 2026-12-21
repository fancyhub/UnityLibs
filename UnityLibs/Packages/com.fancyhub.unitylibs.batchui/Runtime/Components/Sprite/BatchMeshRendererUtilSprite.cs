/*************************************************************************************
 * Author  : cunyu.fan
 * Time    : 2026/12/17
 * Title   : 
 * Desc    : 
*************************************************************************************/

using System;
using UnityEngine;
using UnityEngine.Sprites;

namespace FH.BatchUI
{
    /// <summary>Sprite geometry algorithms built on BatchMeshRenderer's quad drawing API.</summary>
    public static partial class BatchMeshRendererUtil
    {
        /// <summary>
        /// Builds an atlas-aware quad. The caller must ensure the sprite is compatible
        /// with the destination layer's texture and supports rectangular UVs.
        /// </summary>
        public static Quad CreateSpriteQuad(Sprite sprite, Rect rect, Color32 color)
        {
            if (sprite == null) return new Quad(rect, new Vector4(0f, 0f, 1f, 1f), color);
            Vector4 padding = DataUtility.GetPadding(sprite);
            Rect source = sprite.rect;
            float width = Mathf.Max(1f, Mathf.Round(source.width));
            float height = Mathf.Max(1f, Mathf.Round(source.height));
            float left = rect.x + rect.width * padding.x / width;
            float bottom = rect.y + rect.height * padding.y / height;
            float right = rect.x + rect.width * (width - padding.z) / width;
            float top = rect.y + rect.height * (height - padding.w) / height;
            return new Quad(new Rect(left, bottom, right - left, top - bottom), DataUtility.GetOuterUV(sprite), color);
        }

        public static bool DrawSprite(this BatchMeshRenderer renderer, Sprite sprite, Rect rect, Color32 color, Transform sourceTransform = null)
        {
            return renderer.DrawQuad(CreateSpriteQuad(sprite, rect, color), sourceTransform);
        }

        /// <summary>Draws a sprite clipped vertically to local-space bounds.</summary>
        public static bool DrawSpriteVerticalClipped(this BatchMeshRenderer renderer, Sprite sprite, Rect rect,
            float clipBottom, float clipTop, Color32 color, Transform sourceTransform = null)
        {
            Quad quad = CreateSpriteQuad(sprite, rect, color);
            return renderer.DrawQuadVerticalClipped(quad, clipBottom, clipTop, color, sourceTransform);
        }

        internal static bool DrawQuadVerticalClipped(this BatchMeshRenderer renderer, in Quad quad,
            float clipBottom, float clipTop, Color32 color, Transform sourceTransform = null)
        {
            Rect drawingRect = quad.rect;
            if (drawingRect.height <= 0f || clipTop <= clipBottom) return true;
            if (drawingRect.yMin >= clipBottom && drawingRect.yMax <= clipTop)
                return renderer.DrawQuad(in quad, sourceTransform);
            float bottom = Mathf.Max(drawingRect.yMin, clipBottom);
            float top = Mathf.Min(drawingRect.yMax, clipTop);
            if (top <= bottom) return true;

            Vector4 uv = quad.uv;
            float uvBottom = Mathf.Lerp(uv.y, uv.w, (bottom - drawingRect.yMin) / drawingRect.height);
            float uvTop = Mathf.Lerp(uv.y, uv.w, (top - drawingRect.yMin) / drawingRect.height);
            Quad clipped = new Quad(new Rect(drawingRect.x, bottom, drawingRect.width, top - bottom),
                new Vector4(uv.x, uvBottom, uv.z, uvTop), color);
            return renderer.DrawQuad(clipped, sourceTransform);
        }

        public static void DrawSliced(this BatchMeshRenderer renderer, Transform sourceTransform, Sprite sprite, Rect rect, Rect original,
            float pixelsPerUnit, Color32 color, bool fillCenter)
        {
            if (sprite == null || sprite.border == Vector4.zero)
            {
                renderer.DrawSprite(sprite, rect, color, sourceTransform);
                return;
            }
            if (pixelsPerUnit <= 0f || float.IsNaN(pixelsPerUnit) || float.IsInfinity(pixelsPerUnit))
                throw new ArgumentOutOfRangeException(nameof(pixelsPerUnit));
            Vector4 border = sprite.border / pixelsPerUnit;
            Vector4 padding = DataUtility.GetPadding(sprite) / pixelsPerUnit;
            Vector4 outer = DataUtility.GetOuterUV(sprite);
            Vector4 inner = DataUtility.GetInnerUV(sprite);
            for (int axis = 0; axis < 2; ++axis)
            {
                if (original.size[axis] != 0f)
                {
                    float ratio = rect.size[axis] / original.size[axis];
                    border[axis] *= ratio;
                    border[axis + 2] *= ratio;
                }
                float sum = border[axis] + border[axis + 2];
                if (sum > rect.size[axis] && sum > 0f)
                {
                    float ratio = rect.size[axis] / sum;
                    border[axis] *= ratio;
                    border[axis + 2] *= ratio;
                }
            }
            Span<float> xs = stackalloc float[4] { rect.x + padding.x, rect.x + border.x, rect.xMax - border.z, rect.xMax - padding.z };
            Span<float> ys = stackalloc float[4] { rect.y + padding.y, rect.y + border.y, rect.yMax - border.w, rect.yMax - padding.w };
            Span<float> us = stackalloc float[4] { outer.x, inner.x, inner.z, outer.z };
            Span<float> vs = stackalloc float[4] { outer.y, inner.y, inner.w, outer.w };
            Span<Quad> quads = stackalloc Quad[9];
            int count = 0;
            for (int x = 0; x < 3; ++x)
                for (int y = 0; y < 3; ++y)
                {
                    if (!fillCenter && x == 1 && y == 1) continue;
                    quads[count++] = new Quad(new Rect(xs[x], ys[y], xs[x + 1] - xs[x], ys[y + 1] - ys[y]),
                        new Vector4(us[x], vs[y], us[x + 1], vs[y + 1]), color);
                }
            renderer.DrawQuads(quads.Slice(0, count), sourceTransform);
        }

        public static void DrawHorizontalFill(this BatchMeshRenderer renderer, Transform sourceTransform, Sprite sprite, Rect rect,
            Color32 color, float fillAmount, bool fromRight)
        {
            float amount = Mathf.Clamp01(fillAmount);
            if (amount <= 0f) return;
            Quad quad = CreateSpriteQuad(sprite, rect, color);
            rect = quad.rect;
            Vector4 uv = quad.uv;
            float width = rect.width * amount, uvWidth = (uv.z - uv.x) * amount;
            if (fromRight) { rect.x = rect.xMax - width; uv.x = uv.z - uvWidth; }
            else uv.z = uv.x + uvWidth;
            rect.width = width;
            renderer.DrawQuad(new Quad(rect, uv, color), sourceTransform);
        }

        public static void DrawVerticalFill(this BatchMeshRenderer renderer, Transform sourceTransform, Sprite sprite, Rect rect,
            Color32 color, float fillAmount, bool fromTop)
        {
            float amount = Mathf.Clamp01(fillAmount);
            if (amount <= 0f) return;
            Quad quad = CreateSpriteQuad(sprite, rect, color);
            rect = quad.rect;
            Vector4 uv = quad.uv;
            float height = rect.height * amount, uvHeight = (uv.w - uv.y) * amount;
            if (fromTop) { rect.y = rect.yMax - height; uv.y = uv.w - uvHeight; }
            else uv.w = uv.y + uvHeight;
            rect.height = height;
            renderer.DrawQuad(new Quad(rect, uv, color), sourceTransform);
        }

        public static void DrawRadialFill(this BatchMeshRenderer renderer, Transform sourceTransform, Sprite sprite, Rect rect,
            Color32 color, float fillAmount, BatchImage.FillOrigin fillOrigin, bool clockwise)
        {
            float amount = Mathf.Clamp01(fillAmount);
            if (amount <= 0f) return;
            Quad quad = CreateSpriteQuad(sprite, rect, color);
            rect = quad.rect;
            Vector4 uv = quad.uv;
            Span<Vector2> points = stackalloc Vector2[4];
            Span<Vector2> uvs = stackalloc Vector2[4];
            Span<Quad> quads = stackalloc Quad[4];
            int count = 0;
            for (int corner = 0; corner < 4; ++corner)
            {
                int origin = (int)fillOrigin;
                float value = clockwise ? amount * 4f - ((corner + origin) % 4) : amount * 4f - (3 - ((corner + origin) % 4));
                if (value <= 0f) continue;
                value = Mathf.Min(1f, value);
                float x0 = corner < 2 ? 0f : 0.5f, x1 = x0 + 0.5f;
                float y0 = corner == 0 || corner == 3 ? 0f : 0.5f, y1 = y0 + 0.5f;
                SetQuad(points, rect.xMin, rect.yMin, rect.xMax, rect.yMax, x0, y0, x1, y1);
                SetQuad(uvs, uv.x, uv.y, uv.z, uv.w, x0, y0, x1, y1);
                int cutCorner = (corner + 2) % 4;
                bool invert = clockwise;
                if ((cutCorner & 1) != 0) invert = !invert;
                if (invert || value < 1f)
                {
                    float angle = (invert ? 1f - value : value) * Mathf.PI * 0.5f;
                    float cos = Mathf.Cos(angle), sin = Mathf.Sin(angle);
                    RadialCut(points, cos, sin, invert, cutCorner);
                    RadialCut(uvs, cos, sin, invert, cutCorner);
                }
                quads[count++] = new Quad(points, uvs, color);
            }
            renderer.DrawQuads(quads.Slice(0, count), sourceTransform);
        }

        private static void SetQuad(Span<Vector2> result, float left, float bottom, float right, float top, float x0, float y0, float x1, float y1)
        {
            result[0] = new Vector2(Mathf.Lerp(left, right, x0), Mathf.Lerp(bottom, top, y0));
            result[1] = new Vector2(result[0].x, Mathf.Lerp(bottom, top, y1));
            result[2] = new Vector2(Mathf.Lerp(left, right, x1), result[1].y);
            result[3] = new Vector2(result[2].x, result[0].y);
        }

        private static void RadialCut(Span<Vector2> xy, float cos, float sin, bool invert, int corner)
        {
            int i0 = corner, i1 = (corner + 1) % 4, i2 = (corner + 2) % 4, i3 = (corner + 3) % 4;
            if ((corner & 1) != 0)
            {
                if (sin > cos) { cos /= sin; sin = 1f; if (invert) { xy[i1].x = Mathf.Lerp(xy[i0].x, xy[i2].x, cos); xy[i2].x = xy[i1].x; } }
                else if (cos > sin) { sin /= cos; cos = 1f; if (!invert) { xy[i2].y = Mathf.Lerp(xy[i0].y, xy[i2].y, sin); xy[i3].y = xy[i2].y; } }
                else { cos = 1f; sin = 1f; }
                if (!invert) xy[i3].x = Mathf.Lerp(xy[i0].x, xy[i2].x, cos);
                else xy[i1].y = Mathf.Lerp(xy[i0].y, xy[i2].y, sin);
            }
            else
            {
                if (cos > sin) { sin /= cos; cos = 1f; if (!invert) { xy[i1].y = Mathf.Lerp(xy[i0].y, xy[i2].y, sin); xy[i2].y = xy[i1].y; } }
                else if (sin > cos) { cos /= sin; sin = 1f; if (invert) { xy[i2].x = Mathf.Lerp(xy[i0].x, xy[i2].x, cos); xy[i3].x = xy[i2].x; } }
                else { cos = 1f; sin = 1f; }
                if (invert) xy[i3].y = Mathf.Lerp(xy[i0].y, xy[i2].y, sin);
                else xy[i1].x = Mathf.Lerp(xy[i0].x, xy[i2].x, cos);
            }
        }

        public static void DrawCircle(this BatchMeshRenderer renderer, Transform sourceTransform, Sprite sprite, Rect rect,
            Color32 color, int circleSegments)
        {
            Quad quad = CreateSpriteQuad(sprite, rect, color);
            rect = quad.rect;
            Vector4 uv = quad.uv;
            int segments = Mathf.Clamp(circleSegments, 3, 64);
            Vector2 center = rect.center, half = rect.size * 0.5f;
            Vector2 uvCenter = new Vector2((uv.x + uv.z) * 0.5f, (uv.y + uv.w) * 0.5f);
            Vector2 uvHalf = new Vector2((uv.z - uv.x) * 0.5f, (uv.w - uv.y) * 0.5f);
            Span<Vector2> points = stackalloc Vector2[4];
            Span<Vector2> uvs = stackalloc Vector2[4];
            Span<Quad> quads = stackalloc Quad[(segments + 1) / 2];
            int count = 0;
            for (int i = 0; i < segments; i += 2)
            {
                points[0] = center; uvs[0] = uvCenter;
                for (int j = 0; j < 3; ++j)
                {
                    if (j == 2 && i + 1 == segments) { points[3] = center; uvs[3] = uvCenter; continue; }
                    float angle = -2f * Mathf.PI * ((i + j) % segments) / segments;
                    Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                    points[j + 1] = center + Vector2.Scale(half, direction);
                    uvs[j + 1] = uvCenter + Vector2.Scale(uvHalf, direction);
                }
                quads[count++] = new Quad(points, uvs, color);
            }
            renderer.DrawQuads(quads.Slice(0, count), sourceTransform);
        }
    }
}
