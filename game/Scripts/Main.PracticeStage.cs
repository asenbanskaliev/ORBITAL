using System.Linq;
using Ors.Core.Parts;
using Ors.Core.Physics;

namespace Ors.Game;

internal readonly record struct PracticeStageOffer(FlightSimulator Flight, VesselStage Current, VesselStage Next);

public partial class Main
{
    private PracticeStageOffer? ReadPracticeStage()
    {
        if (!CanUsePracticeManual || _sim.Mode != FlightMode.Physics)
            return null;

        var stages = _vessel.Stages;
        int index = _vessel.ActiveStageIndex;
        if (index < 0 || index + 1 >= stages.Count)
            return null;
        var current = stages[index];
        var next = stages[index + 1];

        // La tecla histórica no se restringe. Este botón sólo ofrece una
        // separación reconocible del editor y nunca suelta la última etapa.
        if (current.Jettisoned || next.Jettisoned
            || !current.Parts.Any(part => part.Attached && part.Definition.IsDecoupler)
            || !next.Parts.Any(part => part.Attached))
            return null;
        return new PracticeStageOffer(_sim, current, next);
    }
}
