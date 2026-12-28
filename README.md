# Local Finance

> Finanzas personales y cuentas conjuntas, en local, sin nube y sin login.

Local Finance es una aplicación para Windows que organiza movimientos, cuentas, categorías, gastos recurrentes y dashboards. Los datos viven en una única base SQLite en el equipo; los movimientos se extraen de PDFs en el momento de subirlos y el PDF no se guarda.

El repositorio es público y contiene solo código, documentación y fixtures sintéticos. El código es agnóstico de banco: el nombre de la institución es una etiqueta del usuario, no código versionado. La extracción de PDFs es automática y no usa plantillas.

**Estado:** F0, F1a, F1b, F2, F3a, F3b, F4 y F5 implementados, más el seguimiento de inversiones personales: perfiles Personal/Demo, ledgers, conjunta con porcentaje editable, cuentas, instituciones, categorías, movimientos manuales, dashboard con gastos por categoría, backup cifrado y restauración, worker PDF automático sin plantillas, extracción con staging editable y corrección manual, importación con revisión, aviso mensual de actualización, recomendaciones de categorías, planes recurrentes con conciliación, reglas de categorización con métrica de acierto, exportación JSON/CSV, límite de 5 GB, hardening local e inversiones personales (aportado vs valor actual).

## Decisiones clave

| Tema | Decisión |
|---|---|
| Plataforma | Windows 10/11 x64 |
| Arranque | Manual con `start.cmd`; sin servicio ni autoarranque |
| Acceso | Sin login, sin MFA y sin sesiones de usuario |
| Perfiles y ledgers | Inicialmente Personal y Demo; la arquitectura permite más; borrar un perfil elimina sus datos |
| Categorías | Por ledger; categoría `Inversión` por defecto |
| Recomendaciones | La app propone categorías con movimientos de ejemplo; el usuario decide |
| Demo | Obligatorio, editable, reseteable y con PDFs de prueba; nunca se mezcla con reales |
| Frontend | ASP.NET Core MVC + Razor + HTMX |
| Inversiones | Seguimiento personal: aportado (gastos con categoría `Inversión`) vs valor actual (última valoración manual); solo ledgers personales/demo |
| Datos | Una sola base SQLite; separación lógica por `Ledger` |
| Moneda | EUR |
| Bancos | Agnóstico: el usuario solo define la institución; extracción automática sin plantillas ni nombres de bancos |
| PDFs | Extracción automática solo con capa de texto; sin OCR en el MVP; se leen al subirlos y se descartan, sin guardar en BD ni disco |
| Actualización | Cadencia mensual fija; aviso «tienes que actualizar los datos» si hay instituciones pendientes |
| Backup | Base SQLite completa, cifrada; solo si cambia; 7 diarios / 4 semanales / 12 mensuales; restauración probada mensualmente |
| Límite | 5 GB de datos de la app, incluyendo backups; aviso al 90 % y bloqueo al 100 % |
| Exportación | JSON completo sin PDFs y CSV de movimientos; descarga desde el navegador, sin cifrar y fuera del repo |
| Seguridad local | HTTPS loopback, CSP estricta sin `unsafe-inline`, cabeceras de seguridad, antiforgery `SameSite=Strict` y cookies `Secure` |
| HTTPS | Certificado local de confianza en loopback |
| Tests | Unitarios y de arquitectura; sin tests de integración |
| Seguridad PR | Workflow `pr-security` con mini auditoría de archivos/secretos y puertas traseras en cada PR |
| Licencia | MIT |

## Cuentas conjuntas con reparto editable

Una conjunta es un `Ledger` compartido por dos perfiles reales. Por defecto empieza al 50/50, pero el porcentaje se puede cambiar (por ejemplo, 40/60) con fecha de vigencia **hoy o futura, nunca pasada**; los gastos y saldos anteriores conservan el reparto histórico.

- Una aportación personal a la conjunta es una **transferencia**: no es ingreso, gasto ni gasto recurrente.
- El saldo de la conjunta se muestra aparte. La parte de cada miembro es `saldo × % vigente` y se suma al patrimonio personal como línea separada.
- Cada gasto de la conjunta se imputa a cada miembro según su porcentaje vigente en la fecha del gasto. El gasto recurrente es el gasto real de la conjunta, no la aportación.
- Si se seleccionan los dos, se cuenta una sola vez.
- `Gastos totales = gastos personales + (gastos de conjunta × % del miembro seleccionado vigente en la fecha)`.

## Qué es un `Ledger`

Un `Ledger` es una partición de datos: el conjunto al que pertenecen cuentas, movimientos, categorías, reglas y recurrentes.

- **Personal:** pertenece a un perfil real; puede haber varios por perfil.
- **Demo:** pertenece al perfil demo.
- **Joint:** es la cuenta conjunta compartida por dos perfiles reales, con porcentaje editable e histórico.

El usuario ve perfiles/ledgers; la base separa por `Ledger`. Así la conjunta no se duplica entre miembros y el demo no se mezcla con datos reales.

## Worker PDF

La app habla con el worker por **stdin/stdout**: le envía los bytes del PDF y el worker devuelve un JSON genérico de texto/bloques/tablas. No hay HTTP, ni archivo persistente, ni acceso a SQLite. El worker se separa para que un PDF corrupto o malicioso no pueda tumbar la app ni tocar los datos; trabaja sin red y con límites de tiempo y memoria.

La extracción reconoce cabeceras y columnas de forma genérica, varios formatos de fecha e importe y un staging editable donde puedes corregir, quitar o añadir movimientos antes de confirmar. Si el nombre de la institución seleccionada no aparece en el texto del PDF, el staging muestra un aviso orientativo sin bloquear la importación. El PDF se descarta siempre y nunca se guarda.

No es una obligación del lenguaje: es una decisión de aislamiento. El coste es un proyecto adicional y un contrato que mantener.

## Privacidad y repositorio público

- El repo no contiene bases de datos, PDFs, backups, exportaciones, logs, certificados, claves ni `.env`.
- Los PDFs se procesan en memoria y nunca se suben al repositorio.
- Los nombres de instituciones que introduzcas en la app viven en SQLite y no se versionan.
- No hay adaptadores por banco ni nombres de entidades financieras en el código, los tests, los fixtures o la documentación.
- Los tests usan PDFs sintéticos genéricos.
- Las capturas y datos de ejemplo usan el perfil demo.
- Cada PR ejecuta una mini auditoría de archivos, contenido sensible y patrones de puerta trasera; no sustituye la revisión humana.

## Backup

- Se copia **toda la base SQLite**, no una selección de tablas.
- **Si no ha cambiado ningún dato desde la última copia válida, no se crea una copia nueva.** Se compara un contador lógico `DataVersion` incrementado en cada escritura.
- Cifrado autenticado con AES-256-GCM y clave maestra protegida con DPAPI del usuario; si se pierde el perfil de Windows, el backup no se puede descifrar.
- Frecuencia: al arrancar si la última copia tiene más de 24 h, tras importación (máximo una por hora) y manual; siempre saltando si no hay cambios.
- Retención: 7 diarios, 4 semanales y 12 mensuales.
- Restauración documentada y probada manualmente **cada mes**; no entra en tests de integración.
- Los backups no incluyen PDFs y viven fuera del repositorio.

## Exportación, borrado y límite de 5 GB

- **Exportar datos** (menú `Exportar`) descarga un JSON completo sin PDFs y un CSV de movimientos con fecha, ledger, cuenta, concepto, importe, tipo y categoría. Las descargas no se cifran: el navegador decide dónde guardarlas y deben quedar fuera del repo.
- **Borrar un perfil real** elimina todos sus datos relacionados. Si pertenece a una conjunta, el borrado se bloquea hasta resolver la conjunta.
- La app mide el directorio de datos (base, backups, claves y temporales) y avisa al 90 % de 5 GB. Al alcanzar el 100 % se bloquean nuevas importaciones PDF y backups nuevos hasta liberar espacio.
- El servidor envía CSP estricta sin `unsafe-inline`, `X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY`, `Referrer-Policy: no-referrer`, `Permissions-Policy`, `Cache-Control: no-store` y cookies antiforgery `Secure`, `HttpOnly` y `SameSite=Strict`.

## Inversiones

Una aportación a inversión se sigue registrando como **gasto normal** con categoría `Inversión`. Además, en `/investments` puedes crear inversiones y registrar valoraciones manuales para comparar **aportado** frente a **valor actual**:

- **Aportado:** suma de gastos normales con categoría `Inversión` del ledger.
- **Valor actual:** última valoración manual de cada inversión; el total del ledger suma las últimas valoraciones.
- **Diferencia:** valor actual − aportado.
- Solo disponible en ledgers `Personal` y `Demo`; el dashboard no cambia y no hay doble conteo.
- Las valoraciones no pueden ser negativas ni futuras. Detalle y decisiones en [ADR 08](docs/08-adr-inversiones.md).

## Gastos recurrentes y recomendaciones

Un gasto recurrente se detecta como candidato si se cumple **(mismo concepto + importe similar) o (concepto similar + mismo importe)**, con al menos 3 ocurrencias mensuales (25–35 días), mismo gasto/cuenta, importe similar ±10 % y excluyendo transferencias, aportaciones, devoluciones y movimientos ya conciliados con un plan activo. El usuario confirma o descarta; nunca se crea automáticamente.

Los planes recurrentes manuales (gasto, ingreso y transferencia, incluidas aportaciones a conjunta) no crean movimientos ni se suman a los gastos del dashboard: se muestran como compromisos informativos y se concilian con movimientos reales del mes de su próxima fecha. El gasto recurrente de una conjunta es el gasto real de la conjunta.

Las reglas de categorización aplican a movimientos normales sin categoría (al crear o importar, o al pulsar «Aplicar reglas»). Cada regla guarda aciertos, cambios manuales y una métrica mensual; si cambias a mano la categoría de un movimiento asignado por una regla, cuenta como cambio manual.

La app envía los movimientos recientes a un **LLM local** configurado en loopback (`LocalFinance:Llm:Endpoint` y `LocalFinance:Llm:Model`) para que proponga categorías con movimientos de ejemplo. Nunca sale del equipo; la app valida las propuestas y tú aceptas o descartas. No se crea ni asigna nada sin confirmación. Si el LLM no está configurado, la UI muestra el error y no inventa sugerencias en código.

## Última actualización de datos

La UI muestra la fecha del último PDF importado correctamente y hace cuánto fue. La cadencia es mensual fija: si alguna institución activa no tiene un import completado en el mes natural actual, aparece el aviso «Tienes que actualizar los datos» con la lista de pendientes. También se muestra el estado por institución y el detalle por cuenta.

## Arranque

La primera vez, si el certificado HTTPS local no está confiado:

```powershell
.\scripts\setup-local-https.ps1
```

Después:

```powershell
.\start.cmd
```

`start.cmd` arranca la app en `https://localhost:5443` y abre el navegador. No instala servicio, no se autoarranca y no abre puertos fuera de loopback. Los datos se guardan por defecto en `%LOCALAPPDATA%\LocalFinance`.

## Arquitectura

```
Navegador
  │ HTTPS local
  ▼
ASP.NET Core MVC + Razor + HTMX
  ├─ Application ─ Domain
  ├─ Infrastructure ─ SQLite + backups
  └─ PdfWorker (stdin/stdout, sin BD ni red)
```

Stack:

- .NET 10 y C# 14.
- ASP.NET Core MVC controllers + Razor Views + HTMX vendoreado.
- EF Core + SQLite.
- Worker PDF separado con extracción genérica.
- xUnit + FluentAssertions 7.x + NetArchTest.
- Sin Docker, sin nube, sin login.

## Estructura

```
src/        1.Presentation · 2.Application · 3.Domain · 4.Infrastructure · 5.XCutting
tests/      tests unitarios y de arquitectura por capa
tools/      LocalFinance.Tools.PdfWorker
scripts/    check-sensitive.sh · check-backdoors.sh · setup-local-https.ps1
.github/    workflows/ci.yml · workflows/pr-security.yml · pull_request_template.md
docs/       visión, arquitectura, modelo de datos, seguridad y roadmap
```

## Documentación

- [01 — Visión y alcance](docs/01-vision-y-alcance.md)
- [02 — Arquitectura](docs/02-arquitectura.md)
- [03 — Modelo de datos](docs/03-modelo-datos.md)
- [04 — Seguridad y modelo de amenazas](docs/04-seguridad-y-modelo-amenazas.md)
- [05 — Roadmap por fases](docs/05-roadmap-por-fases.md)
- [06 — stdin/stdout: publicador y worker PDF](docs/06-stdin-stdout-worker.md)
- [07 - Mini auditoría de seguridad en cada PR](docs/07-validaciones-seguridad.md)
- [08 - ADR: seguimiento de inversiones personales](docs/08-adr-inversiones.md)

## Sobre el proyecto

Proyecto personal para llevar las finanzas del día a día y practicar ingeniería .NET con reglas verificables: Clean Architecture, tests unitarios y de arquitectura, seguridad local, datos fuera del repositorio y decisiones documentadas.

## Licencia

MIT © 2026 Nuria Antón Calle. Ver [`LICENSE`](LICENSE).
