        string? isolatedLane = System.Environment.GetEnvironmentVariable("ORS_EDITOR_JOINTS_ISOLATE");
        if (!string.IsNullOrEmpty(isolatedLane))
        {
            var selected = isolatedLane switch
            {
                "tank" => (tank, 1),
                "separator" => (separator, 2),
                "hawk" => (hawk, 4),
                "seat" => (capsule, 8),
                _ => throw new InvalidOperationException("Eje de aislamiento no reconocido.")
            };
            // El montaje y las capturas del banco original siguen intactos.
            // La comparación adicional usa el mismo ejecutable; A desactiva
            // solo el elemento pedido, dejando todos los demás en B.
            var dimensions = At(Area(selected.Item1).Grow(4f));
            using var isolatedA = await IsolatedPreview(true);
            using var isolatedB = await IsolatedPreview(false);
            int changedInside = Changed(isolatedA, isolatedB, dimensions);
            Need(changedInside > 0, "El interruptor aislado no cambió el área objetivo.");
            foreach (var other in chain.Where(piece => piece != selected.Item1))
            {
                var guardedInterior = At(Area(other).Grow(-4f));
                if (guardedInterior.Size.X <= 0 || guardedInterior.Size.Y <= 0)
                    throw new InvalidOperationException("Sin área de control interior para una pieza vecina.");
                Need(Changed(isolatedA, isolatedB, guardedInterior) == 0,
                    "El interruptor aislado alteró también una pieza que debía quedar fija.");
            }
            GD.Print($"JUNTASAISLADO control id={id} size={native.X}x{native.Y} eje={isolatedLane} pixeles={changedInside} vecinosIguales=True");

            string order = System.Environment.GetEnvironmentVariable("ORS_EDITOR_JOINTS_ISOLATE_REVERSE") == "1"
                ? "BAABABBA" : "ABBABAAB";
            for (int block = 0; block < order.Length; block++)
            {
                bool classic = order[block] == 'A';
                SetIsolated(classic);
                for (int i = 0; i < 20; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                int buildsBefore = _tankVolumeTextureBuilds;
                double[] frames = new double[96];
                for (int i = 0; i < frames.Length; i++)
                {
                    long start = System.Diagnostics.Stopwatch.GetTimestamp();
                    await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                    frames[i] = System.Diagnostics.Stopwatch.GetElapsedTime(start).TotalMilliseconds;
                }
                Need(_tankVolumeTextureBuilds == buildsBefore, "El banco aislado midió reconstrucción de texturas.");
                int mask = (_tankVolumeClassicForAudit ? 1 : 0) | (_separatorClassicForAudit ? 2 : 0)
                    | (_hawkMountedClassicForAudit ? 4 : 0) | (_editorCabinSeatOffForAudit ? 8 : 0);
                Need(mask == (classic ? selected.Item2 : 0), "El bloque no conservó la configuración aislada.");
                double p95 = frames.OrderBy(frame => frame).ElementAt(91);
                string samples = string.Join(",", frames.Select(frame => frame.ToString("F4", System.Globalization.CultureInfo.InvariantCulture)));
                GD.Print(FormattableString.Invariant(
                    $"JUNTASAISLADO bloque id={id} size={native.X}x{native.Y} eje={isolatedLane} bloque={block} modo={order[block]} mask={mask} n={frames.Length} p95={p95:F4} ms={samples}"));
            }
            Need(oldDesign == VesselDesignStore.ToJson(_vessel) && oldMass == _vessel.TotalMass && oldFunds == _career.Funds,
                "El banco aislado alteró el plano, la economía o la masa.");
            SetClassic(true);
            _editorCabinSeatOffForAudit = true;

            void SetIsolated(bool classic)
            {
                _tankVolumeClassicForAudit = classic && selected.Item2 == 1;
                _separatorClassicForAudit = classic && selected.Item2 == 2;
                _hawkMountedClassicForAudit = classic && selected.Item2 == 4;
                _editorCabinSeatOffForAudit = classic && selected.Item2 == 8;
                QueueRedraw();
            }

            async Task<Image> IsolatedPreview(bool classic)
            {
                SetIsolated(classic);
                for (int i = 0; i < 4; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
                var shot = GetViewport().GetTexture().GetImage();
                if (shot.IsEmpty() || shot.GetSize() != native)
                {
                    shot.Dispose();
                    throw new InvalidOperationException("La captura aislada no tiene la resolución solicitada.");
                }
                return shot;
            }
        }

