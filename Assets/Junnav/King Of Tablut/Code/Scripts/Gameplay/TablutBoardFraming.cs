using System;
using UnityEngine;

namespace Junnav.KingOfTablut
{
    internal sealed class TablutBoardFraming
    {
        private readonly Vector3[] corners = new Vector3[8];

        internal TablutBoardFraming(Bounds bounds, Vector3 focus, Quaternion rotation)
        {
            Quaternion inverseRotation = Quaternion.Inverse(rotation);
            int index = 0;
            for (int x = -1; x <= 1; x += 2)
            {
                for (int y = -1; y <= 1; y += 2)
                {
                    for (int z = -1; z <= 1; z += 2)
                    {
                        Vector3 corner = bounds.center + Vector3.Scale(bounds.extents, new Vector3(x, y, z));
                        corners[index++] = inverseRotation * (corner - focus);
                    }
                }
            }
        }

        internal Vector3 Fit(Rect viewport, Vector2 slope, float nearClip, float padding, float preferredDepth,
            float? preferredCenterY = null)
        {
            Vector2 inset = viewport.size * padding;
            Axis horizontal = new(viewport.xMin + inset.x, viewport.xMax - inset.x, slope.x);
            Axis vertical = new(viewport.yMin + inset.y, viewport.yMax - inset.y, slope.y);
            float depthOffset = preferredDepth;
            foreach (Vector3 corner in corners)
            {
                horizontal.Include(corner.x, corner.z);
                vertical.Include(corner.y, corner.z);
                depthOffset = Mathf.Max(depthOffset, nearClip - corner.z);
            }

            depthOffset = Mathf.Max(depthOffset, Mathf.Max(horizontal.RequiredDepth, vertical.RequiredDepth));
            float offsetY = -vertical.CenterSlope * depthOffset;
            if (preferredCenterY.HasValue)
            {
                // Keep the board as close to screen center as the fitted bounds allow.
                float preferredSlope = (2.0f * preferredCenterY.Value - 1.0f) * slope.y;
                offsetY = vertical.ClampOffset(-preferredSlope * depthOffset, depthOffset);
            }
            return new Vector3(-horizontal.CenterSlope * depthOffset, offsetY, -depthOffset);
        }

        internal Vector2 ClampPan(Vector3 fittedOffset, Rect viewport, Vector2 slope, Vector2 pan)
        {
            Axis horizontal = new(viewport.xMin, viewport.xMax, slope.x);
            Axis vertical = new(viewport.yMin, viewport.yMax, slope.y);
            foreach (Vector3 corner in corners)
            {
                Vector3 point = corner - fittedOffset;
                horizontal.Include(point.x, point.z);
                vertical.Include(point.y, point.z);
            }

            return new Vector2(horizontal.ClampPan(pan.x), vertical.ClampPan(pan.y));
        }

        internal Rect Project(Vector3 offset, Vector2 slope)
        {
            Vector2 min = Vector2.positiveInfinity;
            Vector2 max = Vector2.negativeInfinity;
            foreach (Vector3 corner in corners)
            {
                Vector2 viewport = ProjectPoint(corner - offset, slope);
                min = Vector2.Min(min, viewport);
                max = Vector2.Max(max, viewport);
            }

            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        internal void ProjectSurface(Vector3 offset, Vector2 slope, Span<Vector2> surface)
        {
            // Follow the four XZ corners in order. Each pair shares its X coordinate.
            surface[0] = ProjectPoint(corners[0] - offset, slope);
            surface[1] = ProjectPoint(corners[1] - offset, slope);
            surface[2] = ProjectPoint(corners[5] - offset, slope);
            surface[3] = ProjectPoint(corners[4] - offset, slope);
        }

        internal static bool OverlapsSurface(Rect panel, ReadOnlySpan<Vector2> surface)
        {
            Vector2 halfSize = panel.size * 0.5f;
            for (int i = 0; i < surface.Length; i++)
            {
                Vector2 start = surface[i];
                Vector2 edge = surface[(i + 1) % surface.Length] - start;
                Vector2 inward = new(-edge.y, edge.x);
                Vector2 opposite = surface[(i + 2) % surface.Length] - start;
                if (Vector2.Dot(inward, opposite) < 0.0f)
                {
                    inward = -inward;
                }

                // The bounds already overlap. The panel can still sit outside a sloped edge.
                float reach = Mathf.Abs(inward.x) * halfSize.x + Mathf.Abs(inward.y) * halfSize.y;
                if (Vector2.Dot(inward, panel.center - start) + reach <= 0.0f)
                {
                    return false;
                }
            }

            return true;
        }

        private static Vector2 ProjectPoint(Vector3 point, Vector2 slope)
        {
            return new Vector2(0.5f + point.x / (2.0f * slope.x * point.z),
                0.5f + point.y / (2.0f * slope.y * point.z));
        }

        private struct Axis
        {
            private readonly float nearEdgeSlope;
            private readonly float farEdgeSlope;
            private float minOffset;
            private float maxOffset;

            internal float CenterSlope => (nearEdgeSlope + farEdgeSlope) * 0.5f;

            internal Axis(float min, float max, float slope)
            {
                nearEdgeSlope = (2.0f * min - 1.0f) * slope;
                farEdgeSlope = (2.0f * max - 1.0f) * slope;
                minOffset = float.NegativeInfinity;
                maxOffset = float.PositiveInfinity;
            }

            // Find the distance needed on both sides while the focus stays on the center ray.
            internal float RequiredDepth => Mathf.Max(minOffset / (farEdgeSlope - CenterSlope),
                -maxOffset / (CenterSlope - nearEdgeSlope));

            internal void Include(float coordinate, float depth)
            {
                minOffset = Mathf.Max(minOffset, coordinate - farEdgeSlope * depth);
                maxOffset = Mathf.Min(maxOffset, coordinate - nearEdgeSlope * depth);
            }

            internal float ClampOffset(float offset, float depth)
            {
                return Mathf.Clamp(offset, minOffset - farEdgeSlope * depth, maxOffset - nearEdgeSlope * depth);
            }

            internal float ClampPan(float offset)
            {
                // After zooming, these limits let either edge come into view if they cannot fit together.
                return Mathf.Clamp(offset, Mathf.Min(minOffset, maxOffset), Mathf.Max(minOffset, maxOffset));
            }
        }
    }
}
