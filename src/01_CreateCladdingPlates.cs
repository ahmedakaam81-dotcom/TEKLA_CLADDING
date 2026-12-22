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
