# 05 — Roadmap por fases

> Estado: propuesta v0.3 · 2026-12-24
> Sin fechas comprometidas. Cada fase termina con una porción usable y tests unitarios/arch en verde. No hay fase de login.

## 0. Reglas del roadmap

- Vertical slices: cada fase entrega algo que se puede abrir y usar.
- Sin tests de integración: unitarios por capa + architecture tests.
- Sin autenticación, sin Docker, sin nube, sin CSV y sin multdivisa en el MVP.
- PDFs: se procesan en el momento y no se almacenan.
- Código agnóstico de banco: instituciones y plantillas son datos del usuario.
- Sin datos reales, PDFs, claves ni nombres de bancos en el repo; fixtures sintéticos.
- Cada PR pasa `pr-security` (archivos/secretos y puertas traseras); la protección de `main` exige el check.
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

## F1 — Perfiles, ledgers, cuentas, conjunta y backup

**Objetivo:** gestionar perfiles, ledgers y cuentas sin importar PDFs todavía.

- `Profile` + `Ledger`: personal, demo y conjunta; **perfiles y ledgers ilimitados**.
- Perfil demo obligatorio y editable; demo solo y nunca mezclado.
- Selector multi-ledger: abrir cualquier conjunto de ledgers reales.
- Cuentas personales y conjuntas; dos miembros con reparto editable por porcentaje e histórico; por defecto 50/50; saldo inicial en EUR.
- Instituciones definidas por el usuario, con cadencia de actualización.
- Categorías y reglas básicas por ledger.
- Movimientos manuales, transferencias internas y aportaciones a conjunta como transferencia, no como gasto.
- Dashboard mínimo: saldo personal, saldo de conjunta, parte según porcentaje vigente y gastos sin duplicar.
- Backup completo de SQLite cifrado, retención 7/4/12, restauración documentada y salto si `DataVersion` no cambió.

**Criterio de salida:** se pueden crear varios perfiles/ledgers y una conjunta, cambiar el reparto (por ejemplo 50/50 a 40/60) sin alterar el histórico, registrar una aportación y un gasto conjunto, ver totales según el porcentaje vigente, y restaurar un backup completo. Un backup sin cambios no crea copia.

## F2 — Importación PDF agnóstica y estado de actualización

**Objetivo:** importar un PDF de prueba sin que el código sepa de qué banco es.

- Worker PDF separado con comunicación stdin/stdout, límites, sin BD/red y salida JSON genérica validada.
- Subida de PDF y procesamiento en el momento; sin persistencia del PDF.
- Extracción genérica de texto/bloques/tablas y plantilla de extracción del usuario en SQLite.
- UI mínima para crear institución, mapear campos y guardar plantilla.
- Staging, revisión, corrección manual, deduplicación y confirmación atómica.
- OCR local solo si el PDF no trae texto.
- Panel de **última actualización**: fecha global, última por institución, instituciones al día y pendientes según cadencia.
- Tests unitarios con PDFs sintéticos genéricos.

**Criterio de salida:** un PDF de prueba se procesa, se mapea con una plantilla, se revisa y aparece en la cuenta correcta sin guardar el PDF; la UI muestra qué instituciones están actualizadas y cuáles no.

## F3 — Dashboard completo y recurrentes

**Objetivo:** que el dashboard responda a las preguntas de gasto y recurrencia.

- Dashboard por ledger y combinado de ledgers reales.
- Gastos por categoría; gastos de conjunta repartidos según el porcentaje vigente de cada miembro seleccionado.
- Tarjeta de saldo de conjunta y parte de cada miembro.
- Planes recurrentes manuales de gasto, ingreso y transferencia; conciliación con movimientos.
- El gasto recurrente de una conjunta es el gasto real de la conjunta, no la aportación.
- Detección de candidatos recurrentes con confirmación; nunca alta automática.
- Métrica de acierto de reglas de categorización.

**Criterio de salida:** se distinguen gastos personales, gastos de conjunta según porcentaje vigente, aportaciones y compromisos recurrentes sin doble conteo.

## F4 — Inversiones y mejoras de plantillas

**Objetivo:** completar el núcleo de patrimonio y mejorar la importación genérica.

- Inversiones personales en EUR: aportado vs valor actual con fecha de valoración.
- Actualización manual mensual o bajo demanda; sin APIs externas.
- Plantillas de extracción más editables y reutilizables.
- Ajustes de dashboard: patrimonio personal con cuentas + inversiones + parte de conjunta.
- Prueba de restauración de backup documentada.

**Criterio de salida:** dashboard de inversiones y plantillas funcionando con tests unitarios.

## F5 — Cierre de MVP

**Objetivo:** dejarlo usable, exportable y presentable en repo público.

- Exportación y borrado de datos/perfil según decisión.
- Hardening: CSP, antiforgery, cabeceras, validación de entrada, revisión de logs sin PII.
- Límite de 5 GB: aviso y bloqueo controlado, incluyendo backups.
- Revisión de README, licencia MIT, capturas solo con demo.
- Repaso de git y `pr-security` para asegurar que no hay datos, claves, certificados, PDFs ni nombres de bancos.
- Backlog de mejoras fuera de MVP.

**Criterio de salida:** build, tests unitarios y architecture tests en verde; `dotnet format --verify-no-changes`; app usable de principio a fin; repo revisado.

## Backlog posterior

- CSV de movimientos.
- Categorización con modelo local y métrica de acierto del modelo.
- Multidivisa con tipos manuales.
- Presupuestos y alertas.
- Más tipos de plantilla/extracción.
- Conjuntas con más de dos miembros.
- Acceso remoto por VPN.
- App móvil o PWA.
- Importación de inversiones por CSV.

## Preguntas que bloquean fases

| Fase | Pregunta |
|---|---|
| F0 | Frontend MVC + HTMX o Blazor; worker separado o in-process; CI |
| F1 | Cadencia de institución pendiente por defecto; demo reset; fecha de vigencia del porcentaje de conjunta |
| F2 | Cómo se define la plantilla: reglas, mapeo de columnas o ambas; OCR local |
| F3 | Criterios de recurrencia y qué se considera gasto recurrente |
| F4 | Inversiones solo personales o también en conjunta; frecuencia de valoración |
| F5 | Exportación/borrado; frecuencia de prueba de restauración |
