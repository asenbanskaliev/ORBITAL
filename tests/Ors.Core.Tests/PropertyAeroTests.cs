using Ors.Core.Numerics;
using Ors.Core.Physics;
using Ors.Core.World;
using Xunit;

namespace Ors.Core.Tests;

/// <summary>
/// Familia «aire» de C14 (item 582): forma cuadratica del arrastre y velocidad
/// terminal analitica (P-12, R14), y el marco del aire (P-03).
///
/// Los dos oraculos son algebra, no lecturas del codigo:
/// <list type="bullet">
/// <item>si la fuerza es cuadratica en la rapidez, duplicar la velocidad
/// cuadruplica la fuerza, y el cociente 4 no necesita ningun coeficiente;</item>
/// <item>la velocidad terminal es la que iguala el peso: |F| = m g. Esa igualdad
/// se comprueba sobre el resultado de <see cref="DragModel.Compute"/>, con el
/// area total calculada en la prueba a partir de la curva del paracaidas del
/// la referencia (250 en apertura total, constante 1,5 y area de referencia 6 m^2, o
/// sea un factor 250/1,5/6 = 27,777...).</item>
/// </list>
/// </summary>
public class PropertyAeroTests
{
    /// <summary>Semilla literal del generador de la forma cuadratica.</summary>
    private const int ShapeSeed = 20261207;

    /// <summary>Semilla literal del generador de la velocidad terminal.</summary>
    private const int TerminalSeed = 20261208;

    /// <summary>Muestras por propiedad.</summary>
    private const int Samples = 100;

    /// <summary>
    /// Constante del modelo de arrastre, de la especificacion de la referencia
    /// (`F = 1.5 A v^2 rho`, fila 6 de analisis/AERO-TERMICA.md). Es un
    /// literal de la prueba: no se lee de <c>DragModel.DragConstant</c>, porque
    /// una mutacion de la constante moveria tambien el valor esperado.
    /// </summary>
    private const double DragConstant = 1.5;

    /// <summary>
    /// Curva del paracaidas en apertura total de la referencia, por campana: 250
    /// (analisis/AERO-TERMICA.md, fila 6). Junto con el area de referencia
    /// de una campana (6 m^2) da el factor entre area de catalogo y area
    /// equivalente bajo la forma cuadratica.
    /// </summary>
    private const double ParachuteCurveFullOpen = 250.0;

    /// <summary>Area de catalogo de una campana: 6 m^2 (`parachute_2x1`).</summary>
    private const double ReferenceParachuteArea = 6.0;

    /// <summary>
    /// Tolerancia de las igualdades algebraicas del arrastre. Los dos lados son
    /// productos y cocientes de las mismas magnitudes: el error es de redondeo,
    /// ~1e-15 relativo, y la cota deja tres ordenes de margen.
    /// </summary>
    private const double AlgebraicTolerance = 1e-12;

    /// <summary>
    /// P-12: la fuerza de arrastre es cuadratica en la rapidez, opuesta a la
    /// velocidad, nula sin velocidad o sin aire, y escala con el area.
    ///
    /// El cociente F(2v)/F(v) = 4 es el oraculo que el inventario reclama: una
    /// mutacion del exponente a 1,9 deja 3,73 y cae.
    /// </summary>
    [Fact]
    public void Arrastre_EsCuadraticoYOpuestoALaVelocidad()
    {
        var rng = new Random(ShapeSeed);
        double worstRatio = double.PositiveInfinity;

        for (int i = 0; i < Samples; i++)
        {
            double speed = 1.0 + 299.0 * rng.NextDouble();
            double density = 1e-4 + 1.1 * rng.NextDouble();
            double area = 0.5 + 9.5 * rng.NextDouble();
            Vec2d direction = Vec2d.FromAngle(rng.NextDouble() * System.Math.Tau);

            Vec2d velocity = direction * speed;
            string where = $"muestra {i} v={speed:E6} m/s rho={density:E6} A={area:E6} m^2";

            Vec2d force = DragModel.Compute(velocity, density, area).Force;
            Vec2d doubled = DragModel.Compute(velocity * 2.0, density, area).Force;

            Assert.True(force.Magnitude > 0.0, $"fuerza nula en la {where}");

            // Cuadratica: al duplicar la velocidad la fuerza se cuadruplica.
            double ratio = doubled.Magnitude / force.Magnitude;
            worstRatio = System.Math.Min(worstRatio, ratio);
            Assert.True(
                System.Math.Abs(ratio - 4.0) <= AlgebraicTolerance * 4.0,
                $"el cociente F(2v)/F(v) vale {ratio:0.############} y la forma cuadratica pide 4 en la {where}");

            // Opuesta a la velocidad: sin componente lateral y con el producto
            // escalar negativo.
            Assert.True(
                System.Math.Abs(Vec2d.Cross(force, velocity)) <= AlgebraicTolerance * force.Magnitude * speed,
                $"la fuerza no es opuesta a la velocidad en la {where}");
            Assert.True(
                System.Math.Abs(Vec2d.Dot(force, velocity) + force.Magnitude * speed) <= AlgebraicTolerance * force.Magnitude * speed,
                $"la fuerza no frena en la {where}");

            // Lineal en el area: duplicar el area duplica la fuerza.
            Vec2d wider = DragModel.Compute(velocity, density, area * 2.0).Force;
            Assert.True(
                System.Math.Abs(wider.Magnitude / force.Magnitude - 2.0) <= AlgebraicTolerance * 2.0,
                $"el arrastre no es lineal en el area en la {where}");
        }

        Assert.True(worstRatio >= 4.0 * (1.0 - AlgebraicTolerance), $"el cociente minimo medido fue {worstRatio:0.############}");

        // Los dos nulos de la regla: sin velocidad y sin aire.
        Vec2d atRest = DragModel.Compute(Vec2d.Zero, 1.2, 4.0).Force;
        Assert.Equal(0.0, atRest.Magnitude);

        Vec2d noAir = DragModel.Compute(new Vec2d(200.0, 0.0), 0.0, 4.0).Force;
        Assert.Equal(0.0, noAir.Magnitude);

        // Escala absoluta declarada: F = 1.5 A v^2 rho.
        var sample = new Vec2d(120.0, -40.0);
        double expectedMagnitude = DragConstant * 3.0 * sample.SqrMagnitude * 0.8;
        double measuredMagnitude = DragModel.Compute(sample, 0.8, 3.0).Force.Magnitude;
        Assert.True(
            System.Math.Abs(measuredMagnitude - expectedMagnitude) <= AlgebraicTolerance * expectedMagnitude,
            $"la fuerza vale {measuredMagnitude:E6} kN y 1,5 A v^2 rho pide {expectedMagnitude:E6} kN");
    }

    /// <summary>
    /// P-12: la velocidad terminal es la que equilibra el peso, y el area total
    /// que usa el modelo es la del casco mas la del paracaidas multiplicada por
    /// el factor de la curva de la referencia.
    ///
    /// La igualdad |F(vt)| = m g se comprueba sobre la fuerza que devuelve el
    /// modelo, no sobre su formula: si el modelo cambia, la terminal anunciada
    /// deja de equilibrar y la prueba cae.
    /// </summary>
    [Fact]
    public void Arrastre_LaVelocidadTerminalEquilibraElPeso()
    {
        var rng = new Random(TerminalSeed);
        double parachuteFactor = ParachuteCurveFullOpen / DragConstant / ReferenceParachuteArea;

        for (int i = 0; i < Samples; i++)
        {
            double mass = 0.5 + 60.0 * rng.NextDouble();
            double gravity = 0.5 + 20.0 * rng.NextDouble();
            double density = 1e-4 + 1.1 * rng.NextDouble();
            double area = 0.5 + 9.5 * rng.NextDouble();
            double parachuteArea = rng.Next(2) == 0 ? 0.0 : 3.0 * rng.Next(1, 4);
            double multiplier = 0.5 + 1.5 * rng.NextDouble();

            string where =
                $"muestra {i} m={mass:E6} t g={gravity:E6} m/s^2 rho={density:E6} " +
                $"A={area:E6} m^2 paracaidas={parachuteArea:E6} m^2 factor={multiplier:E6}";

            double announced = DragModel.TerminalVelocity(mass, gravity, density, area, parachuteArea, multiplier);

            // Area total segun la curva de la referencia, calculada aca.
            double totalArea = area + parachuteArea * multiplier * parachuteFactor;
            double expected = System.Math.Sqrt(mass * gravity / (DragConstant * totalArea * density));

            Assert.True(
                System.Math.Abs(announced - expected) <= AlgebraicTolerance * expected,
                $"la terminal anunciada es {announced:0.##########} m/s y el equilibrio pide {expected:0.##########} en la {where}");

            // Y el equilibrio, medido sobre la fuerza del modelo en el marco
            // del aire (caida vertical, sin co-rotacion).
            Vec2d falling = new(0.0, -announced);
            double drag = DragModel.Compute(falling, density, area, parachuteArea, multiplier).Force.Magnitude;
            double weight = mass * gravity;

            Assert.True(
                System.Math.Abs(drag - weight) <= AlgebraicTolerance * weight,
                $"a la terminal la fuerza vale {drag:E6} kN y el peso {weight:E6} kN en la {where}");
        }

        // Caso de referencia de la referencia: 4 t con una campana de 6 m^2 a la
        // densidad de la superficie terrestre desciende a 5,6 m/s.
        double reference = DragModel.TerminalVelocity(4.0, 9.8, 0.005, 0.0, 6.0, 1.0);
        double handComputed = System.Math.Sqrt(4.0 * 9.8 / (ParachuteCurveFullOpen * 0.005));
        Assert.True(
            System.Math.Abs(reference - handComputed) <= AlgebraicTolerance * handComputed,
            $"la referencia de 4 t y 6 m^2 da {reference:0.############} m/s y la cuenta a mano {handComputed:0.############}");
    }

    /// <summary>
    /// P-03: el arrastre se mide en el marco del aire. Una nave que acompaña el
    /// suelo de un cuerpo que gira tiene velocidad relativa nula y no siente
    /// fuerza; con una diferencia <c>d</c> sobre la velocidad del suelo siente la
    /// misma fuerza que la diferencia <c>d</c> sobre un cuerpo quieto. Es una
    /// invariancia de traslacion del marco, no una comparacion contra la formula.
    /// </summary>
    [Fact]
    public void Arrastre_SeMideEnElMarcoDelAireYNoEnElInercial()
    {
        SolarSystem system = DefaultSolarSystem.Create();
        CelestialBody earth = system.Require("Earth");
        Assert.NotEqual(0.0, earth.RotationPeriod);

        // Mismo cuerpo sin rotacion y con la misma atmosfera: el patron contra el
        // que se compara el marco.
        var still = new CelestialBody("Quieto", earth.Radius, earth.SurfaceGravity)
        {
            Atmosphere = earth.Atmosphere,
        };

        var rng = new Random(ShapeSeed + 1);

        for (int i = 0; i < Samples; i++)
        {
            Vec2d position = Vec2d.FromAngle(rng.NextDouble() * System.Math.Tau, earth.Radius * (1.0 + rng.NextDouble()));
            double density = earth.AtmosphericDensity(1_000.0 + 20_000.0 * rng.NextDouble());
            double area = 0.5 + 9.5 * rng.NextDouble();

            // Acompañando al suelo: velocidad relativa exactamente cero.
            Vec2d groundVelocity = CoRotation.VelocityAt(earth, position);
            Vec2d relative = CoRotation.AirRelativeVelocity(earth, position, groundVelocity);
            Assert.Equal(0.0, relative.Magnitude);

            Vec2d resting = DragModel.Compute(relative, density, area).Force;
            Assert.Equal(0.0, resting.Magnitude);

            // Con una diferencia d sobre el suelo, la fuerza es la de d sobre un
            // cuerpo quieto y no la de la velocidad inercial.
            var difference = new Vec2d(3.0 + 297.0 * rng.NextDouble(), -2.0 * rng.NextDouble());
            Vec2d flying = groundVelocity + difference;
            Vec2d relativeFlying = CoRotation.AirRelativeVelocity(earth, position, flying);

            Vec2d onEarth = DragModel.Compute(relativeFlying, density, area).Force;
            Vec2d onStill = DragModel.Compute(difference, density, area).Force;

            string where = $"muestra {i} r={position.Magnitude:E6} m rho={density:E6}";

            Assert.True(
                (onEarth - onStill).Magnitude <= AlgebraicTolerance * onStill.Magnitude,
                $"la fuerza en el marco del aire difiere de la del cuerpo quieto en la {where}");

            // Y no es la del marco inercial: si lo fuera, la nave quieta sobre el
            // suelo sentiria los 46 m/s del ecuador.
            Vec2d inertial = DragModel.Compute(groundVelocity + difference, density, area).Force;
            Assert.True(
                (inertial - onStill).Magnitude > 0.0,
                $"la velocidad del suelo no cambia nada en la {where}: la prueba no distingue los marcos");
        }
    }
}
