/*************************************************************************************
 * Author  : cunyu.fan
 * Time    : 2026/12/17
 * Title   : 
 * Desc    : 
*************************************************************************************/

using System;
using System.Collections.Generic;
using UnityEngine;
using System.Runtime.InteropServices;
using UnityEngine.Rendering;
#if ENABLE_PROFILER
using Unity.Profiling;
#endif

namespace FH.BatchUI
{
    /// <summary>One local-space quad corner, including its individual color.</summary>
    public readonly struct QuadPoint
    {
        public readonly Vector2 position;
        public readonly Vector2 uv;
        public readonly Color32 color;

        public QuadPoint(Vector2 position, Vector2 uv, Color32 color)
        {
            this.position = position;
            this.uv = uv;
            this.color = color;
        }
    }

    /// <summary>A local-space quad whose corners can have different colors.</summary>
    public readonly struct Quad
    {
        public readonly QuadPoint point0, point1, point2, point3;

        // These convenience properties describe the diagonal of a rectangular quad.
        public Rect rect => new Rect(point0.position.x, point0.position.y, point2.position.x - point0.position.x, point2.position.y - point0.position.y);
        public Vector4 uv => new Vector4(point0.uv.x, point0.uv.y, point2.uv.x, point2.uv.y);

        /// <summary>Points must follow the mesh's clockwise winding order.</summary>
        public Quad(QuadPoint point0, QuadPoint point1, QuadPoint point2, QuadPoint point3)
        {
            this.point0 = point0;
            this.point1 = point1;
            this.point2 = point2;
            this.point3 = point3;
        }

        public Quad(Rect rect, Vector4 uv, Color32 color)
        {
            point0 = new QuadPoint(new Vector2(rect.xMin, rect.yMin), new Vector2(uv.x, uv.y), color);
            point1 = new QuadPoint(new Vector2(rect.xMin, rect.yMax), new Vector2(uv.x, uv.w), color);
            point2 = new QuadPoint(new Vector2(rect.xMax, rect.yMax), new Vector2(uv.z, uv.w), color);
            point3 = new QuadPoint(new Vector2(rect.xMax, rect.yMin), new Vector2(uv.z, uv.y), color);
        }

        public Quad(ReadOnlySpan<Vector2> positions, ReadOnlySpan<Vector2> uvs, Color32 color)
        {
            if (positions.Length < 4 || uvs.Length < 4) throw new ArgumentException("Four positions and UVs are required.");
            point0 = new QuadPoint(positions[0], uvs[0], color);
            point1 = new QuadPoint(positions[1], uvs[1], color);
            point2 = new QuadPoint(positions[2], uvs[2], color);
            point3 = new QuadPoint(positions[3], uvs[3], color);
        }
    }

    /// <summary>Per-layer quad renderer with a transform stack and reusable vertex buffer.</summary>
    public sealed class BatchMeshRenderer : IDisposable
    {
#if ENABLE_PROFILER
        private static readonly ProfilerMarker UpdateMeshMarker = new ProfilerMarker("BatchUI.UpdateMesh");
#endif
        private const MeshUpdateFlags UploadFlags = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices;
        private static readonly VertexAttributeDescriptor[] VertexLayout =
        {
            new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3),
            new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 2)
        };

        /// <summary>Vertex layout used by the BatchCanvas mesh.</summary>
        [StructLayout(LayoutKind.Sequential)]
        private struct Vertex
        {
            public Vector3 position;
            public Color32 color;
            public Vector2 uv;

            public Vertex(Vector3 position, Color32 color, Vector2 uv)
            {
                this.position = position;
                this.color = color;
                this.uv = uv;
            }
        }

        private readonly int m_MaxVertices;
        private Vertex[] m_Vertices;
        private Vector3 m_Minimum = Vector3.positiveInfinity;
        private Vector3 m_Maximum = Vector3.negativeInfinity;
        private long m_RequiredVertices;
        private int m_OverflowFrame;
        private bool m_ResizePending;
        private Mesh m_Mesh;
        private int m_MeshCapacity;
        private bool m_Disposed;
        private readonly List<Matrix4x4> m_MatrixStack = new List<Matrix4x4>(4);
        private Matrix4x4 m_Matrix = Matrix4x4.identity;

        internal BatchMeshRenderer(int initialQuads, int maxQuads)
        {
            m_MaxVertices = checked(maxQuads * 4);
            m_Vertices = new Vertex[Math.Min(m_MaxVertices, checked(initialQuads * 4))];
        }

        public int capacity => m_Vertices.Length;
        public long requiredVertexCount => m_RequiredVertices;
        public bool overflowed => m_RequiredVertices > m_Vertices.Length;
        public Matrix4x4 matrix => m_Matrix;
        internal bool exceedsLimit => m_RequiredVertices > m_MaxVertices;
        internal int quadCount => (int)(m_RequiredVertices / 4);

        /// <summary>Pushes a local transform, composed after the current transform.</summary>
        public void PushMatrix(Matrix4x4 matrix)
        {
            ThrowIfDisposed();
            m_MatrixStack.Add(m_Matrix);
            m_Matrix = m_MatrixStack.Count == 1 ? matrix : m_Matrix * matrix;
        }

        /// <summary>Restores the transform saved by the matching PushMatrix.</summary>
        public void PopMatrix()
        {
            ThrowIfDisposed();
            int index = m_MatrixStack.Count - 1;
            if (index < 0) throw new InvalidOperationException("The matrix stack is empty.");
            m_Matrix = m_MatrixStack[index];
            m_MatrixStack.RemoveAt(index);
        }

        /// <summary>Draws a quad using the current matrix and an optional local-to-world Transform.</summary>
        public bool DrawQuad(in Quad quad, Transform sourceTransform = null)
        {
            if (!TryReserveQuads(1, out Span<Vertex> vertices)) return false;
            Matrix4x4 localToBatch = sourceTransform != null ? m_Matrix * sourceTransform.localToWorldMatrix : m_Matrix;
            WriteQuad(vertices, quad, in localToBatch);
            return true;
        }

        /// <summary>
        /// Draws multiple quads using the current matrix and an optional Transform. If capacity is insufficient,
        /// the entire request is counted for the next rebuild and no vertices are written.
        /// </summary>
        public bool DrawQuads(ReadOnlySpan<Quad> quads, Transform sourceTransform = null)
        {
            if (quads.IsEmpty) { ThrowIfDisposed(); return true; }
            if (!TryReserveQuads(quads.Length, out Span<Vertex> vertices)) return false;
            Matrix4x4 localToBatch = sourceTransform != null ? m_Matrix * sourceTransform.localToWorldMatrix : m_Matrix;
            for (int i = 0; i < quads.Length; ++i)
                WriteQuad(vertices.Slice(i * 4, 4), quads[i], in localToBatch);
            return true;
        }

        private void WriteQuad(Span<Vertex> vertices, in Quad quad, in Matrix4x4 localToBatch)
        {
            vertices[0] = TransformVertex(in quad.point0, in localToBatch);
            vertices[1] = TransformVertex(in quad.point1, in localToBatch);
            vertices[2] = TransformVertex(in quad.point2, in localToBatch);
            vertices[3] = TransformVertex(in quad.point3, in localToBatch);
        }

        // All source points lie in the graphic's XY plane. Include transformed Z
        // in the bounds while writing, avoiding a second pass over the buffer.
        private Vertex TransformVertex(in QuadPoint point, in Matrix4x4 matrix)
        {
            float x = point.position.x, y = point.position.y;
            Vector3 position = new Vector3(
                matrix.m00 * x + matrix.m01 * y + matrix.m03,
                matrix.m10 * x + matrix.m11 * y + matrix.m13,
                matrix.m20 * x + matrix.m21 * y + matrix.m23);
            if (position.x < m_Minimum.x) m_Minimum.x = position.x;
            if (position.y < m_Minimum.y) m_Minimum.y = position.y;
            if (position.z < m_Minimum.z) m_Minimum.z = position.z;
            if (position.x > m_Maximum.x) m_Maximum.x = position.x;
            if (position.y > m_Maximum.y) m_Maximum.y = position.y;
            if (position.z > m_Maximum.z) m_Maximum.z = position.z;
            return new Vertex(position, point.color, point.uv);
        }

        /// <summary>
        /// Updates and returns this renderer's mesh. The returned mesh remains owned
        /// by this renderer and must not be destroyed by the caller.
        /// </summary>
        public Mesh UpdateMesh()
        {
#if ENABLE_PROFILER
            using var updateSample = UpdateMeshMarker.Auto();
#endif
            ThrowIfDisposed();
            if (overflowed) throw new InvalidOperationException("An incomplete vertex buffer cannot be uploaded.");

            if (m_Mesh == null)
            {
                m_Mesh = new Mesh { name = "Batch Layer Mesh", hideFlags = HideFlags.HideAndDontSave };
                m_Mesh.MarkDynamic();
                m_MeshCapacity = 0;
            }
            Mesh mesh = m_Mesh;
            EnsureMeshCapacity(quadCount);
            int vertexCount = (int)m_RequiredVertices;
            Bounds bounds = new Bounds();
            if (vertexCount > 0)
            {
                mesh.SetVertexBufferData(m_Vertices, 0, 0, vertexCount, 0, UploadFlags);
                bounds.SetMinMax(m_Minimum, m_Maximum);
            }
            Vector3 size = bounds.size;
            size.z = Mathf.Max(size.z, 0.01f);
            bounds.size = size;
            mesh.bounds = bounds;
            mesh.SetSubMesh(0, new SubMeshDescriptor(0, quadCount * 6, MeshTopology.Triangles)
            {
                firstVertex = 0,
                vertexCount = vertexCount,
                bounds = bounds
            }, UploadFlags);
            return mesh;
        }

        private void EnsureMeshCapacity(int requestedQuads)
        {
            if (m_MeshCapacity > 0 && m_Mesh.vertexCount == m_MeshCapacity * 4 &&
                requestedQuads <= m_MeshCapacity) return;

            int maxQuads = m_MaxVertices / 4;
            int capacity = Math.Min(maxQuads, Math.Max(32, Mathf.NextPowerOfTwo(requestedQuads)));
            ushort[] indices = new ushort[capacity * 6];
            for (int i = 0; i < capacity; ++i)
            {
                int vertex = i * 4, index = i * 6;
                indices[index] = (ushort)vertex;
                indices[index + 1] = (ushort)(vertex + 1);
                indices[index + 2] = (ushort)(vertex + 2);
                indices[index + 3] = (ushort)(vertex + 2);
                indices[index + 4] = (ushort)(vertex + 3);
                indices[index + 5] = (ushort)vertex;
            }
            m_Mesh.SetVertexBufferParams(capacity * 4, VertexLayout);
            m_Mesh.SetIndexBufferParams(indices.Length, IndexFormat.UInt16);
            m_Mesh.SetIndexBufferData(indices, 0, 0, indices.Length, UploadFlags);
            m_Mesh.subMeshCount = 1;
            m_MeshCapacity = capacity;
        }

        /// <summary>Releases the owned mesh and vertex buffer. Safe to call more than once.</summary>
        public void Dispose() { Dispose(false); }

        internal void Dispose(bool immediate)
        {
            if (m_Disposed) return;
            m_Disposed = true;
            if (m_Mesh != null)
            {
                if (!immediate && Application.isPlaying) UnityEngine.Object.Destroy(m_Mesh);
                else UnityEngine.Object.DestroyImmediate(m_Mesh);
            }
            m_Mesh = null;
            m_MeshCapacity = 0;
            m_Vertices = Array.Empty<Vertex>();
            m_RequiredVertices = 0;
            m_MatrixStack.Clear();
        }

        private void ThrowIfDisposed()
        {
            if (m_Disposed) throw new ObjectDisposedException(nameof(BatchMeshRenderer));
        }

        internal void BeginDraw()
        {
            ThrowIfDisposed();
            m_RequiredVertices = 0;
            m_Minimum = Vector3.positiveInfinity;
            m_Maximum = Vector3.negativeInfinity;
            m_MatrixStack.Clear();
            m_Matrix = Matrix4x4.identity;
        }

        internal void DeferResize()
        {
            m_ResizePending = true;
            m_OverflowFrame = Time.frameCount;
        }

        internal bool TryResizeForNextFrame()
        {
            if (!m_ResizePending) return true;
            if (Application.isPlaying && Time.frameCount == m_OverflowFrame) return false;

            int required = (int)Math.Min(m_RequiredVertices, m_MaxVertices);
            int capacity = Math.Min(m_MaxVertices, Mathf.NextPowerOfTwo(required));
            m_Vertices = new Vertex[capacity];
            m_ResizePending = false;
            return true;
        }


        /// <summary>
        /// Reserves consecutive quads. The requested size is counted even when
        /// the current buffer is too small; the returned span is then empty.
        /// Vertices written directly must be transformed into the mesh's local space.
        /// For graphic-local vertices, multiply <see cref="matrix"/> by the graphic's
        /// localToWorldMatrix after the reservation succeeds.
        /// </summary>
        private bool TryReserveQuads(int count, out Span<Vertex> vertices)
        {
            ThrowIfDisposed();
            if (count < 0) throw new ArgumentOutOfRangeException(nameof(count));
            long start = m_RequiredVertices;
            long added = (long)count * 4;
            m_RequiredVertices = start > long.MaxValue - added ? long.MaxValue : start + added;
            if (m_RequiredVertices > m_Vertices.Length)
            {
                vertices = Span<Vertex>.Empty;
                return false;
            }

            vertices = m_Vertices.AsSpan((int)start, (int)added);
            return true;
        }
    }
}
