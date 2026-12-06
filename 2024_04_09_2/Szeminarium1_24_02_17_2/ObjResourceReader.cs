using Silk.NET.Maths;
using Silk.NET.OpenGL;
using System.Globalization;

namespace Szeminarium1_24_02_17_2
{
    internal class ObjResourceReader
    {
        public static unsafe GlObject CreateFromResource(GL Gl, string resourceName, float[] faceColor)
        {
            uint vao = Gl.GenVertexArray();
            Gl.BindVertexArray(vao);

            ReadObjData(resourceName, out var objVertices, out var objNormals, out var objFaces);

            List<float> glVertices = new List<float>();
            List<float> glColors = new List<float>();
            List<uint> glIndices = new List<uint>();

            CreateGlArraysFromObjArrays(faceColor, objVertices, objNormals, objFaces, glVertices, glColors, glIndices);

            return CreateOpenGlObject(Gl, vao, glVertices, glColors, glIndices);
        }

        public static unsafe GlObject CreateTeapotWithColor(GL Gl, float[] faceColor)
        {
            return CreateFromResource(Gl, "Szeminarium1_24_02_17_2.Resources.teapot.obj", faceColor);
        }

        private static unsafe GlObject CreateOpenGlObject(GL Gl, uint vao, List<float> glVertices, List<float> glColors, List<uint> glIndices)
        {
            uint offsetPos = 0;
            uint offsetNormal = offsetPos + (3 * sizeof(float));
            uint vertexSize = offsetNormal + (3 * sizeof(float));

            uint vertices = Gl.GenBuffer();
            Gl.BindBuffer(GLEnum.ArrayBuffer, vertices);
            Gl.BufferData(GLEnum.ArrayBuffer, (ReadOnlySpan<float>)glVertices.ToArray().AsSpan(), GLEnum.StaticDraw);
            Gl.VertexAttribPointer(0, 3, VertexAttribPointerType.Float, false, vertexSize, (void*)offsetPos);
            Gl.EnableVertexAttribArray(0);

            Gl.EnableVertexAttribArray(2);
            Gl.VertexAttribPointer(2, 3, VertexAttribPointerType.Float, false, vertexSize, (void*)offsetNormal);

            uint colors = Gl.GenBuffer();
            Gl.BindBuffer(GLEnum.ArrayBuffer, colors);
            Gl.BufferData(GLEnum.ArrayBuffer, (ReadOnlySpan<float>)glColors.ToArray().AsSpan(), GLEnum.StaticDraw);
            Gl.VertexAttribPointer(1, 4, VertexAttribPointerType.Float, false, 0, null);
            Gl.EnableVertexAttribArray(1);

            uint indices = Gl.GenBuffer();
            Gl.BindBuffer(GLEnum.ElementArrayBuffer, indices);
            Gl.BufferData(GLEnum.ElementArrayBuffer, (ReadOnlySpan<uint>)glIndices.ToArray().AsSpan(), GLEnum.StaticDraw);

            Gl.BindBuffer(GLEnum.ArrayBuffer, 0);
            uint indexArrayLength = (uint)glIndices.Count;

            return new GlObject(vao, vertices, colors, indices, indexArrayLength, Gl);
        }

        private static unsafe void CreateGlArraysFromObjArrays(
            float[] faceColor,
            List<float[]> objVertices,
            List<float[]> objNormals,
            List<(int[] vertexIndices, int[] normalIndices)> objFaces,
            List<float> glVertices,
            List<float> glColors,
            List<uint> glIndices)
        {
            Dictionary<string, int> glVertexIndices = new Dictionary<string, int>();

            foreach (var (vertexIdx, normalIdx) in objFaces)
            {
                var aObjVertex = objVertices[vertexIdx[0] - 1];
                var a = new Vector3D<float>(aObjVertex[0], aObjVertex[1], aObjVertex[2]);
                var bObjVertex = objVertices[vertexIdx[1] - 1];
                var b = new Vector3D<float>(bObjVertex[0], bObjVertex[1], bObjVertex[2]);
                var cObjVertex = objVertices[vertexIdx[2] - 1];
                var c = new Vector3D<float>(cObjVertex[0], cObjVertex[1], cObjVertex[2]);

                var fallbackNormal = Vector3D.Normalize(Vector3D.Cross(b - a, c - a));

                for (int i = 0; i < vertexIdx.Length; ++i)
                {
                    var objVertex = objVertices[vertexIdx[i] - 1];

                    Vector3D<float> normal;
                    if (normalIdx != null && normalIdx[i] > 0 && normalIdx[i] <= objNormals.Count)
                    {
                        var vn = objNormals[normalIdx[i] - 1];
                        normal = Vector3D.Normalize(new Vector3D<float>(vn[0], vn[1], vn[2]));
                    }
                    else
                    {
                        normal = fallbackNormal;
                    }

                    List<float> glVertex = new List<float>();
                    glVertex.AddRange(objVertex);
                    glVertex.Add(normal.X);
                    glVertex.Add(normal.Y);
                    glVertex.Add(normal.Z);

                    var glVertexStringKey = string.Join(" ", glVertex);
                    if (!glVertexIndices.ContainsKey(glVertexStringKey))
                    {
                        glVertices.AddRange(glVertex);
                        glColors.AddRange(faceColor);
                        glVertexIndices.Add(glVertexStringKey, glVertexIndices.Count);
                    }

                    glIndices.Add((uint)glVertexIndices[glVertexStringKey]);
                }
            }
        }

        private static void ReadObjData(
            string resourceName,
            out List<float[]> objVertices,
            out List<float[]> objNormals,
            out List<(int[] vertexIndices, int[] normalIndices)> objFaces)
        {
            objVertices = new List<float[]>();
            objNormals = new List<float[]>();
            objFaces = new List<(int[], int[])>();

            using Stream objStream = typeof(ObjResourceReader).Assembly.GetManifestResourceStream(resourceName)
                ?? throw new FileNotFoundException($"Beagyazott eroforras nem talalhato: {resourceName}");
            using StreamReader objReader = new StreamReader(objStream);

            while (!objReader.EndOfStream)
            {
                var line = objReader.ReadLine();

                if (string.IsNullOrWhiteSpace(line) || line.TrimStart().StartsWith("#"))
                    continue;

                var parts = line.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length < 2)
                    continue;

                switch (parts[0])
                {
                    case "v":
                        objVertices.Add(new float[]
                        {
                            float.Parse(parts[1], CultureInfo.InvariantCulture),
                            float.Parse(parts[2], CultureInfo.InvariantCulture),
                            float.Parse(parts[3], CultureInfo.InvariantCulture)
                        });
                        break;

                    case "vn":
                        objNormals.Add(new float[]
                        {
                            float.Parse(parts[1], CultureInfo.InvariantCulture),
                            float.Parse(parts[2], CultureInfo.InvariantCulture),
                            float.Parse(parts[3], CultureInfo.InvariantCulture)
                        });
                        break;

                    case "f":
                        int count = parts.Length - 1;
                        int[] vIndices = new int[count];
                        int[] nIndices = new int[count];
                        bool hasNormals = false;

                        for (int i = 0; i < count; i++)
                        {
                            var tokens = parts[i + 1].Split('/');
                            int vIdx = int.Parse(tokens[0]);
                            vIndices[i] = vIdx < 0 ? objVertices.Count + vIdx + 1 : vIdx;

                            if (tokens.Length >= 3 && !string.IsNullOrEmpty(tokens[2]))
                            {
                                int nIdx = int.Parse(tokens[2]);
                                nIndices[i] = nIdx < 0 ? objNormals.Count + nIdx + 1 : nIdx;
                                hasNormals = true;
                            }
                        }

                        for (int i = 1; i < count - 1; i++)
                        {
                            int[] triV = { vIndices[0], vIndices[i], vIndices[i + 1] };
                            int[] triN = hasNormals ? new int[] { nIndices[0], nIndices[i], nIndices[i + 1] } : null;
                            objFaces.Add((triV, triN));
                        }
                        break;
                }
            }
        }
    }
}