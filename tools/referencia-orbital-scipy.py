"""Genera las referencias del banco RailsIndependentReferenceTests.

Requiere SciPy 1.17.0 y NumPy. No importa ni ejecuta código de ORBITAL.
"""
import numpy as np
from scipy.integrate import solve_ivp

MU = 9.8e10

def ecuacion(t, estado):
    posicion = estado[:2]
    return np.r_[estado[2:], -MU * posicion / np.linalg.norm(posicion)**3]

for vx, vy, duracion in [(30, 430, 7000), (20, -530, 11000), (100, 800, 4000)]:
    inicial = [400000., 0., vx, vy]
    soluciones = [
        solve_ivp(ecuacion, (0, duracion), inicial, method="DOP853",
                  rtol=2.3e-14, atol=1e-10, max_step=paso)
        for paso in (10, 5)
    ]
    assert all(s.success for s in soluciones)
    a, b = [s.y[:, -1] for s in soluciones]
    assert np.linalg.norm(a[:2] - b[:2]) < 1e-6
    assert np.linalg.norm(a[2:] - b[2:]) < 1e-9
    print(vx, vy, duracion, *b)
