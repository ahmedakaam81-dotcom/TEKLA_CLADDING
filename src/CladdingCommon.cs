// CladdingCommon.cs
// Shared helpers for the 2 mm bent-plate cladding scripts (Tekla Structures 2025 Open API).
// Rewritten from the method notes in docs/. These exact files have not been run on a model yet.
// References: Tekla.Structures.dll, Tekla.Structures.Model.dll
using System;
using System.Collections.Generic;
using System.Linq;
using Tekla.Structures.Geometry3d;
using Tekla.Structures.Model;
using TSolid = Tekla.Structures.Solid;

public static class CladdingCommon
{
    public const double T = 2.0;          // cladding thickness (mm)
    public const double S = T * 1.1;      // shortening = 2.2 mm
    public const double Tol = 0.5;        // coordinate tolerance (mm)
    public const string Material = "S235JR"; // change to your material

    public static double Get(Point p, int axis) { return axis == 0 ? p.X : axis == 1 ? p.Y : p.Z; }

    // Beam bounding box from its solid, plus which axis is thickness (d), width (w), length (l).
    public class Box
    {
        public double[] Min = new double[3], Max = new double[3];
        public int D, W, L;              // axis indices: thinnest, middle, longest
        public double Size(int a) { return Max[a] - Min[a]; }
    }

    public static Box ReadBox(Part beam)
    {
        var solid = beam.GetSolid();
        var b = new Box();
        for (int a = 0; a < 3; a++) { b.Min[a] = Get(solid.MinimumPoint, a); b.Max[a] = Get(solid.MaximumPoint, a); }
        var order = new[] { 0, 1, 2 }.OrderBy(a => b.Size(a)).ToArray();
        b.D = order[0]; b.W = order[1]; b.L = order[2];
        return b;
    }

    // Build a point from per-axis values.
    public static Point P(double[] v) { return new Point(v[0], v[1], v[2]); }

    // Create a flat plate filling the box [lo,hi] whose thin axis is `thin` (thickness = hi-lo on that axis).
    public static ContourPlate CreatePlateFromBox(double[] lo, double[] hi, int thin, string name)
    {
        int a1 = (thin + 1) % 3, a2 = (thin + 2) % 3;
        double mid = (lo[thin] + hi[thin]) / 2.0;
        var plate = new ContourPlate();
        var corners = new[] { new[] { lo[a1], lo[a2] }, new[] { hi[a1], lo[a2] }, new[] { hi[a1], hi[a2] }, new[] { lo[a1], hi[a2] } };
        foreach (var c in corners)
        {
            var v = new double[3]; v[thin] = mid; v[a1] = c[0]; v[a2] = c[1];
            plate.AddContourPoint(new ContourPoint(P(v), null));
        }
        plate.Profile.ProfileString = "PL" + (hi[thin] - lo[thin]).ToString("0.##");
        plate.Material.MaterialString = Material;
        plate.Name = name;
        plate.Position.Depth = Position.DepthEnum.MIDDLE; // contour is at mid-thickness, so no FRONT/BEHIND guessing
        if (!plate.Insert()) throw new Exception("Insert failed: " + name);
        return plate;
    }

    public static List<Point> FaceVertices(TSolid.Face face)
    {
        var pts = new List<Point>();
        var loops = face.GetLoopEnumerator();
        while (loops.MoveNext())
        {
            var loop = loops.Current as TSolid.Loop;
            var verts = loop.GetVertexEnumerator();
            while (verts.MoveNext()) pts.Add(verts.Current as Point);
        }
        return pts;
    }

    public static IEnumerable<TSolid.Face> Faces(Part part)
    {
        var e = part.GetSolid().GetFaceEnumerator();
        while (e.MoveNext()) yield return e.Current as TSolid.Face;
    }

    // Face with exactly 4 vertices, all lying at coordinate `value` on `axis`.
    public static TSolid.Face FindFaceAt(Part part, int axis, double value)
    {
        var hits = Faces(part).Where(f =>
        {
            var v = FaceVertices(f);
            return v.Count == 4 && v.All(p => Math.Abs(Get(p, axis) - value) < Tol);
        }).ToList();
        if (hits.Count != 1) throw new Exception(string.Format("Expected 1 clean face on {0} at axis {1} = {2}, found {3}. Stop.", part.Name, axis, value, hits.Count));
        return hits[0];
    }

    public static Part ByGuid(Model model, string guid)
    {
        var p = model.SelectModelObject(new Tekla.Structures.Identifier(new Guid(guid))) as Part;
        if (p == null) throw new Exception("Part not found: " + guid);
        return p;
    }
}
