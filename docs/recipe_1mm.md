# 1 mm cladding: what actually ran (Tekla 2025, test model)

Every coordinate below belongs to this test beam. Replace them with your own.

Beam PL35*1200, X 0..6000, Y 5400..6600, Z -35..0, full plate on the upper face. Run through `tekla_run_csharp`, each step checked with a separate read.

Settings: T = 1, S = 1.1, face tolerance 0.05 (not 0.5), profile `PL1`, material S235, contour at mid-thickness (`DepthEnum.MIDDLE`).

Order: 5 plates > bend A, B > bend C, D > verify > delete beam last.

## Difference from scripts 03/04
- A and B: `CreateBentPlateByFaces(part, Face, part, Face, Cylindrical)` works as in script 03 (radius 0.6 = 0.6 x T at mid-thickness).
- C and D: do NOT use `CreateBentPlateByParts` at 1 mm. Its default radius came out 0.7, the corner no longer matched, and the whole solid became empty (the call still reported success). Passing radius 0.6 threw GeneralConnectiveGeometryException.
- What works for C and D: `CreateBentPlateByFaces` with explicit corner points, although the solid's end face is merged:

```csharp
IList<Point> tf = new List<Point>{ new Point(1.1,5401.1,0), new Point(1.1,6598.9,0), new Point(1.1,6598.9,-1), new Point(1.1,5401.1,-1) }; // top plate end
IList<Point> wf = new List<Point>{ new Point(0,5401.1,-1.1), new Point(0,6598.9,-1.1), new Point(1,6598.9,-1.1), new Point(1,5401.1,-1.1) }; // wall C upper edge
var bent = Tekla.Structures.Model.Operations.Operation.CreateBentPlateByFaces(top, tf, wall, wf, BentPlate.BendShape.Cylindrical);
model.CommitChanges();
```

## Check after every bend
Read the solid in a separate call. Min/max of zero or 0 faces means the bend broke the plate. Finished plate: 30 faces, 4 bends all R = 0.6, bounds equal to the beam's.
