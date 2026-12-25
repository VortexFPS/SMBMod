using System.Numerics;

namespace SMBMod.Server.Vehicles;

/// <summary>
/// phys_tetra.qc: fills the space between points with tetrahedra (Delaunay, by the Bowyer-Watson method), which then keep
/// a vehicle in shape. Works in double precision; the helper points are so far away that floats lose the small shapes.
/// </summary>
internal static class Tetrahedra
{
    private readonly record struct Point(double X, double Y, double Z)
    {
        public static Point operator -(Point a, Point b) => new(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
        public static Point operator +(Point a, Point b) => new(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
        public static Point operator *(Point a, double s) => new(a.X * s, a.Y * s, a.Z * s);
        public static double Dot(Point a, Point b) => a.X * b.X + a.Y * b.Y + a.Z * b.Z;
        public static Point Cross(Point a, Point b) => new(a.Y * b.Z - a.Z * b.Y, a.Z * b.X - a.X * b.Z, a.X * b.Y - a.Y * b.X);
        public double Length => Math.Sqrt(Dot(this, this));
    }

    private sealed record Cell(int A, int B, int C, int D, Point Center, double Radius)
    {
        public bool Has(int i) => A == i || B == i || C == i || D == i;
        public bool Has((int A, int B, int C) face) => Has(face.A) && Has(face.B) && Has(face.C);
        public (int A, int B, int C)[] Faces => [(A, B, C), (A, C, D), (A, D, B), (B, D, C)];
    }

    /// <summary>Six times the volume; negative when the corners go the other way round.</summary>
    public static float Volume6(Vector3 a, Vector3 b, Vector3 c, Vector3 d) => Vector3.Dot(Vector3.Cross(c - a, d - a), b - a);

    public static List<(int A, int B, int C, int D)> Build(IReadOnlyList<Vector3> points)
    {
        List<(int, int, int, int)> found = [];
        if (points.Count < 4) return found;
        List<Point> all = [.. points.Select(p => new Point(p.X, p.Y, p.Z))];
        Vector3 min = points.Aggregate(Vector3.Min), max = points.Aggregate(Vector3.Max);
        Vector3 size = max - min, middle = (max + min) * 0.5f;
        double most = Math.Max(size.X, Math.Max(size.Y, size.Z));
        const double Scale = 50;
        int first = all.Count;
        all.Add(new Point(middle.X - most * Scale, middle.Y - most, middle.Z - most));
        all.Add(new Point(middle.X + most * Scale, middle.Y - most, middle.Z - most));
        all.Add(new Point(middle.X, middle.Y + most * Scale, middle.Z - most));
        all.Add(new Point(middle.X, middle.Y, middle.Z + most * Scale));
        if (Around(all, first, first + 1, first + 2, first + 3) is not { } super) return found;

        List<Cell> cells = [super];
        for (int i = 0; i < first; i++)
        {
            Cell[] bad = [.. cells.Where(c => (all[i] - c.Center).Length < c.Radius - 0.001)];
            List<(int A, int B, int C)> hull = [];
            foreach (Cell cell in bad)
                foreach ((int, int, int) face in cell.Faces)
                    if (!Array.Exists(bad, other => other != cell && other.Has(face))) hull.Add(face);
            cells.RemoveAll(c => Array.IndexOf(bad, c) >= 0);
            foreach ((int a, int b, int c) in hull)
                if (Around(all, i, a, b, c) is { } cell) cells.Add(cell);
        }
        foreach (Cell c in cells)
            if (c.A < first && c.B < first && c.C < first && c.D < first) found.Add((c.A, c.B, c.C, c.D));
        return found;
    }

    /// <summary>A tetrahedron with the sphere through its corners, or null when it is flat.</summary>
    private static Cell? Around(List<Point> all, int a, int b, int c, int d)
    {
        Point ba = all[b] - all[a], ca = all[c] - all[a], da = all[d] - all[a];
        Point bc = Point.Cross(ba, ca), cd = Point.Cross(ca, da), db = Point.Cross(da, ba);
        double volume = Point.Dot(ba, cd);
        if (Math.Abs(volume) < 0.0001) return null;
        Point center = (cd * Point.Dot(ba, ba) + db * Point.Dot(ca, ca) + bc * Point.Dot(da, da)) * (0.5 / volume);
        return new Cell(a, b, c, d, center + all[a], center.Length);
    }
}
