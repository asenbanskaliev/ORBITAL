using System.Linq;
using Ors.Core.Parts;
using Ors.Core.Physics;

namespace Ors.Game;

internal readonly record struct PracticeStageOffer(FlightSimulator Flight, VesselStage Current, VesselStage Next);

public partial class Main
{
    private void SeparateStageFromKey()
    {
        if (!LunarPracticeGuide.Enabled || ReadPracticeStage() is not null)
        {
            SeparateCurrentStage();
            return;
        }

        if (CanUsePracticeManual && _sim.Mode == FlightMode.Physics)
        {
            _hud.ShowMessage(LunarPracticeGuide.Text(
                "No hay otra etapa que separar.", "No further stage can be separated."));
        }
    }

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

        // En práctica tanto el botón como la tecla exigen una separación
        // reconocible del editor y nunca sueltan la última etapa.
        if (current.Jettisoned || next.Jettisoned
            || !current.Parts.Any(part => part.Attached && part.Definition.IsDecoupler)
            || !next.Parts.Any(part => part.Attached))
            return null;
        return new PracticeStageOffer(_sim, current, next);
    }
}
