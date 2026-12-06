import csv
import tempfile
import unittest
from pathlib import Path

from explorar import Resultado, auditar_catalogo, compara, domina, frente, genetica, muestreo


class PruebasExploracion(unittest.TestCase):
    def test_contrapeso_y_empate_no_es_dominancia(self):
        a = Resultado("a", 3, 5, 2)
        b = Resultado("b", 3, 5, 2)
        c = Resultado("c", 1, 5, 3)
        d = Resultado("d", 5, 4, 3)
        self.assertFalse(domina(a, b))
        self.assertFalse(domina(c, a))
        self.assertTrue(domina(a, d))
        self.assertEqual(["c", "a", "b"], [r.id for r in frente([d, a, b, c])])

    def test_muestra_determinista_respeta_cuota_y_presupuesto(self):
        a = muestreo(7, 96, 13)
        self.assertEqual(a, muestreo(7, 96, 13))
        self.assertEqual(a[1], 96)
        self.assertEqual(len({r.id for r in a[0]}), len(a[0]))
        self.assertTrue(all(r.coste <= 13 for r in a[0]))

    def test_presupuesto_imposible_no_inventa_mejor(self):
        oracle, factibles, resultados = compara(0, (7,), 96)
        self.assertEqual((oracle, factibles), ([], 0))
        self.assertIsNone(resultados[0]["mejor_exacto"])
        self.assertIsNone(resultados[0]["brecha_puntos"])

    def test_muestra_exhaustiva_coincide_con_oraculo(self):
        _, _, datos = compara(13, (23,), 625)
        self.assertEqual({r["metodo"] for r in datos}, {"aleatorio", "genetico"})
        for r in datos:
            self.assertEqual(r["evaluados"], 625)
            self.assertEqual(r["firmas_exactas_recuperadas"], r["firmas_frente_exacto"])
            self.assertEqual(r["firmas_solo_en_el_frente_muestreado"], 0)
            self.assertEqual(r["brecha_puntos"], 0)

    def test_genetica_determinista_respeta_cuota_y_presupuesto(self):
        a = genetica(7, 96, 13)
        self.assertEqual(a, genetica(7, 96, 13))
        self.assertEqual(a[1], 96)
        self.assertEqual(len({r.id for r in a[0]}), len(a[0]))
        self.assertTrue(all(r.coste <= 13 for r in a[0]))

    def test_separa_rol_y_huella(self):
        with tempfile.TemporaryDirectory() as temp:
            path = Path(temp, "catalogo.csv")
            with path.open("w", newline="", encoding="utf-8") as file:
                w = csv.writer(file)
                w.writerow(["id", "categoria", "ancho_rejilla", "alto_rejilla",
                            "precio_nominal_creditos", "combustible_t", "masa_seca_t"])
                w.writerows([
                    ("a", "FuelTank", 1, 2, 2, 4, 1),
                    ("b", "FuelTank", 1, 2, 3, 4, 1),
                    ("c", "FuelTank", 2, 1, 3, 4, 1),
                    ("d", "Engine", 1, 2, 3, 4, 1),
                ])
            rows = {r[0]: r[4:] for r in auditar_catalogo(path)}
        self.assertEqual(rows["a"], ("frente", ""))
        self.assertEqual(rows["b"], ("dominado", "a"))
        self.assertEqual(rows["c"], ("sin otra ficha de igual huella", ""))
        self.assertEqual(rows["d"], ("sin objetivo compartido", ""))
