# 02 — Arquitectura

> Estado: v0.4 · 2026-12-24
> Repo público: `nuriia99/local-finance`.
> Frontend confirmado: ASP.NET Core MVC + Razor + HTMX. Worker PDF separado por stdin/stdout aprobado.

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
  ├─► Infrastructure.Impl ─► SQLite + backups + sistema de archivos de datos
  └─► PdfWorker (proceso separado, sin BD, sin red, sin persistencia de PDF)
                         │
                         └─► JSON de layout/texto validado por la app
```

- **Un solo proceso principal** en ejecución manual con `start.cmd`.
- **Un único fichero SQLite** para todos los perfiles y ledgers.
- **El PDF no se persiste**: se lee al subirlo, se extrae la información y se descarta.
- **Sin login:** no hay Identity, ni usuario/sesión, ni cookies de autenticación.
- **Backup completo de la base SQLite**, cifrado y con retención 7/4/12.
- **Código agnóstico de banco**: no hay nombres, marcas ni adaptadores de bancos en el repositorio.

## 3. Perfiles y ledgers

Un `Ledger` es una **partición de datos**: el conjunto al que pertenecen cuentas, movimientos, categorías, reglas y recurrentes.

- `Ledger` **Personal**: pertenece a un perfil real. Un perfil puede tener uno o varios ledgers personales.
- `Ledger` **Demo**: pertenece al perfil demo.
- `Ledger` **Joint**: es una cuenta conjunta, compartida por dos perfiles reales con reparto editable por porcentaje. Por defecto 50/50; puede ser 40/60 u otro que sume 100 %. Los cambios tienen fecha de vigencia.

El uso inicial es un único usuario Windows con dos perfiles: **Personal** y **Demo**. La arquitectura permite crear más perfiles y ledgers si en el futuro hace falta, pero no es un objetivo del MVP. El demo solo se abre solo y nunca se mezcla con ledgers reales.

El usuario ve perfiles/ledgers; la base de datos separa por `Ledger`. Así una conjunta no se duplica en los dos perfiles y el demo no se mezcla con datos reales. Cada fila financiera lleva `LedgerId`; los repositorios reciben siempre un alcance de ledgers.

> Explicación didáctica con ejemplo de publicador y worker en `06-stdin-stdout-worker.md`.

## 4. Comunicación entre la app y el worker PDF

La app y el worker hablan por **stdin/stdout**; no hay HTTP, ni socket de red, ni base de datos compartida, ni archivo de resultado persistente.

### Protocolo

1. La app valida el PDF subido (tamaño máximo, cabecera `%PDF-`, tipo) y lo lee en memoria. Calcula el SHA-256.
2. La app arranca el proceso `LocalFinance.Tools.PdfWorker` con redirección de stdin, stdout y stderr, sin ventana y sin shell.
3. La app escribe **los bytes crudos del PDF en stdin** y cierra stdin.
4. El worker lee el PDF de stdin (sin escribirlo a disco), extrae texto/bloques/tablas de forma genérica y escribe **un único JSON** en stdout. Los logs van a stderr. No hay OCR: se asume PDF con texto.
5. La app impone timeout y tamaño máximo de salida. Si el worker tarda o se pasa, mata el proceso.
6. La app valida el JSON contra el contrato versionado; si es inválido, falla la importación y no toca la BD.
7. La app extrae automáticamente la tabla de movimientos y sus columnas, muestra staging y confirma los movimientos. Los bytes del PDF se descartan.

### stdin/stdout no es un broker

- En RabbitMQ la app publica un mensaje en un broker, que lo encola y lo entrega a otro proceso; hay red, colas, acknowledgements y persistencia.
- Con stdin/stdout el sistema operativo crea **tuberías (pipes)** entre dos procesos locales. Lo que un proceso escribe en su salida estándar lo lee el otro; no hay broker, ni cola, ni red, ni persistencia.
- Es comunicación **síncrona y uno a uno**: un proceso hijo por PDF, una petición y una respuesta. Si el worker muere, la app lo detecta y falla la importación.
- Ventajas: menos piezas, sin puertos, sin servicios, sin colas, sin credenciales y sin datos en tránsito por red.
- Límites: no sirve para repartir trabajo entre varios consumidores, ni para reintentos persistentes, ni para comunicación entre máquinas. Para este caso no hace falta.

### Contrato JSON (resumen)

```json
{
  "protocolVersion": 1,
  "status": "ok",
  "text": "texto extraído...",
  "pages": [
    {
      "number": 1,
      "width": 595,
      "height": 842,
      "blocks": [
        { "x": 0, "y": 0, "width": 0, "height": 0, "text": "..." }
      ],
      "tables": [
        { "rows": [["fecha", "concepto", "importe"]] }
      ]
    }
  ]
}
```

- `status` puede ser `ok` o `error`; en error se añade `errorCode`.
- El worker **no** sabe qué banco es, no conoce categorías y no decide reglas de negocio.
- El contrato se versiona; un cambio incompatible sube `protocolVersion` y actualiza tests de contrato.
- El worker no recibe rutas de datos ni cadena de conexión; solo el flujo PDF y límites.

### Por qué worker separado

No es obligatorio por lenguaje ni por framework: se puede parsear un PDF en el mismo proceso. Se separa por **seguridad y aislamiento**, porque el PDF es entrada no confiable:

1. Un fallo del parser (PDF corrupto, bombardeo de memoria, dependencia vulnerable) no tumba la app ni puede tocar SQLite.
2. El worker no tiene acceso a la base de datos ni a la carpeta de datos.
3. Se le imponen límites duros de tiempo, memoria y tamaño, y se mata si se pasa.
4. Se ejecuta sin red y sin permisos de escritura persistentes.
5. El contrato JSON validado impide que el worker decida reglas de negocio.

Coste: un proyecto adicional, más packaging, más complejidad de arranque y un contrato que mantener. El worker separado por stdin/stdout está aprobado y se ubicará en `LocalFinance.Tools.PdfWorker`.

## 5. Extracción automática sin plantillas y código agnóstico

El repositorio no sabe qué banco usa el usuario y **no hay plantillas de extracción**:

- No hay clases `BancoXParser`, ni nombres de bancos en código, tests, fixtures, docs o README.
- El usuario solo crea una **institución** con el nombre que quiera; es una etiqueta, no configuración de parseo.
- El worker extrae texto/bloques/tablas de forma genérica.
- El motor automático de la app detecta la tabla de movimientos y sus columnas por cabeceras y formato:
  - busca tablas con varias filas y columnas;
  - identifica cabeceras como fecha, concepto/descripción, importe y saldo;
  - si no hay cabeceras claras, infiere por patrones de fecha, importe con signo y columnas numéricas;
  - normaliza fecha e importe a EUR y detecta la fila de cabecera.
- Si la confianza es baja, marca el import para revisión en staging; el usuario puede corregir filas antes de confirmar, pero **no se guarda una plantilla** para futuras importaciones.
- Los tests usan PDFs sintéticos genéricos; nunca extractos reales.
- El logo, la cabecera y los datos del PDF no se guardan. Se busca el nombre de la institución en el texto extraído y, si no aparece, se muestra un aviso orientativo no bloqueante en el staging; la validación fuerte por logo queda fuera del MVP.

Trade-off: al no guardar plantilla, un formato muy raro puede requerir corrección manual en staging o mejorar el motor. A cambio, el usuario no configura nada y el repo no revela ninguna entidad financiera.

## 6. PDFs: sin persistencia

- El PDF se recibe en la subida y se procesa en ese momento.
- Se pasa al worker por stdin; no se escribe en disco de forma persistente.
- No se guarda en SQLite, ni en una carpeta `pdfs/`, ni en backups.
- En la BD solo quedan movimientos extraídos, hash del archivo para deduplicación y metadatos mínimos de importación. No se guarda el nombre original del archivo.
- No hay política de retención de PDFs porque no hay PDFs almacenados.

## 7. Backup de la base de datos

Se copia la base SQLite **completa**, sin selección parcial de tablas. Los PDFs no entran porque no se almacenan.

### Cómo se hace

1. Se obtiene una copia consistente de SQLite en un temporal (snapshot en caliente, no copiar el fichero abierto a pelo).
2. Se comprime y se cifra con cifrado autenticado (AES-256-GCM o equivalente).
3. Se guarda en `%LOCALAPPDATA%\LocalFinance\backups\` con nombre `localfinance-YYYYMMDD-HHmmss.lfbak`.
4. Se borra el temporal.
5. Se aplica la rotación 7 diarios / 4 semanales / 12 mensuales.

### Clave

- Se genera una clave maestra aleatoria de 256 bits.
- La clave se protege con DPAPI de usuario y se guarda fuera del repo con ACL restringida.
- La clave maestra se protege con DPAPI del usuario; si se pierde el perfil de Windows, el backup no se puede descifrar. No hay frase de recuperación en F1b.
- El backup incluye un identificador de formato y versión; no incluye la clave.

### Cuándo se hace y cuándo no

- La base mantiene un contador lógico `DataVersion` que se incrementa en la misma transacción de cualquier escritura (triggers de SQLite sobre las tablas de datos).
- El servicio guarda fuera de la BD, en `backup-state.json`, la última versión copiada y el archivo resultante.
- Si `DataVersion == LastBackupDataVersion` y el último backup existe y es válido, **no se crea ninguna copia**; se informa «sin cambios».
- Si no coincide, no hay backup previo, o el archivo falta/corrupto, se hace la copia.
- La comparación es lógica, no por fecha del fichero: abrir la app o cambiar solo una preferencia visual no genera una copia si no cambia la base.
- La versión se lee dentro del snapshot de lectura; si hay escrituras durante el backup, la siguiente ejecución verá la versión nueva y copiará.

### Frecuencia

- Automática al arrancar la app si la última copia tiene más de 24 h **y la base cambió**.
- Tras una importación completa, con límite de una copia por hora **y si cambió**.
- Manual desde la UI; si no hay cambios, también se salta y se avisa.
- No hay servicio ni tarea programada: si la app no se abre, no se hace backup.

### Restauración

- Desde la UI con la app en estado seguro o mediante herramienta local.
- Se descifra y valida el backup, se sustituye la BD de forma atómica y se conserva la BD actual como `.pre-restore` hasta confirmar.
- Restauración: se descifra, se valida y se sustituye la BD con la app en estado seguro; se conserva la BD actual como `.pre-restore` hasta confirmar.
- Prueba de restauración manual **mensual** documentada; sin tests de integración.
- El perfil demo se puede resetear para partir de cero.

## 8. Última actualización y cobertura de instituciones

- `ImportBatch` guarda `ImportedAt`, `InstitutionId`, `AccountId` y `Status`.
- La cadencia es **mensual fija** (mes natural), no configurable.
- La UI muestra:
  - **Última actualización de datos:** máximo `ImportedAt` de importaciones completadas; con texto «hace X días».
  - **Instituciones al día:** las que tienen una importación completada en el mes natural actual.
  - **Instituciones pendientes:** las que tienen cuentas activas y no tienen importación completada en el mes actual (o nunca importaron).
- **Aviso mensual:** si hay alguna institución activa pendiente, la app muestra un aviso visible en dashboard/importación con el texto «Tienes que actualizar los datos» y la lista de instituciones pendientes. Permanece visible hasta que se importe o se desactive la institución.
- El estado es por institución y se puede desglosar por cuenta, porque un extracto puede cubrir solo una cuenta.
- El nombre de la institución es una etiqueta del usuario; no hay lista de bancos en el código.

## 9. Stack propuesto

| Capa | Propuesta | Motivo |
|---|---|---|
| Runtime | .NET 10, C# 14 | Regla global |
| Web | ASP.NET Core MVC controllers + Razor Views | Regla global; controllers finos |
| Interactividad | HTMX vendoreado en local | Bajo footprint; sin SPA ni circuito Blazor |
| Persistencia | EF Core + SQLite | Un solo fichero, sin servidor |
| PDF | Worker separado por stdin/stdout + extracción automática | Aislamiento y cero nombres/lógica de bancos en el repo |
| Backups | SQLite completo + compresión + AES-256-GCM + DPAPI; solo si cambió | Copia simple, cifrada y restaurable sin copias redundantes |
| HTTPS | Certificado local de confianza en `CurrentUser` | Contexto seguro local |
| Tests | xUnit + FluentAssertions 7.x + NetArchTest | Regla global |
| CI | GitHub Actions: build + test + format + `pr-security` | Repo público; sin secretos |
| Repo | GitHub público, licencia MIT | Decidido por el usuario |

### Frontend: MVC + Razor + HTMX (confirmado)

- Más ligero que Blazor Server: no mantiene circuito persistente ni conexión SignalR.
- Encaja con la regla de controllers MVC y vistas Razor.
- Suficiente para formularios, tablas, filtros y dashboards locales.
- Menos interactividad fina que Blazor; se compensa con partials y HTMX.

Alternativas descartadas:
- **Blazor Server:** más interactividad en C#, pero más memoria, circuito persistente y mayor fricción con la regla de controllers MVC.
- **SPA JavaScript:** más dependencias y complejidad; innecesaria para app local.

## 10. Estructura del repositorio

Aplica la estructura obligatoria de AGENTS:

```
/LocalFinance.sln
/Directory.Build.props
/Directory.Packages.props
/global.json
/.editorconfig
/.gitattributes
/.gitignore
/LICENSE
/start.cmd
/src
  1.Presentation/
    LocalFinance.Presentation.Contracts/
    LocalFinance.Presentation.WebApi/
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
  LocalFinance.Domain.Tests/               # se crea cuando haya código de dominio
  LocalFinance.Application.Tests/          # se crea cuando haya casos de uso
  LocalFinance.Infrastructure.Tests/
  LocalFinance.XCutting.Tests/
  LocalFinance.Presentation.Tests/
  LocalFinance.Architecture.Tests/
/tools
  LocalFinance.Tools.PdfWorker/              # worker aislado aprobado
/scripts
  check-sensitive.sh                         # archivos y secretos
  check-backdoors.sh                         # mini auditoría de APIs peligrosas
  setup-local-https.ps1                      # certificado local de confianza
/.github/workflows
  ci.yml
  pr-security.yml
/.github
  pull_request_template.md                    # checklist de mini auditoría manual
  security-allowlist.txt                      # excepciones estrechas y revisadas
/docs
```

## 11. Mini auditoría de seguridad en PR

> Detalle, límites y checklist en `07-validaciones-seguridad.md`.

- Workflow `pr-security` en cada `pull_request` contra `main`; también en push a `main` y manual.
- Se ejecuta `scripts/check-sensitive.sh` sobre el árbol versionado completo.
- Bloquea extensiones y rutas sensibles: PDFs, SQLite, backups, certificados, claves, `.env`, logs, exports, binarios e imágenes.
- Bloquea patrones de secretos, claves privadas, tokens, contraseñas embebidas, cadenas de conexión, rutas absolutas de usuario e IBAN.
- Se ejecuta `scripts/check-backdoors.sh` sobre código, scripts y configuración.
- Bloquea ejecución de shell, descargas, carga dinámica de ensamblados, reflexión emit, P/Invoke no revisado, APIs nativas, sockets/red no justificada, persistencia/autostart, ofuscación (base64/eval) y `Process.Start`/`ProcessStartInfo` sin revisión.
- El escaneo de puertas traseras no puede demostrar ausencia de una puerta trasera; es una barrera automática y la revisión humana sigue siendo obligatoria.
- No imprime el contenido sensible encontrado, solo archivo y línea.
- No sustituye la revisión humana; es una red de seguridad.

## 12. Riesgos

| Riesgo | Impacto | Mitigación |
|---|---|---|
| Sin login | Cualquiera con acceso a tu sesión Windows ve todos los perfiles | Cuenta Windows personal, bloqueo, BitLocker; perfiles no son seguridad |
| Backup con clave perdida | Backups irrecuperables | Clave DPAPI del usuario; se documenta que sin el perfil de Windows no se descifra |
| Backup dentro de 5 GB | Cuota | Compresión, retención 7/4/12 y aviso de cuota |
| SQLite único | Un fallo de archivo afecta a todos los perfiles | ACL, BitLocker, backup completo cifrado |
| Worker PDF | Más packaging y superficie de IPC | Proceso separado, sin red, límites, JSON validado |
| Extracción automática | Un formato raro puede no detectarse bien | Motor de cabeceras/patrones + staging con corrección; si falla, queda para revisión |
| Sin OCR | Un PDF escaneado no se podrá importar | Se rechaza con error claro; OCR queda fuera del MVP y se añade si aparece un extracto escaneado |
| Recomendación de categorías | Sugerencia pobre o incorrecta | LLM local en loopback + validación de IDs/ledger + ejemplos de movimientos; siempre confirma el usuario |
| Solo unit tests | EF/SQLite, certificado, worker y backup sin cobertura real | Infraestructura fina; smoke manual documentado |
| Repo público | Exposición de código y superficie de ataque | `pr-security`, `.gitignore`, sin datos/nombres de bancos |
| Escaneo de puertas traseras | Falso negativo o falso positivo | Lista de APIs peligrosas + revisión humana; cualquier excepción se justifica en un PR revisado |
| HTMX | Menos interactividad que Blazor | Aceptable para CRUD/dashboards; JS puntual si hace falta |

## 13. Puntos abiertos

1. ¿Qué pasa si se borra un perfil que pertenece a una conjunta?
2. ¿Qué categorías por defecto queremos además de `Inversión`?
3. Exportación decidida en F5: JSON completo sin PDFs + CSV de movimientos (descarga sin cifrar fuera del repo).
4. ¿Confirmas que todos los PDFs de extractos tendrán capa de texto? Si aparece uno escaneado, se rechazará sin OCR.
