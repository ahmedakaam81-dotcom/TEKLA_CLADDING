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
