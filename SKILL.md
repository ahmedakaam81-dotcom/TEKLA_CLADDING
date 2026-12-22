---
name: tekla-bent-plate-cladding
description: Use for Tekla Structures 2025 bent-plate cladding (2 mm plates around a PL beam, shorten 2.2 mm, bend by faces then parts) and its Open API C# code.
---
# Tekla 2025 bent-plate cladding

Before any model change, read the selection first; mutations need `allowMutations=true` in `tekla_run_csharp`. Confirm thickness and which beam face gets the top plate before running. Stop at the first failure and report. Ctrl+Z in Tekla undoes; after undo, re-read GUIDs.

Note: this code was rewritten from method notes and these exact files have not been run on a model. Work on a copy of the model, treat the first run as a test and verify each step.

At 1 mm, bending C/D by parts broke the plate. Use the explicit-corner method in docs/recipe_1mm.md, and delete the beam last.

## Rules
- Thickness t = 2 mm (ask if not given; earlier it was 3 mm). Shortening s = t × 1.1 = 2.2 mm.
- Bend radius: Tekla default. No bottom plate. BendShape: only `Cylindrical` or `Conical` (no `Narrow`).

## Order
1. Top plate, thickness t, inside the beam on the chosen face, shortened s on all 4 edges.
2. Four walls, thickness t, inside the beam: A/B long sides, C/D short ends.
3. Walls shortened s at both ends; wall top edge s below the top face.
4. Verify bounds with a SEPARATE read (`GetSolid().MinimumPoint/MaximumPoint`); reads in the same script can be stale.
5. Delete the original beam.
6. Bend A and B by faces (`CreateBentPlateByFaces`, Cylindrical). Pick faces by POSITION: top-plate face with exactly 4 vertices all at its min (A) / max (B) width coordinate; wall face with 4 vertices on its edge toward the top. Re-read parts by GUID before each bend. If no clean face, stop.
7. Bend C and D by parts (`CreateBentPlateByParts`, Cylindrical). Faces fail here (`InvalidFacePointsException`: face has more than 4 corners), which is why A/B go first.

## Reference example (PL60×1150 beam, X 0–6000, Y 8425–9575, Z -60–0, faceSide +1)
- Top: X 2.2–5997.8, Y 8427.2–9572.8, Z -2–0
- A: X 2.2–5997.8, Y 8425–8427, Z -60 to -2.2; B: same X/Z, Y 9573–9575
- C: X 0–2, Y 8427.2–9572.8, Z -60 to -2.2; D: same, X 5998–6000
Second case done: vertical beam X 14000–14060, Y 11425–12575, Z 0–4500, top plate on X 14000 side (faceSide -1).

## Code (C#, refs Tekla.Structures.dll + Tekla.Structures.Model.dll)
Run in order: 00 read selection → 01 create plates (prints TOP/A/B/C/D GUIDs) → verify with 00 → 02 delete beam → 03 bend A/B (returns bent GUID) → 04 bend C/D. `faceSide` +1 = top on max side of the beam's thin axis, -1 = min side. For 03 pass width axis and thin axis indices (0=X,1=Y,2=Z) as found by `ReadBox`.

### CladdingCommon.cs
```csharp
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
```

### 00_ReadSelection.cs
```csharp
// 00_ReadSelection.cs  (read only, changes nothing)
// Lists the selected parts with GUID, name, profile and solid bounds. Use it to get the beam GUID.
using System;
using Tekla.Structures.Model;
using TSMUI = Tekla.Structures.Model.UI;

public static class ReadSelection
{
    public static void Run()
    {
        var model = new Model();
        if (!model.GetConnectionStatus()) throw new Exception("Tekla is not running / model not open.");
        var e = new TSMUI.ModelObjectSelector().GetSelectedObjects();
        while (e.MoveNext())
        {
            var part = e.Current as Part;
            if (part == null) continue;
            var s = part.GetSolid();
            Console.WriteLine("{0}  name={1}  profile={2}  min={3}  max={4}",
                part.Identifier.GUID, part.Name, part.Profile.ProfileString, s.MinimumPoint, s.MaximumPoint);
        }
    }
}
```

### 01_CreateCladdingPlates.cs
```csharp
// 01_CreateCladdingPlates.cs  (CHANGES THE MODEL)
// Steps 1-5 of the order: top plate + 4 walls, 2 mm, already shortened by 2.2 mm.
//   faceSide = +1 : cladding top goes on the MAX side of the beam's thin axis (e.g. top at Z=0 on the PL60 beam)
//   faceSide = -1 : cladding top goes on the MIN side (e.g. X=14000, the side facing the "face" reference)
// Verify the result with a separate read afterwards (reads in the same script can be stale).
using System;
using System.Linq;
using Tekla.Structures.Model;
using static CladdingCommon;

public static class CreateCladdingPlates
{
    public static string[] Run(string beamGuid, int faceSide)
    {
        var model = new Model();
        model.GetWorkPlaneHandler().SetCurrentTransformationPlane(new TransformationPlane()); // global coords
        var beam = ByGuid(model, beamGuid);
        var b = ReadBox(beam);
        int d = b.D, w = b.W, l = b.L;

        // top face level and inward direction along the thin axis
        double top = faceSide > 0 ? b.Max[d] : b.Min[d];
        double bottom = faceSide > 0 ? b.Min[d] : b.Max[d];
        double inward = -faceSide;


        // TOP: thickness T at the face side, shortened S on all 4 edges
        var lo = new double[3]; var hi = new double[3];
        lo[d] = Math.Min(top, top + inward * T); hi[d] = Math.Max(top, top + inward * T);
        lo[w] = b.Min[w] + S; hi[w] = b.Max[w] - S;
        lo[l] = b.Min[l] + S; hi[l] = b.Max[l] - S;
        var topPlate = CreatePlateFromBox(lo, hi, d, "CLAD_TOP");

        // Walls stop S below the top face, run to the bottom face
        double wallTopEdge = top + inward * S;
        double dLo = Math.Min(wallTopEdge, bottom), dHi = Math.Max(wallTopEdge, bottom);

        // A / B : long sides (at min / max of width axis), shortened S at both ends along length
        var aLo = new double[3]; var aHi = new double[3];
        aLo[d] = dLo; aHi[d] = dHi; aLo[l] = b.Min[l] + S; aHi[l] = b.Max[l] - S;
        aLo[w] = b.Min[w]; aHi[w] = b.Min[w] + T;
        var wallA = CreatePlateFromBox(aLo, aHi, w, "CLAD_A");
        var bLo = (double[])aLo.Clone(); var bHi = (double[])aHi.Clone();
        bLo[w] = b.Max[w] - T; bHi[w] = b.Max[w];
        var wallB = CreatePlateFromBox(bLo, bHi, w, "CLAD_B");

        // C / D : short ends (at min / max of length axis), shortened S at both sides along width
        var cLo = new double[3]; var cHi = new double[3];
        cLo[d] = dLo; cHi[d] = dHi; cLo[w] = b.Min[w] + S; cHi[w] = b.Max[w] - S;
        cLo[l] = b.Min[l]; cHi[l] = b.Min[l] + T;
        var wallC = CreatePlateFromBox(cLo, cHi, l, "CLAD_C");
        var dLo2 = (double[])cLo.Clone(); var dHi2 = (double[])cHi.Clone();
        dLo2[l] = b.Max[l] - T; dHi2[l] = b.Max[l];
        var wallD = CreatePlateFromBox(dLo2, dHi2, l, "CLAD_D");

        model.CommitChanges();
        Console.WriteLine("widthAxis={0} thinAxis={1} (0=X, 1=Y, 2=Z; needed by bend-long)", w, d);
        var guids = new[] { topPlate, wallA, wallB, wallC, wallD }
            .Select(p => p.Identifier.GUID.ToString()).ToArray();
        Console.WriteLine("TOP={0}\nA={1}\nB={2}\nC={3}\nD={4}", guids);
        return guids;
    }
}
```

### 02_DeleteBeam.cs
```csharp
// 02_DeleteBeam.cs  (CHANGES THE MODEL)
// Step 6: delete the original beam after the cladding plates exist.
using System;
using Tekla.Structures.Model;

public static class DeleteBeam
{
    public static void Run(string beamGuid)
    {
        var model = new Model();
        var beam = CladdingCommon.ByGuid(model, beamGuid);
        if (!beam.Delete()) throw new Exception("Delete failed");
        model.CommitChanges();
        Console.WriteLine("Beam deleted: " + beamGuid);
    }
}
```

### 03_BendLongSidesByFaces.cs
```csharp
// 03_BendLongSidesByFaces.cs  (CHANGES THE MODEL)
// Step 7: bend A and B to the top plate by faces (Cylindrical). Do this BEFORE C and D.
// Faces are chosen by POSITION: top-plate edge face with 4 vertices at its min/max width coordinate,
// wall face with 4 vertices on the wall's top edge (the side toward the top plate).
// Parts are re-read by GUID before each bend. Stops on the first face that is not clean.
using System;
using Tekla.Structures.Model;
using Tekla.Structures.Model.Operations;
using static CladdingCommon;

public static class BendLongSidesByFaces
{
    // wAxis = width axis index, dAxis = thin axis index, faceSide as in script 01
    public static string Run(string topGuid, string wallAGuid, string wallBGuid, int wAxis, int dAxis, int faceSide)
    {
        var model = new Model();
        string current = topGuid;
        foreach (var pair in new[] { new { Wall = wallAGuid, UseMin = true }, new { Wall = wallBGuid, UseMin = false } })
        {
            var top = ByGuid(model, current);           // re-read: after the first bend the top is a bent plate
            var wall = ByGuid(model, pair.Wall);
            var ts = top.GetSolid(); var wsol = wall.GetSolid();
            double edge = pair.UseMin ? Get(ts.MinimumPoint, wAxis) : Get(ts.MaximumPoint, wAxis);
            var topFace = FindFaceAt(top, wAxis, edge);
            double wallEdge = faceSide > 0 ? Get(wsol.MaximumPoint, dAxis) : Get(wsol.MinimumPoint, dAxis);
            var wallFace = FindFaceAt(wall, dAxis, wallEdge);

            var bent = Operation.CreateBentPlateByFaces(top, topFace, wall, wallFace, BentPlate.BendShape.Cylindrical);
            if (bent == null) throw new Exception("Bend by faces failed for wall " + pair.Wall);
            model.CommitChanges();
            current = bent.Identifier.GUID.ToString();
            Console.WriteLine("Bent wall {0} -> bent plate {1}", pair.Wall, current);
        }
        return current; // GUID of the bent plate to use in script 04
    }
}
```

### 04_BendShortEndsByParts.cs
```csharp
// 04_BendShortEndsByParts.cs  (CHANGES THE MODEL)
// Step 8: bend C and D to the (already bent) top plate by parts, Cylindrical.
// By faces fails here because the top plate's end faces now have more than 4 corners
// (InvalidFacePointsException), so parts are used.
using System;
using Tekla.Structures.Model;
using Tekla.Structures.Model.Operations;
using static CladdingCommon;

public static class BendShortEndsByParts
{
    public static string Run(string bentTopGuid, string wallCGuid, string wallDGuid)
    {
        var model = new Model();
        string current = bentTopGuid;
        foreach (var wallGuid in new[] { wallCGuid, wallDGuid })
        {
            var top = ByGuid(model, current);
            var wall = ByGuid(model, wallGuid);
            var bent = Operation.CreateBentPlateByParts(top, wall, BentPlate.BendShape.Cylindrical);
            if (bent == null) throw new Exception("Bend by parts failed for wall " + wallGuid);
            model.CommitChanges();
            current = bent.Identifier.GUID.ToString();
            Console.WriteLine("Bent wall {0} -> bent plate {1}", wallGuid, current);
        }
        return current;
    }
}
```

