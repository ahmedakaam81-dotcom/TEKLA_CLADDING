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
