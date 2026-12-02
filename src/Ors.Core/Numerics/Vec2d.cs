namespace Ors.Core.Numerics;

/// <summary>
/// Vector bidimensional de doble precision. Es la base de todo el sistema de
/// coordenadas del simulador: las distancias orbitales (hasta cientos de miles
/// de kilometros) no caben en float sin perder precision, por eso todo el
/// nucleo usa double.
/// </summary>
public readonly struct Vec2d : IEquatable<Vec2d>
{
    public readonly double X;
    public readonly double Y;

    public Vec2d(double x, double y)
    {
        X = x;
        Y = y;
    }

    public static readonly Vec2d Zero = new(0, 0);
    public static readonly Vec2d Up = new(0, 1);
    public static readonly Vec2d Right = new(1, 0);

    public static Vec2d operator +(Vec2d a, Vec2d b) => new(a.X + b.X, a.Y + b.Y);
    public static Vec2d operator -(Vec2d a, Vec2d b) => new(a.X - b.X, a.Y - b.Y);
    public static Vec2d operator -(Vec2d a) => new(-a.X, -a.Y);
    public static Vec2d operator *(Vec2d a, double s) => new(a.X * s, a.Y * s);
    public static Vec2d operator *(double s, Vec2d a) => new(a.X * s, a.Y * s);
    public static Vec2d operator /(Vec2d a, double s) => new(a.X / s, a.Y / s);

    public static bool operator ==(Vec2d a, Vec2d b) => a.X == b.X && a.Y == b.Y;
    public static bool operator !=(Vec2d a, Vec2d b) => !(a == b);

    /// <summary>Producto escalar.</summary>
    public static double Dot(Vec2d a, Vec2d b) => a.X * b.X + a.Y * b.Y;

    /// <summary>Producto vectorial bidimensional (componente Z del producto cruz).</summary>
    public static double Cross(Vec2d a, Vec2d b) => a.X * b.Y - a.Y * b.X;

    /// <summary>Longitud al cuadrado. Evita la raiz cuando solo se compara magnitud.</summary>
    public double SqrMagnitude => X * X + Y * Y;

    /// <summary>Longitud del vector.</summary>
    public double Magnitude => System.Math.Sqrt(X * X + Y * Y);

    /// <summary>Vector unitario en la misma direccion. Devuelve cero si la magnitud es nula.</summary>
    public Vec2d Normalized
    {
        get
        {
            double m = Magnitude;
            return m > 1e-300 ? new Vec2d(X / m, Y / m) : Zero;
        }
    }

    /// <summary>Angulo respecto al eje X en radianes, en el rango (-pi, pi].</summary>
    public double AngleRadians => System.Math.Atan2(Y, X);

    /// <summary>Rota el vector el angulo indicado (radianes, antihorario).</summary>
    public Vec2d Rotate(double radians)
    {
        double c = System.Math.Cos(radians);
        double s = System.Math.Sin(radians);
        return new Vec2d(X * c - Y * s, X * s + Y * c);
    }

    /// <summary>Vector perpendicular (giro de +90 grados).</summary>
    public Vec2d Perpendicular => new(-Y, X);

    public static Vec2d FromAngle(double radians, double magnitude = 1.0)
        => new(System.Math.Cos(radians) * magnitude, System.Math.Sin(radians) * magnitude);

    /// <summary>Rango en el que dos vectores se consideran iguales en las pruebas.</summary>
    /// <remarks>Se queda: su llamador previsto son las pruebas; el juego compara exacto o con tolerancia explicita.</remarks>
    public bool IsApproximately(Vec2d other, double tolerance = 1e-9)
        => System.Math.Abs(X - other.X) <= tolerance && System.Math.Abs(Y - other.Y) <= tolerance;

    public bool Equals(Vec2d other) => X.Equals(other.X) && Y.Equals(other.Y);

    public override bool Equals(object? obj) => obj is Vec2d v && Equals(v);

    public override int GetHashCode() => HashCode.Combine(X, Y);

    public override string ToString() => $"({X:0.###}, {Y:0.###})";
}
