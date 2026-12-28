# 05 — Roadmap por fases

> Estado: propuesta v0.4 · 2026-12-24
> Sin fechas comprometidas. Cada fase termina con una porción usable y tests unitarios/arch en verde. No hay fase de login.

## 0. Reglas del roadmap

- Vertical slices: cada fase entrega algo que se puede abrir y usar.
- Sin tests de integración: unitarios por capa + architecture tests.
- Sin autenticación, sin Docker, sin nube, sin CSV y sin multdivisa en el MVP.
- PDFs: se procesan en el momento y no se almacenan.
- Código agnóstico de banco: el usuario solo define el nombre de la institución; sin plantillas ni lógica de banco en código.
- Sin datos reales, PDFs, claves ni nombres de bancos en el repo; fixtures sintéticos.
- Cada PR pasa la mini auditoría `pr-security` (archivos/secretos y patrones de puerta trasera); la protección de `main` exige el check.
- Cada decisión discutible deja ADR en `docs/` cuando se implemente.

## F0 — Base local y repositorio público

**Objetivo:** repo público limpio, app arrancable manualmente con HTTPS local y esqueleto de capas.

- Repo GitHub público `nuriia99/local-finance` con licencia MIT.
- `.gitignore` robusto y revisión de historial.
- Workflow `pr-security` + `scripts/check-sensitive.sh` + `scripts/check-backdoors.sh`; check obligatorio en `main`.
- Solución `LocalFinance.sln`, `Directory.Build.props`, `Directory.Packages.props`, `global.json`, `.editorconfig`, `.gitattributes`.
- Proyectos de producción y tests según AGENTS; architecture tests de dependencias.
- `global.json` con .NET 10; warnings como errores.
- Kestrel en loopback con certificado local de confianza.
- `start.cmd` que arranca el servidor y abre el navegador; sin servicio ni autoarranque.
- SQLite y migraciones iniciales; carpeta de datos configurable bajo `%LOCALAPPDATA%\LocalFinance`.
- CI mínima: build + test + format.

**Criterio de salida:** `start.cmd` abre la app con HTTPS local, crea la BD y muestra una página vacía; los tests pasan; el repo no contiene datos ni PDFs; `pr-security` está configurado.

## F1a — Perfiles, ledgers, cuentas, conjunta, categorías y movimientos manuales

**Objetivo:** gestionar la estructura financiera local sin importar PDFs todavía.

- `Profile` + `Ledger`: creación inicial de **Personal** y **Demo**; la arquitectura permite más; conjunta opcional.
- Perfil demo obligatorio, editable y con reset para partir de cero; demo solo y nunca mezclado.
- Borrado de perfil real: elimina todos sus datos; si pertenece a una conjunta, se bloquea hasta resolver la conjunta.
- Selección de perfiles para abrir el dashboard; demo solo o perfiles reales, nunca mezclados.
- Cuentas personales y conjuntas; dos miembros con reparto editable por porcentaje e histórico; por defecto 50/50; cambios con fecha de hoy o futura, nunca pasada; saldo inicial en EUR.
- Instituciones definidas por el usuario (solo etiqueta); la cadencia mensual y el aviso de actualización se activan en F2.
- Categorías por ledger; categoría `Inversión` por defecto. Reglas y métrica de acierto pasan a F3.
- Movimientos manuales de gasto/ingreso, transferencias internas y aportaciones a conjunta como transferencia, no como gasto.
- Dashboard mínimo: saldo personal, parte en conjunta según porcentaje vigente, gastos del mes sin duplicar y resumen de conjuntas.

**Criterio de salida:** se pueden crear perfiles, una conjunta, cambiar el reparto con vigencia futura sin alterar el histórico, crear cuentas y categorías, registrar una aportación y un gasto conjunto, resetear el demo y ver totales correctos.

## F1b — Backup completo de SQLite

- Backup completo de la base SQLite, cifrado, retención 7/4/12, restauración documentada y mensual.
- Salto si `DataVersion` no cambió; estado de última copia fuera de la BD.
- Prueba de restauración manual documentada.

**Criterio de salida:** se crea copia solo si hubo cambios y se restaura correctamente. Sin tests de integración; decisión de backup probada con tests unitarios y smoke manual.

## F2 — Importación PDF agnóstica y estado de actualización

**Objetivo:** importar un PDF de prueba sin que el código sepa de qué banco es.

- Worker PDF separado con comunicación stdin/stdout, límites, sin BD/red y salida JSON genérica validada.
- Subida de PDF y procesamiento en el momento; sin persistencia del PDF.
- Extracción automática sin plantillas: detecta tabla y columnas (fecha, concepto, importe, saldo) por cabeceras/formato.
- Staging, revisión, corrección manual, deduplicación y confirmación atómica.
- Sin OCR: PDFs con texto; si no hay capa de texto, error claro.
- Panel de **última actualización mensual**: fecha global, última por institución, instituciones al día (import completado este mes) y pendientes; aviso «tienes que actualizar los datos».
- Tests unitarios con PDFs sintéticos genéricos de texto.

**Criterio de salida:** un PDF de prueba se procesa automáticamente sin plantilla, se revisa y aparece en la cuenta correcta sin guardar el PDF; la UI muestra qué instituciones están pendientes este mes y el aviso mensual.

## F3a — Dashboard por categoría y recomendaciones de categorías

**Objetivo:** completar el desglose de gastos y proponer categorías útiles.

- Dashboard con gastos por categoría, incluyendo la parte de conjuntas según porcentaje vigente.
- Recomendación local de categorías a partir de conceptos e importes de los últimos movimientos, con movimientos de ejemplo.
- El usuario acepta la sugerencia, se crea la categoría y se asignan los movimientos de ejemplo; nunca automático.
- Aportaciones a inversión como gasto normal con categoría `Inversión`; sin seguimiento de cartera.

**Criterio de salida:** el dashboard muestra gastos por categoría sin doble conteo y la app propone categorías con ejemplos sin crear nada sin confirmación.

## F3b — Recurrentes y reglas de categorización

**Objetivo:** detectar y gestionar gastos recurrentes y reglas.

- Planes recurrentes manuales de gasto, ingreso y transferencia; conciliación con movimientos.
- El gasto recurrente de una conjunta es el gasto real de la conjunta, no la aportación.
- Detección de candidatos recurrentes: (mismo concepto + importe similar) o (concepto similar + mismo importe), 3 ocurrencias, 25–35 días, solo gastos, misma cuenta, excluyendo transferencias y aportaciones; confirmación del usuario, nunca alta automática.
- Reglas de categorización y métrica de acierto.

**Criterio de salida:** se distinguen compromisos recurrentes sin doble conteo y las reglas de categorización tienen métrica.

## F4 — Mejoras de extracción automática y validación de institución

**Objetivo:** mejorar la precisión del motor automático; inversiones quedan fuera del MVP.

- Mejorar detección de tablas, cabeceras y formatos de fecha/importe en PDFs con texto.
- Ajustes de usabilidad del staging y corrección manual.
- Mejora futura opcional: comprobar que la institución/logo del PDF coincide con la institución seleccionada; nunca guardar logos ni datos del PDF.

**Criterio de salida:** nuevos formatos de PDF con texto se procesan con menos correcciones manuales y sin guardar el PDF; tests unitarios con PDFs sintéticos.

## F5 — Cierre de MVP

**Objetivo:** dejarlo usable, exportable y presentable en repo público.

- Exportación y borrado de datos/perfil según decisión.
- Hardening: CSP, antiforgery, cabeceras, validación de entrada, revisión de logs sin PII.
- Límite de 5 GB: aviso y bloqueo controlado, incluyendo backups.
- Revisión de README, licencia MIT, capturas solo con demo.
- Repaso de git y `pr-security` para asegurar que no hay datos, claves, certificados, PDFs ni nombres de bancos.
- Backlog de mejoras fuera de MVP.

**Criterio de salida:** build, tests unitarios y architecture tests en verde; `dotnet format --verify-no-changes`; app usable de principio a fin; repo revisado.

## Implementado tras el MVP

- Seguimiento de inversiones personales: aportado vs valor actual; solo ledgers `Personal`/`Demo` (ver `08-adr-inversiones.md`).
- Aviso orientativo si el nombre de la institución no aparece en el texto del PDF.

## Backlog posterior

- Validación fuerte de institución con logos (el aviso orientativo por nombre en el texto ya está implementado).
- CSV de movimientos.
- Categorización con modelo local y métrica de acierto del modelo.
- Multidivisa con tipos manuales.
- Presupuestos y alertas.
- Mejoras del motor de extracción automática.
- OCR local si aparece algún extracto escaneado.
- Recomendaciones de categorías con modelo local más avanzado.
- Conjuntas con más de dos miembros.
- Acceso remoto por VPN.
- App móvil o PWA.
- Importación de inversiones por CSV.

## Preguntas que bloquean fases

| Fase | Pregunta |
|---|---|
| F0 | CI; certificado local (detalle técnico) |
| F1 | Borrado de perfil en conjunta; categorías por defecto además de `Inversión` |
| F2 | Confirmar que todos los PDFs tendrán capa de texto (sin OCR) |
| F3 | Ninguna: recurrencia, recomendación de categorías y aportaciones a inversión definidas |
| F4 | Validación de institución incluida o solo extracción |
| F5 | Exportación/borrado: resuelto en F5 con JSON completo + CSV de movimientos; borrado de perfil bloqueado si está en conjunta |
