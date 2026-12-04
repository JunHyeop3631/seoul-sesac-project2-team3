using System.Collections.Generic;
using UnityEngine;

namespace Game.Prototype.Editor
{
    // 씬 빌더용 절차적 메시. UV 는 미터 단위라서 재질 타일링 = 1 / 텍스처 실제 크기.
    public static class MeshKit
    {
        class Builder
        {
            public readonly List<Vector3> v = new List<Vector3>();
            public readonly List<Vector3> n = new List<Vector3>();
            public readonly List<Vector2> uv = new List<Vector2>();
            public readonly List<int> t = new List<int>();

            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud)
            {
                // a-b-c-d 반시계(바깥에서 볼 때 시계) 순서
                int i = v.Count;
                var normal = Vector3.Cross(b - a, d - a).normalized;
                v.Add(a); v.Add(b); v.Add(c); v.Add(d);
                n.Add(normal); n.Add(normal); n.Add(normal); n.Add(normal);
                uv.Add(ua); uv.Add(ub); uv.Add(uc); uv.Add(ud);
                t.Add(i); t.Add(i + 1); t.Add(i + 2);
                t.Add(i); t.Add(i + 2); t.Add(i + 3);
            }

            public Mesh Build(string name)
            {
                var m = new Mesh { name = name };
                if (v.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                m.SetVertices(v);
                m.SetNormals(n);
                m.SetUVs(0, uv);
                m.SetTriangles(t, 0);
                m.RecalculateBounds();
                m.RecalculateTangents();
                return m;
            }
        }

        // 축 정렬 상자. 중심 기준.
        public static Mesh Box(Vector3 size, string name = "Box")
        {
            var b = new Builder();
            AddBox(b, Vector3.zero, size);
            return b.Build(name);
        }

        static void AddBox(Builder b, Vector3 c, Vector3 s)
        {
            var h = s * 0.5f;
            Vector3 p(float x, float y, float z) => c + new Vector3(x * h.x, y * h.y, z * h.z);
            // +Z (앞에서 보면 -Z 쪽이 보이는 면이 '앞'이지만 여기선 단순히 여섯 면)
            b.Quad(p(1, -1, 1), p(1, 1, 1), p(-1, 1, 1), p(-1, -1, 1), new Vector2(0, 0), new Vector2(0, s.y), new Vector2(s.x, s.y), new Vector2(s.x, 0));
            b.Quad(p(-1, -1, -1), p(-1, 1, -1), p(1, 1, -1), p(1, -1, -1), new Vector2(0, 0), new Vector2(0, s.y), new Vector2(s.x, s.y), new Vector2(s.x, 0));
            b.Quad(p(1, -1, -1), p(1, 1, -1), p(1, 1, 1), p(1, -1, 1), new Vector2(0, 0), new Vector2(0, s.y), new Vector2(s.z, s.y), new Vector2(s.z, 0));
            b.Quad(p(-1, -1, 1), p(-1, 1, 1), p(-1, 1, -1), p(-1, -1, -1), new Vector2(0, 0), new Vector2(0, s.y), new Vector2(s.z, s.y), new Vector2(s.z, 0));
            b.Quad(p(-1, 1, -1), p(-1, 1, 1), p(1, 1, 1), p(1, 1, -1), new Vector2(0, 0), new Vector2(0, s.z), new Vector2(s.x, s.z), new Vector2(s.x, 0));
            b.Quad(p(-1, -1, 1), p(-1, -1, -1), p(1, -1, -1), p(1, -1, 1), new Vector2(0, s.z), new Vector2(0, 0), new Vector2(s.x, 0), new Vector2(s.x, s.z));
        }

        // 상자 여러 개를 한 메시로 (키보드 자판, 블라인드 살 등)
        public static Mesh Boxes(IEnumerable<(Vector3 center, Vector3 size)> boxes, string name)
        {
            var b = new Builder();
            foreach (var (c, s) in boxes) AddBox(b, c, s);
            return b.Build(name);
        }

        // 앞면이 -Z 를 향하는 사각뿔대. CRT 뒤통수, 전화기 몸통.
        public static Mesh Frustum(Vector2 front, Vector2 back, float depth, Vector2 backOffset, string name)
        {
            var b = new Builder();
            float fx = front.x / 2, fy = front.y / 2, bx = back.x / 2, by = back.y / 2;
            var ox = backOffset.x; var oy = backOffset.y;
            Vector3 F(float x, float y) => new Vector3(x * fx, y * fy, 0);
            Vector3 B(float x, float y) => new Vector3(ox + x * bx, oy + y * by, depth);
            // 앞(-Z), 뒤(+Z)
            b.Quad(F(-1, -1), F(-1, 1), F(1, 1), F(1, -1), new Vector2(0, 0), new Vector2(0, front.y), new Vector2(front.x, front.y), new Vector2(front.x, 0));
            b.Quad(B(1, -1), B(1, 1), B(-1, 1), B(-1, -1), new Vector2(0, 0), new Vector2(0, back.y), new Vector2(back.x, back.y), new Vector2(back.x, 0));
            // 위, 아래, 좌, 우
            b.Quad(F(-1, 1), B(-1, 1), B(1, 1), F(1, 1), new Vector2(0, 0), new Vector2(0, depth), new Vector2(front.x, depth), new Vector2(front.x, 0));
            b.Quad(B(-1, -1), F(-1, -1), F(1, -1), B(1, -1), new Vector2(0, depth), new Vector2(0, 0), new Vector2(front.x, 0), new Vector2(front.x, depth));
            b.Quad(B(-1, -1), B(-1, 1), F(-1, 1), F(-1, -1), new Vector2(0, 0), new Vector2(0, front.y), new Vector2(depth, front.y), new Vector2(depth, 0));
            b.Quad(F(1, -1), F(1, 1), B(1, 1), B(1, -1), new Vector2(0, 0), new Vector2(0, front.y), new Vector2(depth, front.y), new Vector2(depth, 0));
            return b.Build(name);
        }

        // 가운데가 -Z 로 볼록한 화면. UV 0~1.
        public static Mesh CurvedScreen(float w, float h, float bulge, int sx, int sy, string name)
        {
            var m = new Mesh { name = name };
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            for (int y = 0; y <= sy; y++)
            for (int x = 0; x <= sx; x++)
            {
                float u = x / (float)sx, v = y / (float)sy;
                float cx = u * 2 - 1, cy = v * 2 - 1;
                float z = -bulge * (1 - cx * cx * 0.85f) * (1 - cy * cy * 0.85f);
                verts.Add(new Vector3((u - 0.5f) * w, (v - 0.5f) * h, z));
                uvs.Add(new Vector2(u, v));
            }
            for (int y = 0; y < sy; y++)
            for (int x = 0; x < sx; x++)
            {
                int i = y * (sx + 1) + x;
                // -Z 쪽(카메라 쪽)에서 볼 때 앞면
                tris.Add(i); tris.Add(i + sx + 1); tris.Add(i + 1);
                tris.Add(i + 1); tris.Add(i + sx + 1); tris.Add(i + sx + 2);
            }
            m.SetVertices(verts);
            m.SetUVs(0, uvs);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            m.RecalculateTangents();
            return m;
        }

        // 세로 원기둥(뚜껑 포함). UV 는 둘레와 높이를 미터로.
        public static Mesh Cylinder(float radius, float height, int seg, string name, float topRadius = -1)
        {
            if (topRadius < 0) topRadius = radius;
            var b = new Builder();
            float circ = Mathf.PI * 2 * radius;
            for (int i = 0; i < seg; i++)
            {
                float a0 = i / (float)seg * Mathf.PI * 2, a1 = (i + 1) / (float)seg * Mathf.PI * 2;
                var d0 = new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0));
                var d1 = new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1));
                var p0 = d0 * radius; var p1 = d1 * radius;
                var q0 = d0 * topRadius + Vector3.up * height; var q1 = d1 * topRadius + Vector3.up * height;
                float u0 = circ * i / seg, u1 = circ * (i + 1) / seg;
                int k = b.v.Count;
                b.v.Add(p0); b.v.Add(q0); b.v.Add(q1); b.v.Add(p1);
                b.n.Add(d0); b.n.Add(d0); b.n.Add(d1); b.n.Add(d1);
                b.uv.Add(new Vector2(u0, 0)); b.uv.Add(new Vector2(u0, height)); b.uv.Add(new Vector2(u1, height)); b.uv.Add(new Vector2(u1, 0));
                b.t.Add(k); b.t.Add(k + 1); b.t.Add(k + 2); b.t.Add(k); b.t.Add(k + 2); b.t.Add(k + 3);
                // 윗뚜껑, 아랫뚜껑
                int c = b.v.Count;
                b.v.Add(Vector3.up * height); b.v.Add(q1); b.v.Add(q0);
                b.n.Add(Vector3.up); b.n.Add(Vector3.up); b.n.Add(Vector3.up);
                b.uv.Add(Vector2.zero); b.uv.Add(new Vector2(q1.x, q1.z)); b.uv.Add(new Vector2(q0.x, q0.z));
                b.t.Add(c); b.t.Add(c + 1); b.t.Add(c + 2);
                c = b.v.Count;
                b.v.Add(Vector3.zero); b.v.Add(p0); b.v.Add(p1);
                b.n.Add(Vector3.down); b.n.Add(Vector3.down); b.n.Add(Vector3.down);
                b.uv.Add(Vector2.zero); b.uv.Add(new Vector2(p0.x, p0.z)); b.uv.Add(new Vector2(p1.x, p1.z));
                b.t.Add(c); b.t.Add(c + 1); b.t.Add(c + 2);
            }
            return b.Build(name);
        }

        // 둥근 모서리 사각형 테두리 점들 (XY 평면, z 고정). 모서리마다 n+1 점.
        public static Vector3[] RoundRect(float w, float h, float r, float cx, float cy, float z, int n = 8)
        {
            r = Mathf.Min(r, Mathf.Min(w, h) * 0.5f - 0.0001f);
            var pts = new Vector3[4 * (n + 1)];
            float hx = w / 2 - r, hy = h / 2 - r;
            var centers = new[] { new Vector2(hx, hy), new Vector2(-hx, hy), new Vector2(-hx, -hy), new Vector2(hx, -hy) };
            int k = 0;
            for (int c = 0; c < 4; c++)
            for (int i = 0; i <= n; i++)
            {
                float a = (c * 90f + i * 90f / n) * Mathf.Deg2Rad;
                pts[k++] = new Vector3(cx + centers[c].x + Mathf.Cos(a) * r, cy + centers[c].y + Mathf.Sin(a) * r, z);
            }
            return pts;
        }

        // 점 개수가 같은 고리들을 차례로 이어 면을 만든다. outward 로 각 면이 바깥을 보도록 감는 방향을 정하고,
        // 같은 무리 안에서는 정점을 공유해서 부드럽게 음영이 진다. cap 이 있으면 마지막 고리를 막는다.
        public static Mesh Loft(IList<Vector3[]> rings, System.Func<Vector3, Vector3> outward, string name, Vector3? cap = null, bool closed = true)
        {
            int m = rings[0].Length, row = closed ? m + 1 : m;
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            float vAcc = 0f;
            for (int j = 0; j < rings.Count; j++)
            {
                if (j > 0) vAcc += Vector3.Distance(rings[j][0], rings[j - 1][0]);
                float uAcc = 0f;
                for (int i = 0; i < row; i++)
                {
                    var p = rings[j][i % m];
                    if (i > 0) uAcc += Vector3.Distance(p, rings[j][i - 1]);
                    verts.Add(p);
                    uvs.Add(new Vector2(uAcc, vAcc));
                }
            }
            for (int j = 0; j < rings.Count - 1; j++)
            for (int i = 0; i < row - 1; i++)
            {
                int a = j * row + i, b = a + 1, c = a + row + 1, d = a + row;
                var nrm = Vector3.Cross(verts[b] - verts[a], verts[c] - verts[a]);
                var mid = (verts[a] + verts[b] + verts[c] + verts[d]) * 0.25f;
                if (Vector3.Dot(nrm, outward(mid)) >= 0f) { tris.Add(a); tris.Add(b); tris.Add(c); tris.Add(a); tris.Add(c); tris.Add(d); }
                else { tris.Add(a); tris.Add(c); tris.Add(b); tris.Add(a); tris.Add(d); tris.Add(c); }
            }
            var mesh = new Mesh { name = name };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            if (cap.HasValue)
            {
                // 뚜껑은 따로 만들어 평평한 음영으로 붙인다
                var last = rings[rings.Count - 1];
                var center = Vector3.zero;
                foreach (var p in last) center += p;
                center /= last.Length;
                var cv = new List<Vector3> { center };
                var cu = new List<Vector2> { new Vector2(center.x, center.y) };
                var ct = new List<int>();
                foreach (var p in last) { cv.Add(p); cu.Add(new Vector2(p.x, p.y)); }
                for (int i = 0; i < m; i++)
                {
                    int a = 1 + i, b = 1 + (i + 1) % m;
                    var nrm = Vector3.Cross(cv[a] - cv[0], cv[b] - cv[0]);
                    if (Vector3.Dot(nrm, cap.Value) >= 0f) { ct.Add(0); ct.Add(a); ct.Add(b); }
                    else { ct.Add(0); ct.Add(b); ct.Add(a); }
                }
                var capMesh = new Mesh { name = name + "_Cap" };
                capMesh.SetVertices(cv);
                capMesh.SetUVs(0, cu);
                capMesh.SetTriangles(ct, 0);
                var cn = new Vector3[cv.Count];
                for (int i = 0; i < cn.Length; i++) cn[i] = cap.Value.normalized;
                capMesh.SetNormals(cn);
                return Combine(new[] { (mesh, Matrix4x4.identity), (capMesh, Matrix4x4.identity) }, name);
            }
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            return mesh;
        }

        // 단면(반지름 r, 높이 y)을 세로축으로 돌려 만든 회전체. 단면을 따라가는 방향의 오른쪽이 바깥면이 된다.
        // 바깥 벽은 아래에서 위로, 안쪽 벽은 위에서 아래로 그리면 된다.
        public static Mesh Lathe(IList<Vector2> profile, int seg, string name)
        {
            int row = seg + 1;
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            float vAcc = 0f;
            for (int j = 0; j < profile.Count; j++)
            {
                if (j > 0) vAcc += Vector2.Distance(profile[j], profile[j - 1]);
                for (int i = 0; i < row; i++)
                {
                    float a = i / (float)seg * Mathf.PI * 2f;
                    verts.Add(new Vector3(Mathf.Cos(a) * profile[j].x, profile[j].y, Mathf.Sin(a) * profile[j].x));
                    uvs.Add(new Vector2(i / (float)seg * Mathf.PI * 2f * 0.04f, vAcc));
                }
            }
            for (int j = 0; j < profile.Count - 1; j++)
            for (int i = 0; i < seg; i++)
            {
                int a = j * row + i, b = a + 1, d = a + row, c = d + 1;
                tris.Add(a); tris.Add(d); tris.Add(b);
                tris.Add(b); tris.Add(d); tris.Add(c);
            }
            var mesh = new Mesh { name = name };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            WeldSeamNormals(mesh, row, profile.Count);
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            return mesh;
        }

        // 회전체의 시작 열과 끝 열은 같은 자리라 법선을 맞춰 줘야 이음매가 안 보인다
        static void WeldSeamNormals(Mesh mesh, int row, int rings)
        {
            var n = mesh.normals;
            for (int j = 0; j < rings; j++)
            {
                int a = j * row, b = a + row - 1;
                var avg = (n[a] + n[b]).normalized;
                n[a] = avg; n[b] = avg;
            }
            mesh.normals = n;
        }

        // 경로를 따라가는 관. 단면은 타원(rn 은 첫 법선 방향, rb 는 그와 수직 방향). 끝은 막지 않는다.
        public static Mesh Tube(IList<Vector3> path, float rn, float rb, int seg, Vector3 firstNormal, string name)
        {
            int row = seg + 1;
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            var nrm = firstNormal.normalized;
            float vAcc = 0f;
            for (int i = 0; i < path.Count; i++)
            {
                var t = (path[Mathf.Min(i + 1, path.Count - 1)] - path[Mathf.Max(i - 1, 0)]).normalized;
                nrm = Vector3.ProjectOnPlane(nrm, t).normalized;
                var bin = Vector3.Cross(t, nrm);
                if (i > 0) vAcc += Vector3.Distance(path[i], path[i - 1]);
                for (int k = 0; k < row; k++)
                {
                    float a = k / (float)seg * Mathf.PI * 2f;
                    verts.Add(path[i] + nrm * (Mathf.Cos(a) * rn) + bin * (Mathf.Sin(a) * rb));
                    uvs.Add(new Vector2(k / (float)seg * 0.05f, vAcc));
                }
            }
            for (int i = 0; i < path.Count - 1; i++)
            for (int k = 0; k < seg; k++)
            {
                int a = i * row + k, b = a + 1, d = a + row, c = d + 1;
                tris.Add(a); tris.Add(b); tris.Add(d);
                tris.Add(b); tris.Add(c); tris.Add(d);
            }
            var mesh = new Mesh { name = name };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            WeldSeamNormals(mesh, row, path.Count);
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            return mesh;
        }

        // 점들을 캣멀롬 곡선으로 부드럽게 잇는다
        public static List<Vector3> Spline(IList<Vector3> pts, int steps)
        {
            var list = new List<Vector3>();
            for (int i = 0; i < pts.Count - 1; i++)
            for (int s = 0; s < steps; s++)
            {
                var p0 = pts[Mathf.Max(0, i - 1)]; var p1 = pts[i]; var p2 = pts[i + 1]; var p3 = pts[Mathf.Min(pts.Count - 1, i + 2)];
                float t = s / (float)steps, t2 = t * t, t3 = t2 * t;
                list.Add(0.5f * (2f * p1 + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3));
            }
            list.Add(pts[pts.Count - 1]);
            return list;
        }

        // 원판 버튼처럼 -Z 를 향한 납작한 원기둥
        public static Mesh Disc(float radius, float depth, int seg, string name)
        {
            var src = Cylinder(radius, depth, seg, name);
            return Combine(new[] { (src, Matrix4x4.Rotate(Quaternion.Euler(-90, 0, 0))) }, name);
        }

        // 메시 여러 개를 변환을 적용해 하나로 합친다.
        public static Mesh Combine(IEnumerable<(Mesh mesh, Matrix4x4 m)> parts, string name)
        {
            var list = new List<CombineInstance>();
            foreach (var (mesh, mat) in parts) list.Add(new CombineInstance { mesh = mesh, transform = mat });
            var r = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            r.CombineMeshes(list.ToArray(), true, true);
            r.RecalculateBounds();
            r.RecalculateTangents();
            return r;
        }

        public static Matrix4x4 TRS(Vector3 p, Vector3 euler, Vector3 s) => Matrix4x4.TRS(p, Quaternion.Euler(euler), s);
        public static Matrix4x4 T(Vector3 p) => Matrix4x4.Translate(p);
    }
}
