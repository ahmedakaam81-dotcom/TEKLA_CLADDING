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
