// Command line entry point. Tekla Structures must be running with a model open.
using System;

public static class Program
{
    const string Usage =
@"TeklaCladding read
TeklaCladding create     <beamGuid> <faceSide: 1 or -1>
TeklaCladding bend-long  <topGuid> <wallAGuid> <wallBGuid> <widthAxis> <thinAxis> <faceSide>
TeklaCladding bend-short <bentPlateGuid> <wallCGuid> <wallDGuid>
TeklaCladding delete     <beamGuid>";

    public static int Main(string[] a)
    {
        try
        {
            string cmd = a.Length > 0 ? a[0] : "";
            if (cmd == "read" && a.Length == 1) ReadSelection.Run();
            else if (cmd == "create" && a.Length == 3) CreateCladdingPlates.Run(a[1], Side(a[2]));
            else if (cmd == "bend-long" && a.Length == 7) BendLongSidesByFaces.Run(a[1], a[2], a[3], Axis(a[4]), Axis(a[5]), Side(a[6]));
            else if (cmd == "bend-short" && a.Length == 4) BendShortEndsByParts.Run(a[1], a[2], a[3]);
            else if (cmd == "delete" && a.Length == 2) DeleteBeam.Run(a[1]);
            else { Console.WriteLine(Usage); return 1; }
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("ERROR: " + ex.Message);
            return 2;
        }
    }

    static int Side(string s)
    {
        int v = int.Parse(s);
        if (v != 1 && v != -1) throw new Exception("faceSide must be 1 or -1");
        return v;
    }

    static int Axis(string s)
    {
        int v = int.Parse(s);
        if (v < 0 || v > 2) throw new Exception("axis must be 0 (X), 1 (Y) or 2 (Z)");
        return v;
    }
}
