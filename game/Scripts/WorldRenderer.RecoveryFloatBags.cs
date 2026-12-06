using System.Collections.Generic;
using Godot;
using Ors.Core.Parts;
using Ors.Core.Physics;

namespace Ors.Game;

public partial class WorldRenderer
{
    internal readonly record struct RecoveryBagMark(int PartId, int Index, Vector2 Anchor, Vector2 Center, double Inflation,
        float LowestLocalY, float HalfWidth, float HalfHeight);
    private readonly List<RecoveryBagMark> _recoveryBagMarks = new();
    internal IReadOnlyList<RecoveryBagMark> RecoveryBagMarks => _recoveryBagMarks;
    internal bool UsePriorBagMouthForAudit { get; set; }
    internal bool UseRoundBagsForAudit { get; set; }
    private static readonly int[] RecoveryBagOrder = { 1, 3, 0, 4, 2 };
    private readonly Vector2[] _recoveryBagOutline = new Vector2[25];
    private readonly Vector2[] _recoveryBagSeam = new Vector2[13];

    // Cinco flotadores de autoría propia, dos detrás y tres delante en la
    // proyección 2D. La orientación pertenece a la pieza, nunca al horizonte.
    private void DrawRecoveryFloatBags(FlightSimulator sim, PartInstance part,
        Vector2[] corners, bool active, Color tint)
    {
        if (part.Definition.Id != "capsule_small" || ShortSideOf(corners) < 9
            || sim.Mode != FlightMode.Splashed) return;
        var frame = RecoveryFlightFrame(part.Rotation, corners);
        Vector2 right = Vector2.Right.Rotated(frame.Angle);
        Vector2 nose = Vector2.Up.Rotated(frame.Angle);
        foreach (int i in RecoveryBagOrder)
        {
            double fraction = RecoveryFloatBags.Inflation(sim, part, i);
            if (!(fraction > .001)) continue;
            bool rear = i is 1 or 3;
            float width = frame.Size.X;
            var shape = RecoveryFloatBags.Shape(part, i, fraction,
                RecoveryFloatBags.NeedsWideSupport(sim.Vessel, part));
            float sx = width / (float)part.Definition.Width, sy = frame.Size.Y / (float)part.Definition.Height;
            float rx = (float)shape.RadiusX * sx, ry = (float)shape.RadiusY * sy;
            float slope = (float)shape.Slope;
            bool lowProfile = !UsePriorBagMouthForAudit && !UseRoundBagsForAudit;
            float f = (float)fraction;
            if (lowProfile)
            {
                slope = 0f;
                rx = width * (rear ? .16f : i == 2 ? .29f : .155f) * f;
                ry = frame.Size.Y * (rear ? .047f : .060f) * f;
            }
            Vector2 xAxis = right.Rotated(slope), yAxis = nose.Rotated(slope);
            float oldAnchorX = (float)shape.AnchorX * sx;
            float spread = (float)(shape.X - shape.AnchorX) * sx;
            // Reborde inferior del perfil, por encima de la cara del escudo.
            // Es una salida de dibujo; no mueve puntos ni fuerzas del núcleo.
            float anchorY = UsePriorBagMouthForAudit ? (float)shape.AnchorY * sy : frame.Size.Y * -.42f;
            float anchorX = oldAnchorX * (UsePriorBagMouthForAudit ? 1f : 1.65f);
            if (lowProfile)
            {
                // Cojines del faldón: despliegue bajo, contiguo a la carcasa.
                // El alcance del flotador físico permanece en el núcleo.
                anchorX = width * (i - 2) * .19f;
                spread = width * (i - 2) * .018f * f;
            }
            float rimReach = new Vector2(rx * xAxis.Dot(nose), ry * yAxis.Dot(nose)).Length();
            float balloonY = UsePriorBagMouthForAudit ? (float)shape.Y * sy
                : anchorY + rimReach + width * (lowProfile ? .003f : .022f + .047f * f);
            var anchor = frame.Center + right * anchorX + nose * anchorY;
            var balloon = frame.Center + right * (anchorX + spread) + nose * balloonY;
            var ink = rear ? new Color(.70f, .27f, .055f) : new Color(.98f, .44f, .085f);
            if (!lowProfile) DrawLine(anchor, balloon - yAxis * ry * .68f, new Color(.32f, .24f, .17f) * tint,
                Mathf.Max(1f, width * .026f), true);
            if (!UsePriorBagMouthForAudit && !lowProfile)
            {
                // Boca pequeña en la carcasa, no otro paquete superpuesto.
                float port = Mathf.Max(1f, width * .019f);
                DrawCircle(anchor, port, new Color(.28f, .24f, .20f) * tint);
                DrawCircle(anchor - nose * port * .12f, port * .43f, new Color(.75f, .66f, .49f) * tint);
            }
            float low = float.PositiveInfinity;
            for (int j = 0; j < _recoveryBagOutline.Length; j++)
            {
                float a = Mathf.Tau * j / (_recoveryBagOutline.Length - 1);
                _recoveryBagOutline[j] = balloon + xAxis * (Mathf.Cos(a) * rx)
                    + yAxis * (Mathf.Sin(a) * ry);
                low = Mathf.Min(low, (_recoveryBagOutline[j] - frame.Center).Dot(nose));
            }
            // Dibujar en coordenadas unitarias y escalar después: las bolsas
            // pequeñas al empezar a inflarse no forman polígonos degenerados
            // en coordenadas de pantalla. No se suprime el inflado ni su prueba.
            DrawSetTransform(balloon, xAxis.Angle(), new Vector2(rx, ry));
            DrawCircle(Vector2.Zero, 1f, ink * tint);
            DrawSetTransform(Vector2.Zero);
            DrawPolyline(_recoveryBagOutline, new Color(.36f, .18f, .08f) * tint, Mathf.Max(1f, width * .016f), true);
            for (int j = 0; j < _recoveryBagSeam.Length; j++)
            {
                float a = Mathf.Pi * j / (_recoveryBagSeam.Length - 1);
                _recoveryBagSeam[j] = lowProfile
                    ? balloon + xAxis * (Mathf.Cos(a) * rx * .83f)
                        + yAxis * (Mathf.Sin(a) * ry * .38f)
                    : balloon + yAxis * (Mathf.Cos(a) * ry * .92f)
                        - xAxis * (Mathf.Sin(a) * rx * .34f);
            }
            DrawPolyline(_recoveryBagSeam, new Color(1f, .77f, .37f, .8f) * tint,
                Mathf.Max(1f, width * .018f), true);
            if (active) _recoveryBagMarks.Add(new(part.Id, i, anchor, balloon, fraction, low, rx, ry));
        }
    }
}
