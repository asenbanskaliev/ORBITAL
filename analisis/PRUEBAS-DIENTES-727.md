# Dientes del cuerpo del hub y de la tienda (727)

Las filas X25 y X26 de C23-B ya medían los títulos. Estas escenas leen
también el cuerpo, los avisos y las ayudas de la misma interfaz que usa el
jugador. Las fotos en los autotests conservan las frases existentes en castellano.

## Textos traducidos

- Hub: títulos `hub.title.{career,challenges,upgrades}`; acciones
  `hub.action.{build,resume,settings,back}`; saldo y misiones
  `hub.header.{funds,missions}`; ausencia de carrera `hub.noCareer`
  y `hub.noCareer.body`; avisos `hub.notice.{careerRead,upgradesRead,challengesRead,backup}`.
- Desafíos: activo y filas `hub.challenge.{active,row}`, estados
  `hub.challenge.state.{completed,failed,pending}`; nombres
  `challenge.<id>.name` (`challenge_10km`, `challenge_orbit`, `challenge_return`).
- Mejoras: total, ramas, filas y estado `hub.upgrades.{bought,branch,row,owned,notOwned}`;
  nombres y ayudas `upgrade.<id>.{name,description}` (`upgrade_rcs`,
  `upgrade_thermal`, `upgrade_staging`, `upgrade_docking`, `upgrade_landing`, `upgrade_solar`).
- Tienda: `shop.{title,header,hint,close,noCareer,buyFailed,bought,empty,offer,descriptionUnavailable}`
  y causas `shop.refusal.{unknown,owned,requirement,funds}`.

## Fuera de la tabla

- Identificadores de mejora y requisito, archivos y sufijos `.bak` y `.danado`,
  tecla `F7`, fondos, precios, misiones y contadores: son referencias y valores,
  no frases. Los formatos persistentes no cambian.
- El diagnóstico de la excepción se conserva en castellano para no cambiar el
  aviso histórico. En inglés el hub muestra un aviso localizado con el
  resultado de la carga, sin incrustar mensajes del núcleo o del sistema.
- El texto del catálogo y los rechazos históricos del núcleo se conservan
  para sus otros consumidores. Los avisos del vuelo y la barra del editor
  no forman parte del hub ni del panel de la tienda.

## Tabla de dientes

| bandera | caso | mutación | rojo observado | restitución | veredicto |
|---|---|---|---|---|---|
| `--hub-test` | `HUBTEST aviso` | Quitar `localizeNotice: true` de la llamada del hub a `LoadCareerProgress`. | `HUBTEST aviso idioma=Spanish ok=True`; `HUBTEST aviso idioma=English ok=False`; `HUBTEST FALLIDO`, código 1. | Volver a solicitar avisos localizados desde el hub. | muerde |
| `--editor-test` | `EDITORTEST tienda mensajes` | Usar `upgrade.Name` en vez de `upgrade.Id` si falta la clave de nombre. | `EDITORTEST tienda mensajes espanol=False ingles=False ok=False`; `EDITORTEST FALLIDO: tienda de mejoras: una compra no desconto, no quedo registrada o no dejo respaldo`, código 1. | Volver a mostrar el identificador, no la descripción del catálogo. | muerde |
