using UnityEngine;

namespace Junnav.KingOfTablut
{
    internal sealed class TablutBoardFraming
    {
        private readonly Vector3[] corners = new Vector3[8];

        internal TablutBoardFraming(Bounds bounds, Vector3 position, Quaternion rotation)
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
                        corners[index++] = inverseRotation * (corner - position);
                    }
                }
            }
        }

        internal Vector3 Fit(Rect viewport, Vector2 slope, float nearClip, float padding)
        {
            Vector2 inset = viewport.size * padding;
            Axis horizontal = new(viewport.xMin + inset.x, viewport.xMax - inset.x, slope.x);
            Axis vertical = new(viewport.yMin + inset.y, viewport.yMax - inset.y, slope.y);
            float depthOffset = 0.0f;
            foreach (Vector3 corner in corners)
            {
                horizontal.Include(corner.x, corner.z);
                vertical.Include(corner.y, corner.z);
                depthOffset = Mathf.Max(depthOffset, nearClip - corner.z);
            }

            depthOffset = Mathf.Max(depthOffset, Mathf.Max(horizontal.RequiredDepth, vertical.RequiredDepth));
            return new Vector3(horizontal.ClosestOffset(depthOffset), vertical.ClosestOffset(depthOffset), -depthOffset);
        }

        internal Rect Project(Vector3 offset, Vector2 slope)
        {
            Vector2 min = Vector2.positiveInfinity;
            Vector2 max = Vector2.negativeInfinity;
            foreach (Vector3 corner in corners)
            {
                Vector3 point = corner - offset;
                Vector2 viewport = new(0.5f + point.x / (2.0f * slope.x * point.z),
                    0.5f + point.y / (2.0f * slope.y * point.z));
                min = Vector2.Min(min, viewport);
                max = Vector2.Max(max, viewport);
            }

            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        private struct Axis
        {
            private readonly float nearEdgeSlope;
            private readonly float farEdgeSlope;
            private float minOffset;
            private float maxOffset;

            internal Axis(float min, float max, float slope)
            {
                nearEdgeSlope = (2.0f * min - 1.0f) * slope;
                farEdgeSlope = (2.0f * max - 1.0f) * slope;
                minOffset = float.NegativeInfinity;
                maxOffset = float.PositiveInfinity;
            }

            // Moving the camera back widens the range of lateral offsets that keep every corner in view.
            internal float RequiredDepth => (minOffset - maxOffset) / (farEdgeSlope - nearEdgeSlope);

            internal void Include(float coordinate, float depth)
            {
                minOffset = Mathf.Max(minOffset, coordinate - farEdgeSlope * depth);
                maxOffset = Mathf.Min(maxOffset, coordinate - nearEdgeSlope * depth);
            }

            internal float ClosestOffset(float depthOffset)
            {
                // Keep the authored position on this axis whenever the board already fits.
                return Mathf.Clamp(0.0f, minOffset - farEdgeSlope * depthOffset,
                    maxOffset - nearEdgeSlope * depthOffset);
            }
        }
    }
}
