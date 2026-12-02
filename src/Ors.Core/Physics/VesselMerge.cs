using Ors.Core.Numerics;
using Ors.Core.Parts;

namespace Ors.Core.Physics;

/// <summary>
/// Fusiona dos naves acopladas en una sola.
///
/// Las piezas del invitado se llevan al marco local del anfitrion: traslacion por
/// la posicion del puerto y rotacion por el angulo relativo entre las naves. Antes
/// de tocar nada se comprueba que no haya solapamientos, para no dejar la nave en
/// un estado estructuralmente invalido que despues no se puede deshacer.
/// </summary>
public static class VesselMerge
{
    /// <summary>
    /// Intenta fusionar <paramref name="guest"/> dentro de <paramref name="host"/>.
    /// Solo modifica el anfitrion si todas las comprobaciones pasan.
    /// </summary>
    public static bool TryMerge(
        Vessel host,
        RigidBody2D hostBody,
        Vessel guest,
        RigidBody2D guestBody,
        out string reason)
    {
        ArgumentNullException.ThrowIfNull(host);
        ArgumentNullException.ThrowIfNull(guest);

        if (ReferenceEquals(host, guest))
        {
            reason = "una nave no se puede acoplar a si misma";
            return false;
        }

        List<Placement> placements = Place(hostBody, guest, guestBody);

        if (placements.Count == 0)
        {
            reason = "la nave invitada no tiene piezas unidas";
            return false;
        }

        var occupied = host.Parts.Where(p => p.Attached).Select(GridRect.Of).ToList();

        foreach (Placement placement in placements)
        {
            var rect = new GridRect(placement.X, placement.Y, placement.X + placement.Width, placement.Y + placement.Height);

            foreach (GridRect existing in occupied)
            {
                if (rect.Overlaps(existing))
                {
                    reason = "las piezas se solaparian al acoplar";
                    return false;
                }
            }

            occupied.Add(rect);
        }

        foreach (Placement placement in placements)
        {
            PartInstance added = host.AddPart(
                placement.Source.Definition,
                placement.X,
                placement.Y,
                placement.Rotation);

            CombineState(placement.Source, added);
        }

        // Tras el atraque las etapas se recalculan por geometria: dos naves
        // acopladas forman una estructura nueva, no la suma de dos listas.
        host.RecalculateStages();
        host.RecalculateMassProperties();

        reason = string.Empty;
        return true;
    }

    /// <summary>
    /// Vuelca al anfitrion todo el estado por pieza que traia el invitado.
    ///
    /// Es la UNICA lista de campos del acoplamiento: una pieza nueva nace llena
    /// y entera, asi que copiar los tres campos de vuelo dejaba a la nave
    /// fusionada con bateria llena e integridad de fabrica. Cada estado que se
    /// agregue a <see cref="PartInstance"/> tiene que pasar por aca o se vuelve
    /// a perder al acoplar.
    /// </summary>
    private static void CombineState(PartInstance source, PartInstance target)
    {
        // Recursos almacenados: se copian enteros. Hoy el unico recurso es el
        // combustible, pero se recorre el enum para no desincronizarse si se
        // agrega otro.
        foreach (ResourceId resource in Enum.GetValues<ResourceId>())
        {
            target.SetAmount(resource, source.Amount(resource));
        }

        target.EngineOn = source.EngineOn;
        target.GimbalOn = source.GimbalOn;
        target.GimbalAngle = source.GimbalAngle;
        target.ParachuteDeployed = source.ParachuteDeployed;

        // Energia: la carga del invitado se suma a la de la nave con el tope de
        // la pieza como limite. Dos baterias a media carga suman una llena y
        // ninguna queda por encima de su capacidad.
        target.Power = System.Math.Clamp(source.Power, 0.0, target.Definition.PowerStorage);

        // Integridad: se copia tal cual. El atraque no repara; el dano viaja
        // con la pieza del invitado y la del anfitrion no se toca. La copia va
        // sin recorte defensivo porque en el modelo la integridad solo baja
        // por dano y la reparacion se limita al hueco que falta: un valor
        // fuera de 0..1 solo puede venir de una partida corrupta, y taparlo
        // aca esconderia la corrupcion en vez de exponerla.
        target.Integrity = source.Integrity;

        // Temperatura: la mayor. El calor no desaparece por acoplar.
        target.Temperature = System.Math.Max(target.Temperature, source.Temperature);

        // Gas del globo: la reserva se conserva con el tope de la reserva
        // maxima, y el plegado viaja con la pieza: si alguna bolsa estaba
        // plegada, queda plegada.
        target.GasRemaining = System.Math.Clamp(source.GasRemaining, 0.0, BalloonRules.InflationSeconds);
        target.BalloonVented = target.BalloonVented || source.BalloonVented;
    }

    /// <summary>Coloca cada pieza del invitado en el marco del anfitrion.</summary>
    private static List<Placement> Place(RigidBody2D hostBody, Vessel guest, RigidBody2D guestBody)
    {
        var placements = new List<Placement>();

        double relativeAngle = MathUtil.NormalizeAngle(guestBody.Angle - hostBody.Angle);
        int turns = (int)System.Math.Round(relativeAngle / (System.Math.PI / 2.0));

        foreach (var part in guest.Parts)
        {
            if (!part.Attached)
            {
                continue;
            }

            Vec2d world = guestBody.LocalPointToWorld(part.LocalCenter - guestBody.LocalCenterOfMass);
            Vec2d local = (world - hostBody.Position).Rotate(-hostBody.Angle) + hostBody.LocalCenterOfMass;

            int rotation = ((part.Rotation + turns) % 4 + 4) % 4;

            double width = rotation % 2 == 0 ? part.Definition.Width : part.Definition.Height;
            double height = rotation % 2 == 0 ? part.Definition.Height : part.Definition.Width;

            // La celda se calcula desde el centro y se ajusta a la rejilla: dos
            // naves acopladas comparten celdas enteras, y dejar coordenadas
            // fraccionarias haria que la estructura fusionada no fuera valida.
            placements.Add(new Placement(
                part,
                System.Math.Round(local.X - width / 2.0),
                System.Math.Round(local.Y - height / 2.0),
                rotation,
                width,
                height));
        }

        return placements;
    }

    private readonly record struct Placement(
        PartInstance Source,
        double X,
        double Y,
        int Rotation,
        double Width,
        double Height);
}
