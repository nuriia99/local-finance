# 02 — Arquitectura

> Estado: propuesta v0.2 · 2026-12-24
> Repo público: `nuriia99/local-finance`.
> Pendiente de validar: frontend y worker PDF.

## 1. Referencias leídas

- `AGENTS.md` del proyecto Apócrifo: reglas de código, Clean Architecture, `OperationResult`, MVC + Razor, tests, PR y commits.
- `README.md` del proyecto Apócrifo: convenciones y presentación del proyecto.
- `AGENTS.md` global de OpenCode: reglas obligatorias de .NET.
- No existe `README.md` en la configuración global de OpenCode.

De Apócrifo se aplican las convenciones de código y testing. **No se heredan** su stack ni su arquitectura específica: PostgreSQL, pgvector, Docker, Blazor Server, Azure, LLM, embeddings, autenticación de API ni despliegue en nube.

## 2. Vista general propuesta

```
Navegador (Windows)
  │  HTTPS loopback + cookie antiforgery
  ▼
LocalFinance.Presentation.WebApi  (Kestrel, MVC + Razor + HTMX, composition root)
  ├─► Application.Impl ─► Domain
  ├─► Infrastructure.Impl ─► SQLite + sistema de archivos de datos
  └─► PdfWorker (proceso separado, sin BD, sin red, sin persistencia de PDF)
                         │
                         └─► JSON de layout/texto validado por la app
```

- **Un solo proceso principal** en ejecución manual con `start.cmd`.
- **Un único fichero SQLite** para todos los perfiles.
- **El PDF no se persiste**: se lee al subirlo, se extrae la información y se descarta.
- **Sin login:** no hay Identity, ni usuario/sesión, ni cookies de autenticación.
- **Backup local de datos de aplicación**, sin PDFs; alcance exacto pendiente.
- **Código agnóstico de banco**: no hay nombres, marcas ni adaptadores de bancos en el repositorio.

## 3. Qué es un `Ledger` y por qué existe

Un `Ledger` es una **partición de datos**: el conjunto al que pertenecen cuentas, movimientos, categorías, reglas, plantillas, recurrentes e inversiones.

- `Ledger` **Personal**: pertenece a un perfil real.
- `Ledger` **Demo**: pertenece al perfil demo.
- `Ledger` **Joint**: es la cuenta conjunta, compartida por dos perfiles reales.

El usuario ve perfiles; la base de datos separa por `Ledger`. Así una conjunta no se duplica en los dos perfiles y el demo no se mezcla con datos reales. Cada fila financiera lleva `LedgerId`; los repositorios reciben siempre un alcance de perfiles/ledgers.

## 4. Por qué un worker PDF separado

No es obligatorio por lenguaje ni por framework: se puede parsear un PDF en el mismo proceso. Se separa por **seguridad y aislamiento**, porque el PDF es entrada no confiable:

1. Un fallo del parser (PDF corrupto, bombardeo de memoria, dependencia vulnerable) no tumba la app ni puede tocar SQLite.
2. El worker no recibe cadena de conexión, ni claves, ni acceso a la carpeta de datos.
3. Se le pueden imponer límites duros de tiempo, memoria y tamaño, y matar el proceso si se pasa.
4. Se puede ejecutar sin acceso a red y sin permisos de escritura persistentes.
5. El contrato entre app y worker es un JSON validado; el worker no decide reglas de negocio.

Coste: un proyecto adicional, más packaging, más complejidad de arranque y un contrato que mantener. Por eso se propone `LocalFinance.Tools.PdfWorker`, pero requiere aprobación explícita antes de crearlo.

Alternativa descartada: parser in-process con límites de tamaño. Es más simple, pero no aísla fallos ni limita el daño de la misma forma.

## 5. Código agnóstico de banco

El repositorio no sabe qué banco usa el usuario:

- No hay clases `BancoXParser`, ni nombres de bancos en código, tests, fixtures, docs o README.
- El usuario crea una **institución** con el nombre que quiera y una **plantilla de extracción** (reglas/mapeo de columnas) que se guarda en SQLite.
- El worker extrae texto/bloques/tablas de forma genérica. La app aplica la plantilla del usuario para convertir eso en movimientos.
- Un banco nuevo no se programa: se configura una plantilla o se mapean campos en la UI. Si el PDF no encaja, el usuario ajusta la plantilla.
- Los tests usan PDFs sintéticos genéricos; nunca extractos reales.

Trade-off: la extracción genérica necesita una UI de mapeo/plantillas y puede ser menos precisa que un parser a medida. A cambio, el código y el repo no revelan ninguna entidad financiera.

## 6. PDFs: sin persistencia

- El PDF se recibe en la subida y se procesa en ese momento.
- Se pasa al worker por stream o por temporal efímero; si se usa temporal, se borra al terminar.
- No se guarda en SQLite, ni en una carpeta `pdfs/`, ni en backups.
- En la BD solo quedan movimientos extraídos, hash del archivo para deduplicación y metadatos mínimos de importación. No se guarda el nombre original del archivo.
- No hay política de retención de PDFs porque no hay PDFs almacenados.

## 7. Stack propuesto

| Capa | Propuesta | Motivo |
|---|---|---|
| Runtime | .NET 10, C# 14 | Regla global |
| Web | ASP.NET Core MVC controllers + Razor Views | Regla global; controllers finos |
| Interactividad | HTMX vendoreado en local | Bajo footprint; sin SPA ni circuito Blazor |
| Persistencia | EF Core + SQLite | Un solo fichero, sin servidor |
| PDF | Worker separado con extracción genérica | Aislamiento de entrada no confiable |
| Plantillas | Datos del usuario en SQLite | Cero nombres/lógica de bancos en el repo |
| HTTPS | Certificado local de confianza en `CurrentUser` | Contexto seguro local |
| Tests | xUnit + FluentAssertions 7.x + NetArchTest | Regla global |
| CI | GitHub Actions: build + test + format | Repo público; sin secretos |
| Repo | GitHub público | Decidido por el usuario |

### Frontend: MVC + Razor + HTMX (propuesta recomendada)

- Más ligero que Blazor Server: no mantiene circuito persistente ni conexión SignalR.
- Encaja con la regla de controllers MVC y vistas Razor.
- Suficiente para formularios, tablas, filtros y dashboards locales.
- Menos interactividad fina que Blazor; se compensa con partials y HTMX.

Alternativas descartadas:
- **Blazor Server:** más interactividad en C#, pero más memoria, circuito persistente y mayor fricción con la regla de controllers MVC.
- **SPA JavaScript:** más dependencias y complejidad; innecesaria para app local.

## 8. Estructura del repositorio

Aplica la estructura obligatoria de AGENTS:

```
/LocalFinance.sln
/Directory.Build.props
/Directory.Packages.props
/global.json
/.editorconfig
/.gitattributes
/.gitignore
/start.cmd
/src
  1.Presentation/
    LocalFinance.Presentation.Contracts/
    LocalFinance.Presentation.WebApi/        # controllers + Razor + composition root
  2.Application/
    LocalFinance.Application.Contracts/
    LocalFinance.Application.Impl/
  3.Domain/
    LocalFinance.Domain/
  4.Infrastructure/
    LocalFinance.Infrastructure.Impl/
  5.XCutting/
    LocalFinance.XCutting/
/tests
  LocalFinance.Domain.Tests/
  LocalFinance.Application.Tests/
  LocalFinance.Infrastructure.Tests/
  LocalFinance.XCutting.Tests/
  LocalFinance.Presentation.Tests/
  LocalFinance.Architecture.Tests/
/tools
  LocalFinance.Tools.PdfWorker/              # propuesto; requiere aprobación
/docs
```

No se crean proyectos nuevos sin justificar. El worker PDF es el único candidato a proyecto adicional.

## 9. Ejecución y datos

- Kestrel escucha solo en `127.0.0.1`/`localhost`, con HTTPS en el puerto local acordado.
- `start.cmd` arranca la app y abre el navegador; no hay servicio ni autoarranque.
- Certificado local de confianza instalado para el usuario Windows; clave privada fuera del repo.
- Datos en carpeta configurable, por defecto bajo `%LOCALAPPDATA%\LocalFinance`:
  - `localfinance.db` (SQLite)
  - logs locales sin PII
  - temporales efímeros que se borran
- El repo no contiene datos, PDFs, backups, certificados, claves ni logs.
- Backup: copia local de datos de aplicación sin PDFs; el alcance exacto (si incluye movimientos importados) está pendiente.

## 10. Aislamiento de perfiles y demo

- `Profile` es la persona visible (real o demo).
- `Ledger` es la partición de datos.
- Cada fila financiera lleva `LedgerId`; los repositorios reciben siempre un alcance.
- Selección múltiple: solo perfiles reales. El demo solo puede consultarse solo; nunca se combina con reales.
- Una conjunta es un `Ledger` compartido por dos perfiles reales, con reparto 50/50.
- El demo puede importar PDFs de prueba para enseñar el producto, pero nunca se mezcla con reales ni participa en conjuntas.
- El demo no puede ser miembro de una conjunta ni recibir transferencias de perfiles reales.

## 11. Flujo de importación PDF

1. El usuario elige perfil/cuenta y sube un PDF.
2. Validación de tamaño y tipo; se procesa en el momento.
3. Se calcula el hash del archivo para deduplicación.
4. El worker recibe el contenido o un temporal efímero y devuelve JSON de layout/texto genérico.
5. La app aplica la plantilla de extracción del usuario o abre el mapeo de campos.
6. Se valida el resultado, se pasa a staging y el usuario revisa.
7. Se confirma de forma atómica; se guardan movimientos y metadatos mínimos.
8. El PDF y los temporales se borran; no quedan en disco ni en la BD.

## 12. Riesgos

| Riesgo | Impacto | Mitigación |
|---|---|---|
| Sin login | Cualquiera con acceso a tu sesión Windows ve todos los perfiles | Cuenta Windows personal, bloqueo, BitLocker; perfiles no son seguridad |
| Backup parcial | Pérdida de datos si falla el disco | Definir alcance; backup local cifrado de datos de aplicación |
| SQLite único | Un fallo de archivo afecta a todos los perfiles | ACL, BitLocker, backup local |
| Worker PDF | Más packaging y superficie de IPC | Proceso separado, sin red, límites, JSON validado |
| Plantillas genéricas | Peor precisión que un parser a medida | UI de mapeo, plantillas por institución, staging y revisión |
| Solo unit tests | EF/SQLite, certificado y worker sin cobertura real | Infraestructura fina; smoke manual documentado |
| Repo público | Exposición de código y superficie de ataque | Sin datos, PDFs, claves ni nombres de bancos; `.gitignore`; revisión |
| HTMX | Menos interactividad que Blazor | Aceptable para CRUD/dashboards; JS puntual si hace falta |
| 5 GB | Crecimiento de BD/logs | Retención de logs, límite y avisos |

## 13. Puntos abiertos

1. ¿MVC + Razor + HTMX o prefieres Blazor Server?
2. ¿Worker PDF separado en `tools/` o parser in-process asumiendo el riesgo?
3. ¿El backup de aplicación incluye movimientos importados o solo datos no reimportables?
4. ¿La parte de conjunta (50 %) suma al patrimonio personal?
5. ¿El perfil demo puede importar cualquier PDF de prueba o solo fixtures?
6. ¿Cómo se define la primera plantilla genérica: por reglas, mapeo de columnas o ambas?
