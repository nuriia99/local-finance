# 05 — Roadmap por fases

> Estado: propuesta v0.2 · 2026-12-24
> Sin fechas comprometidas. Cada fase termina con una porción usable y tests unitarios/arch en verde. No hay fase de login; el backup de aplicación se define en F1.

## 0. Reglas del roadmap

- Vertical slices: cada fase entrega algo que se puede abrir y usar.
- Sin tests de integración: unitarios por capa + architecture tests.
- Sin autenticación, sin Docker, sin nube, sin CSV y sin multdivisa en el MVP.
- PDFs: se procesan en el momento y no se almacenan.
- Código agnóstico de banco: instituciones y plantillas son datos del usuario.
- Sin datos reales, PDFs, claves ni nombres de bancos en el repo; fixtures sintéticos.
- Cada decisión discutible deja ADR en `docs/` cuando se implemente.

## F0 — Base local y repositorio público

**Objetivo:** repo público limpio, app arrancable manualmente con HTTPS local y esqueleto de capas.

- Repo GitHub público `nuriia99/local-finance`; `.gitignore` robusto y revisión de historial.
- Solución `LocalFinance.sln`, `Directory.Build.props`, `Directory.Packages.props`, `global.json`, `.editorconfig`, `.gitattributes`.
- Proyectos de producción y tests según AGENTS; architecture tests de dependencias.
- `global.json` con .NET 10; warnings como errores.
- Kestrel en loopback con certificado local de confianza.
- `start.cmd` que arranca el servidor y abre el navegador; sin servicio ni autoarranque.
- SQLite y migraciones iniciales; carpeta de datos configurable bajo `%LOCALAPPDATA%\LocalFinance`.
- CI mínima: build + test + format.

**Criterio de salida:** `start.cmd` abre la app con HTTPS local, crea la BD y muestra una página vacía; los tests unitarios y de arquitectura pasan; el repo no contiene datos ni PDFs.

## F1 — Perfiles, cuentas, conjunta y backup

**Objetivo:** gestionar perfiles y cuentas sin importar PDFs todavía.

- `Profile` + `Ledger`: personal, demo y conjunta; perfil demo obligatorio y editable.
- Selector de perfil y multiperfil de reales; demo solo y nunca mezclado.
- Cuentas personales y conjuntas; dos miembros al 50/50; saldo inicial en EUR.
- Instituciones definidas por el usuario, sin nombres en código.
- Categorías y reglas básicas por ledger.
- Movimientos manuales, transferencias internas y aportaciones a conjunta como transferencia.
- Dashboard mínimo: saldo personal, saldo de conjunta, parte 50 % y gastos sin duplicar.
- Backup local de datos de aplicación sin PDFs; alcance exacto de movimientos pendiente.

**Criterio de salida:** se pueden crear dos perfiles reales y una conjunta, registrar una aportación y un gasto conjunto, y ver los totales correctos al 50/50. El demo no se mezcla.

## F2 — Importación PDF agnóstica

**Objetivo:** importar un PDF de prueba sin que el código sepa de qué banco es.

- Worker PDF separado con límites, sin BD/red y salida JSON genérica validada.
- Subida de PDF y procesamiento en el momento; sin persistencia del PDF.
- Extracción genérica de texto/bloques/tablas y plantilla de extracción del usuario en SQLite.
- UI mínima para crear institución, mapear campos y guardar plantilla.
- Staging, revisión, corrección manual, deduplicación y confirmación atómica.
- OCR local solo si el PDF no trae texto.
- Tests unitarios con PDFs sintéticos genéricos; nunca fixtures de bancos reales.

**Criterio de salida:** un PDF de prueba se procesa, se mapea con una plantilla, se revisa y aparece en la cuenta correcta sin guardar el PDF.

## F3 — Dashboard completo y recurrentes

**Objetivo:** que el dashboard responda a las preguntas de gasto y recurrencia.

- Dashboard por perfil y combinado de perfiles reales.
- Gastos por categoría; gastos de conjunta repartidos 50/50 según miembros seleccionados.
- Tarjeta de saldo de conjunta y parte de cada miembro.
- Planes recurrentes manuales (gasto, ingreso, transferencia) y conciliación con movimientos.
- Detección de candidatos recurrentes con confirmación; nunca alta automática.
- Aportaciones recurrentes visibles como compromiso/transferencia, fuera del gasto de consumo.
- Métrica de acierto de reglas de categorización.

**Criterio de salida:** se distinguen gastos personales, gastos de conjunta al 50 %, aportaciones y compromisos recurrentes sin doble conteo.

## F4 — Inversiones y mejoras de plantillas

**Objetivo:** completar el núcleo de patrimonio y mejorar la importación genérica.

- Inversiones personales en EUR: aportado vs valor actual con fecha de valoración.
- Actualización manual mensual o bajo demanda; sin APIs externas.
- Plantillas de extracción más editables y reutilizables.
- Ajustes de dashboard: patrimonio personal con cuentas + inversiones + parte de conjunta.
- Si se confirma, incluir movimientos en backup o dejar solo datos no reimportables.

**Criterio de salida:** dashboard de inversiones y plantillas funcionando con tests unitarios.

## F5 — Cierre de MVP

**Objetivo:** dejarlo usable, exportable y presentable en repo público.

- Exportación y borrado de datos/perfil según decisión.
- Backup final: alcance, cifrado, frecuencia y retención acordados.
- Hardening: CSP, antiforgery, cabeceras, validación de entrada, revisión de logs sin PII.
- Límite de 5 GB: aviso y bloqueo controlado.
- Revisión de README, licencia si se decide, capturas solo con demo.
- Repaso de git para asegurar que no hay datos, claves, certificados, PDFs ni nombres de bancos.
- Backlog de mejoras fuera de MVP.

**Criterio de salida:** build, tests unitarios y architecture tests en verde; `dotnet format --verify-no-changes`; app usable de principio a fin; repo revisado.

## Backlog posterior

- CSV de movimientos.
- Categorización con modelo local y métrica de acierto del modelo.
- Multidivisa con tipos manuales.
- Presupuestos y alertas.
- Más tipos de plantilla/extracción.
- Reparto de conjunta distinto de 50/50.
- Backups cifrados completos si se decide incluir movimientos.
- Acceso remoto por VPN.
- App móvil o PWA.
- Importación de inversiones por CSV.

## Preguntas que bloquean fases

| Fase | Pregunta |
|---|---|
| F0 | Frontend MVC + HTMX o Blazor; worker separado o in-process; CI |
| F1 | Backup incluye movimientos; parte de conjunta suma al patrimonio; demo reset |
| F2 | Cómo se define la plantilla: reglas, mapeo de columnas o ambas; OCR local |
| F3 | Criterios de recurrencia y qué se considera gasto recurrente |
| F4 | Inversiones solo personales o también en conjunta; frecuencia de valoración |
| F5 | Exportación/borrado; alcance, cifrado y retención del backup; licencia |
