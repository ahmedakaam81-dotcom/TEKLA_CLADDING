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
