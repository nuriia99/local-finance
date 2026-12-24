# Local Finance

> Finanzas personales y cuentas conjuntas, en local, sin nube y sin login.

Local Finance es una aplicación para Windows que organiza movimientos, cuentas, categorías, gastos recurrentes e inversiones. Los datos viven en una única base SQLite en el equipo; los movimientos se extraen de PDFs en el momento de subirlos y el PDF no se guarda.

El repositorio es público y contiene solo código, documentación y fixtures sintéticos. El código es agnóstico de banco: las instituciones y las plantillas de extracción son datos del usuario, no código versionado.

**Estado:** diseño inicial cerrado; implementación pendiente.

## Decisiones clave

| Tema | Decisión |
|---|---|
| Plataforma | Windows 10/11 x64 |
| Arranque | Manual con `start.cmd`; sin servicio ni autoarranque |
| Acceso | Sin login, sin MFA y sin sesiones de usuario |
| Perfiles | Se crean y se cambian libremente; el perfil demo es obligatorio y editable |
| Datos | Una sola base SQLite; separación lógica por `Ledger` |
| Demo | Datos mock y PDFs de prueba; nunca se mezcla con perfiles reales |
| Moneda | EUR |
| Bancos | Agnóstico: el usuario define institución y plantilla; sin nombres de bancos en el repo |
| PDFs | Se leen al subirlos y se descartan; no se guardan en BD ni en disco |
| Backup | Copia local de datos de aplicación; PDFs nunca; alcance de movimientos pendiente |
| Límite | 5 GB de datos de la app |
| HTTPS | Certificado local de confianza en loopback |
| Tests | Unitarios y de arquitectura; sin tests de integración |

## Cuentas conjuntas al 50/50

La conjunta es un `Ledger` compartido por dos perfiles reales.

- Una aportación personal a la conjunta es una **transferencia**: no es ingreso ni gasto.
- El saldo de la conjunta se muestra aparte. La parte de cada miembro es el 50 % y se puede mostrar en el patrimonio personal como línea separada.
- Cada gasto de la conjunta se imputa al 50 % a cada miembro. Si se seleccionan los dos, se cuenta una sola vez.
- `Gastos totales = gastos personales + (gastos de conjunta × 50 % por miembro seleccionado)`.
- El PDF de la conjunta tampoco se guarda.

## Qué es un `Ledger`

Un `Ledger` es una partición de datos: el conjunto al que pertenecen cuentas, movimientos, categorías, reglas, plantillas, recurrentes e inversiones.

- **Personal:** pertenece a un perfil real.
- **Demo:** pertenece al perfil demo.
- **Joint:** es la cuenta conjunta compartida por dos perfiles reales.

El usuario ve perfiles; la base separa por `Ledger`. Así la conjunta no se duplica entre miembros y el demo no se mezcla con datos reales.

## Por qué un worker PDF separado

Parsear un PDF es leer entrada no confiable. El worker se ejecuta como proceso separado para que un PDF corrupto o malicioso no pueda tumbar la app, tocar SQLite ni acceder a la carpeta de datos. No recibe credenciales, no tiene red y trabaja con límites de tiempo y memoria; devuelve JSON genérico que la app valida y convierte en movimientos con la plantilla del usuario.

No es una obligación del lenguaje: es una decisión de aislamiento. El coste es un proyecto adicional y un contrato de comunicación que mantener.

## Privacidad y repositorio público

- El repo no contiene bases de datos, PDFs, backups, exportaciones, logs, certificados, claves ni `.env`.
- Los PDFs se procesan en memoria o en un temporal efímero que se borra; nunca se suben al repositorio.
- Los nombres de instituciones que introduzcas en la app viven en SQLite y no se versionan.
- No hay adaptadores por banco ni nombres de entidades financieras en el código, los tests, los fixtures o la documentación.
- Los tests usan PDFs sintéticos genéricos.
- Las capturas y datos de ejemplo usan el perfil demo.

## Arranque previsto

```powershell
.\start.cmd
```

`start.cmd` está preparado para arrancar el proyecto WebApi y abrir el navegador cuando exista el código de la aplicación (fase F0). No instala servicio, no se autoarranca y no abre puertos fuera de loopback.

## Arquitectura prevista

```
Navegador
  │ HTTPS local
  ▼
ASP.NET Core MVC + Razor + HTMX
  ├─ Application ─ Domain
  ├─ Infrastructure ─ SQLite
  └─ PdfWorker (proceso separado, sin BD ni red)
```

Stack previsto:

- .NET 10 y C# 14.
- ASP.NET Core MVC controllers + Razor Views + HTMX vendoreado.
- EF Core + SQLite.
- Worker PDF separado para extracción genérica.
- xUnit + FluentAssertions 7.x + NetArchTest.
- Sin Docker, sin nube, sin login.

## Estructura prevista

```
src/        1.Presentation · 2.Application · 3.Domain · 4.Infrastructure · 5.XCutting
tests/      tests unitarios y de arquitectura por capa
tools/      worker PDF (propuesto)
docs/       visión, arquitectura, modelo de datos, seguridad y roadmap
```

## Documentación

- [01 — Visión y alcance](docs/01-vision-y-alcance.md)
- [02 — Arquitectura](docs/02-arquitectura.md)
- [03 — Modelo de datos](docs/03-modelo-datos.md)
- [04 — Seguridad y modelo de amenazas](docs/04-seguridad-y-modelo-amenazas.md)
- [05 — Roadmap por fases](docs/05-roadmap-por-fases.md)

## Sobre el proyecto

Proyecto personal para llevar las finanzas del día a día y practicar ingeniería .NET con reglas verificables: Clean Architecture, tests unitarios y de arquitectura, seguridad local, datos fuera del repositorio y decisiones documentadas.

Licencia pendiente de decisión.
