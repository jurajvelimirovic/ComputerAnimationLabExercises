using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public class LSystemRenderer : MonoBehaviour
{
    public GameObject renderedStem;
    public GameObject renderedLeaves;

    public Dictionary<char, Vector3> rotationSymbolDirections = new Dictionary<char, Vector3>()
    {
        { '+', Vector3.right },
        { '-', Vector3.left },
        { '?', Vector3.forward },
        { '!', Vector3.back },
    };

    public Material BaseMatStem;
    public Material BaseMatLeaves;

    public float rotationAngle = 15.0f;
    public float stemThickness = 10f;
    public float lengthUnit = 0.005f;
    public float leafSize = 0.02f;
    public float loopThicknessRatio = 0.9f;
    public int numSegmentsPerLoop = 7;
    public Texture2D StemTexture;
    public Texture2D LeafTexture;

    private List<Vector3> GenerateLoopVertices(int segments, float radius, Vector3 center, Vector3 up)
    {
        var vertices = new List<Vector3>();
        vertices.Add(center);

        for (int i = 0; i < segments; i++)
        {
            float angle = 2 * Mathf.PI * i / segments;
            float x = center.x + radius * Mathf.Cos(angle);
            float z = center.z + radius * Mathf.Sin(angle);
            vertices.Add(new Vector3(x, center.y, z));
        }

        // Rotate the loop to align with the 'up' vector
        Quaternion q;

        // This is the shortest arc quaternion between Vector3.up and up
        Vector3 a = Vector3.Cross(Vector3.up, up);
        q.x = a.x;
        q.y = a.y;
        q.z = a.z;
        q.w = up.magnitude + Vector3.Dot(Vector3.up, up);
        q.Normalize();

        for (int i = 0; i < vertices.Count; i++)
        {
            Vector3 dir = vertices[i] - center;
            dir = q * dir;
            vertices[i] = center + dir;
        }

        return vertices;
    }

    private List<int> GenerateLoopIndices(int segments, int iStart = 0, bool reverseWindingOrder = false)
    {
        var indices = new List<int>();

        if (reverseWindingOrder)
        {
            for (int i = 1; i <= segments; i++)
            {
                indices.Add(0 + iStart);
                indices.Add(i % segments + 1 + iStart);
                indices.Add(i + iStart);
            }
            return indices;
        }
        else
        {
            for (int i = 1; i <= segments; i++)
            {
                indices.Add(0 + iStart);
                indices.Add(i + iStart);
                indices.Add(i % segments + 1 + iStart);
            }
        }
        return indices;
    }

    public Mesh AddSegment(Mesh mesh, int segments, float radiusStart, float radiusEnd, float length, Vector3 beginning, Vector3 up)
    {
        int iStart = mesh.vertexCount;

        // A segment is composed of two loops connected by quads
        var vertices = new List<Vector3>();
        var indices = new List<int>();
        var normals = new List<Vector3>();

        Vector3 start = beginning;
        Vector3 end = beginning + up * length;

        vertices.AddRange(GenerateLoopVertices(segments, radiusStart, start, up));
        vertices.AddRange(GenerateLoopVertices(segments, radiusEnd, end, up));

        indices.AddRange(GenerateLoopIndices(segments, iStart));
        indices.AddRange(GenerateLoopIndices(segments, iStart + segments + 1, true));

        // Connect the two loops with quads
        for (int i = 1; i <= segments; i++)
        {
            int currentStart = iStart + i;
            int nextStart = iStart + (i % segments) + 1;
            int currentEnd = iStart + segments + 1 + i;
            int nextEnd = iStart + segments + 1 + (i % segments) + 1;

            // First triangle of the quad
            indices.Add(currentEnd);
            indices.Add(nextStart);
            indices.Add(currentStart);

            // Second triangle of the quad
            indices.Add(currentEnd);
            indices.Add(nextEnd);
            indices.Add(nextStart);
        }

        List<Vector3> existingVertices = new List<Vector3>();
        existingVertices.AddRange(mesh.vertices);
        existingVertices.AddRange(vertices);
        mesh.SetVertices(existingVertices);

        List<int> existingIndices = new List<int>();
        existingIndices.AddRange(mesh.triangles);
        existingIndices.AddRange(indices);
        mesh.SetTriangles(existingIndices, 0);

        return mesh;
    }

    private Mesh AddLeaf(Mesh mesh, Vector3 position, Vector3 up, float size)
    {
        int iStart = mesh.vertexCount;

        // Existing data
        var existingVertices = new List<Vector3>(mesh.vertices);
        var existingTriangles = new List<int>(mesh.triangles);
        var existingNormals = new List<Vector3>(mesh.normals);
        var existingUVs = new List<Vector2>(mesh.uv);

        int originalVertexCount = iStart;

        // Ensure normals and uvs are padded to match existing vertex count
        while (existingNormals.Count < originalVertexCount)
        {
            existingNormals.Add(Vector3.up);
        }
        while (existingUVs.Count < originalVertexCount)
        {
            existingUVs.Add(Vector2.zero);
        }

        // Orientation
        Vector3 upDir = (up == Vector3.zero) ? Vector3.up : up.normalized;

        // Choose an arbitrary axis not parallel to upDir
        Vector3 arbitrary = Mathf.Abs(Vector3.Dot(upDir, Vector3.up)) < 0.99f ? Vector3.up : Vector3.right;
        Vector3 right = Vector3.Cross(arbitrary, upDir).normalized;
        if (right == Vector3.zero)
        {
            // fallback
            right = Vector3.Cross(Vector3.forward, upDir).normalized;
        }

        float halfHeight = size;
        float halfWidth = size * 0.5f;

        // Quad vertices (centered on position)
        Vector3 v0 = position - upDir * halfHeight - right * halfWidth;
        Vector3 v1 = position - upDir * halfHeight + right * halfWidth;
        Vector3 v2 = position + upDir * halfHeight + right * halfWidth;
        Vector3 v3 = position + upDir * halfHeight - right * halfWidth;

        existingVertices.Add(v0);
        existingVertices.Add(v1);
        existingVertices.Add(v2);
        existingVertices.Add(v3);

        // Single-face normal (front)
        Vector3 normal = Vector3.Cross(right, upDir).normalized;
        if (normal == Vector3.zero) normal = upDir; // fallback

        existingNormals.Add(normal);
        existingNormals.Add(normal);
        existingNormals.Add(normal);
        existingNormals.Add(normal);

        // UVs - ensure correct mapping
        existingUVs.Add(new Vector2(0f, 0f)); // v0
        existingUVs.Add(new Vector2(1f, 0f)); // v1
        existingUVs.Add(new Vector2(1f, 1f)); // v2
        existingUVs.Add(new Vector2(0f, 1f)); // v3

        // Triangles (two triangles forming the quad)
        existingTriangles.Add(iStart + 0);
        existingTriangles.Add(iStart + 1);
        existingTriangles.Add(iStart + 2);

        existingTriangles.Add(iStart + 0);
        existingTriangles.Add(iStart + 2);
        existingTriangles.Add(iStart + 3);

        // Commit to mesh
        mesh.SetVertices(existingVertices);
        mesh.SetTriangles(existingTriangles, 0);
        mesh.SetNormals(existingNormals);
        mesh.SetUVs(0, existingUVs);

        return mesh;
    }

    public int RecursiveParseLSystemLevel(
        Mesh stemMesh,
        Mesh leafMesh,
        LSystemState system,
        int startPos,
        Vector3 currentUp,
        Vector3 currentLoc,
        float currentThickness,
        int level = 0
    ) {
        int pos = startPos;
        for (; pos < system.currentString.Length; pos++)
        {
            switch (system.currentString[pos])
            {
                case 'F':
                    // Moves forward and draws a segment
                    float nextThickness = currentThickness * loopThicknessRatio;
                    stemMesh = AddSegment(
                        stemMesh,
                        numSegmentsPerLoop,
                        currentThickness,
                        nextThickness,
                        lengthUnit,
                        currentLoc,
                        currentUp
                    );
                    // Move the origin forward
                    currentLoc = currentLoc + currentUp * lengthUnit;
                    currentThickness = nextThickness;
                    break;
                case '+':
                case '-':
                case '?':
                case '!':
                    // Rotate around the specified axis
                    Vector3 rotationAxis = rotationSymbolDirections[system.currentString[pos]];
                    Quaternion rotation = Quaternion.AngleAxis(rotationAngle, rotationAxis);
                    // Rotate the current up vector
                    currentUp = rotation * currentUp;
                    break;
                case '[':
                    // Start a new branch
                    pos = RecursiveParseLSystemLevel(
                        stemMesh,
                        leafMesh,
                        system,
                        pos + 1,
                        currentUp,
                        currentLoc,
                        currentThickness,
                        level + 1
                    );
                    break;
                case ']':
                    // End the current branch
                    // Note - since we're ending the branch, mark this spot and orientation
                    // and place a leaf here
                    AddLeaf(leafMesh, currentLoc, currentUp, leafSize);

                    return pos;
                default:
                    break;
            }
        }

        return pos;
    }

    public (Mesh, Mesh) MeshesFromLSystem(LSystemState system)
    {
        Mesh stemMesh = new Mesh();
        Mesh leafMesh = new Mesh();

        RecursiveParseLSystemLevel(
            stemMesh,
            leafMesh,
            system,
            0,
            Vector3.up,
            Vector3.zero,
            stemThickness
        );

        stemMesh.RecalculateNormals();
        leafMesh.RecalculateNormals();

        //Recale the mesh to fit within a unit cube
        var sizeY = stemMesh.bounds.max.y - stemMesh.bounds.min.y;
        float scaleFactor = 1.0f / sizeY;

        // Rescale stem
        var verticesStem = stemMesh.vertices;
        for (int i = 0; i < verticesStem.Length; i++)
        {
            verticesStem[i] = verticesStem[i] * scaleFactor;
        }
        stemMesh.vertices = verticesStem;

        // Rescale leaves
        var verticesLeaves = leafMesh.vertices;
        for (int i = 0; i < verticesLeaves.Length; i++)
        {
            verticesLeaves[i] = verticesLeaves[i] * scaleFactor;
        }
        leafMesh.vertices = verticesLeaves;

        stemMesh.RecalculateBounds();
        leafMesh.RecalculateBounds();

        return (stemMesh, leafMesh);
    }

    public void RenderLSystem(LSystemState system)
    {
        var meshes = MeshesFromLSystem(system);

        var filterStem = renderedStem.GetComponent<MeshFilter>();
        var filterLeaves = renderedLeaves.GetComponent<MeshFilter>();
        (filterStem.mesh, filterLeaves.mesh) = meshes;

        // Set the materials of both the stem and leaves

        var stemRenderer = renderedStem.GetComponent<MeshRenderer>();
        var leavesRenderer = renderedLeaves.GetComponent<MeshRenderer>();

        stemRenderer.material = new Material(BaseMatStem);
        stemRenderer.material.mainTexture = StemTexture;

        leavesRenderer.material = new Material(BaseMatLeaves);
        leavesRenderer.material.mainTexture = LeafTexture;
    }
}
