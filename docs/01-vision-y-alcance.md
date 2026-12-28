# 01 — Visión y alcance

> Estado: borrador v0.4 · 2026-12-24
> Producto: **Local Finance**
> Etiquetas: **[Cerrado]**, **[Propuesto]**, **[Abierto]**

## 1. Visión

Aplicación local para Windows de finanzas personales y cuentas conjuntas. Funciona sin nube, sin login y sin conexión bancaria: los movimientos entran desde PDFs de extractos y el usuario gestiona perfiles, ledgers, cuentas, categorías, recurrentes y dashboards.

Los perfiles separan datos, no usuarios. Todo vive en una única base SQLite y el acceso al equipo Windows es la frontera real de seguridad.

El repositorio es público y contiene solo código, documentación y fixtures sintéticos. El código es agnóstico de banco: no conoce nombres ni formatos concretos de ninguna entidad financiera.

## 2. Decisiones cerradas

| Tema | Decisión |
|---|---|
| Nombre | **Local Finance**; prefijo de código `LocalFinance` |
| Sistema | Solo Windows 10/11 x64 |
| Arranque | Manual mediante `start.cmd`; sin servicio, sin bandeja, sin autoarranque |
| Acceso | **Sin login, sin Identity, sin MFA, sin sesiones de usuario** |
| Perfiles | Inicialmente **Personal** y **Demo**; la arquitectura permite crear más perfiles/ledgers si hiciera falta |
| Ledgers | **Ledgers personales y conjuntos ilimitados**; se puede abrir cualquier conjunto de ledgers reales |
| Reparto conjunta | **Editable por porcentaje**; el cambio solo aplica desde la fecha de vigencia (hoy o futura), nunca retroactivo; por defecto 50/50 |
| Categorías | **Por ledger** (confirmado) |
| Borrado de perfil | **Elimina todos los datos relacionados con ese perfil**; si participa en una conjunta, se bloquea hasta resolverla |
| Exportación | **JSON completo sin PDFs + CSV de movimientos**; descarga sin cifrar fuera del repo |
| Frontend | ASP.NET Core MVC + Razor + HTMX (confirmado) |
| Demo | Perfil demo obligatorio, editable, con datos mock, PDFs de prueba y **reset para partir de cero**; nunca se mezcla con reales |
| Persistencia | SQLite + EF Core; **una sola base de datos** para todos los perfiles |
| Separación | Cada dato financiero queda asignado a un perfil o a una conjunta; el demo nunca se combina con reales |
| Moneda | **EUR** únicamente; UI en español (es-ES) |
| Bancos | **Agnóstico**: el usuario solo pone el nombre de la institución; no hay plantillas ni lógica de banco en código, docs o fixtures |
| Extracción PDF | **Automática y sin plantillas**: detecta la tabla y las columnas por cabeceras/formato; PDFs con capa de texto; OCR fuera del MVP |
| PDFs | Se leen en el momento de la subida y se descartan; **no se guarda el PDF ni en la BD ni en disco de forma persistente** |
| Backups | **Copia completa de la base SQLite**, cifrada, **solo si la BD cambió**, con retención 7 diarios / 4 semanales / 12 mensuales; prueba de restauración manual mensual; sin PDFs |
| Última importación | Cadencia **mensual fija**; la UI muestra fecha del último import, instituciones pendientes y un aviso mensual «tienes que actualizar los datos» |
| Recurrencia | Candidato si **(mismo concepto + importe similar) o (concepto similar + mismo importe)**, con al menos 3 ocurrencias mensuales |
| Recomendación de categorías | La app sugiere categorías y movimientos de ejemplo a partir de conceptos e importes recientes; el usuario confirma |
| Capacidad | Máximo **5 GB** de datos de la app, incluyendo backups |
| HTTPS | Certificado local de confianza; sin HTTP expuesto |
| Tests | Solo unitarios y architecture tests; xUnit + FluentAssertions 7.x; **sin tests de integración** |
| Repo | GitHub **público**; sin datos, PDFs, claves ni nombres de bancos; licencia MIT |
| Seguridad PR | Workflow obligatorio con mini auditoría de archivos/contenido sensible y patrones de puerta trasera |
| Docker / nube | Fuera; ejecución local |

## 3. Alcance del MVP

- **Perfiles y ledgers:** creación inicial de **Personal** y **Demo**; la arquitectura permite añadir más perfiles/ledgers personales y conjuntos; selector para abrir cualquier combinación de ledgers reales. El demo solo se abre solo.
- **Bancos y cuentas:** el usuario define una institución con el nombre que quiera y crea cuentas personales o conjuntas; saldo inicial en EUR.
- **Conjunta:** ledger compartido por dos miembros con reparto editable por porcentaje e histórico; por defecto 50/50; saldo visible aparte; gastos repartidos según el porcentaje vigente.
- **Importación PDF:** subida, extracción automática sin plantillas (detecta tabla y columnas), staging, revisión, deduplicación y confirmación. El PDF no se conserva tras procesarlo. Si el PDF no trae texto, se rechaza con error claro al estar OCR fuera del MVP.
- **Estado de actualización:** fecha del último import global y por institución; estado mensual al día/pendiente; aviso «tienes que actualizar los datos» cuando alguna institución activa no tiene import completado en el mes actual.
- **Categorías y reglas:** categorías propias por ledger, reglas de categorización, corrección manual y métrica de acierto de reglas. Se incluye una categoría por defecto `Inversión` para gastos de aportación a inversión.
- **Recomendación de categorías:** un LLM local configurado en loopback analiza conceptos e importes de los últimos movimientos para proponer nombres de categoría y movimientos de ejemplo; nunca crea ni asigna categorías sin confirmación.
- **Dashboard:** saldo personal, parte en conjunta, gastos recurrentes, gastos por categoría y total de gastos de todas las cuentas.
- **Recurrentes:** planes manuales y detección de candidatos con criterios de concepto/importe, confirmación del usuario y nunca alta automática. El gasto recurrente de una conjunta es el gasto real de la conjunta, repartido según el porcentaje vigente.
- **Transferencias:** internas y aportaciones a conjunta; planificación, registro manual o importado y conciliación.
- **Inversiones:** una aportación a inversión se registra como **gasto normal** con categoría `Inversión`. Además, tras el MVP se añadió el seguimiento personal (aportado vs valor actual) mediante valoraciones manuales, solo en ledgers `Personal`/`Demo` (ver `08-adr-inversiones.md`).
- **Demo:** datos mock completos, editable, con PDFs de prueba para ver el flujo y usarlo en el portfolio. Nunca se mezcla con perfiles reales.
- **Backup de la base:** copia completa, cifrada, con retención y restauración documentada. Sin PDFs. Prueba de restauración mensual.
- **Reset de demo:** permitido para partir de cero.
- **Exportación y borrado de datos:** se mantiene como requisito.

## 4. Contabilidad de la conjunta

La conjunta es de dos miembros con reparto **editable por porcentaje**. Por defecto empieza al 50/50, pero se puede cambiar a 40/60 o cualquier otro reparto que sume 100 %. El cambio **solo aplica desde la fecha de vigencia que se elija (hoy o futura)**; no se puede aplicar al pasado. Los gastos y saldos anteriores conservan el reparto histórico; los nuevos usan el nuevo.

1. **Aportación personal → conjunta:** es una **transferencia**, no ingreso ni gasto. Reduce el saldo personal y aumenta el saldo de la conjunta. **No es un gasto recurrente.**
2. **Saldo de la conjunta:** se muestra el total y la parte de cada miembro: `saldo conjunto × % vigente`. Esa parte se muestra en una línea aparte y se incluye en el patrimonio personal.
3. **Gastos de la conjunta:** cada miembro computa el **% vigente en la fecha del gasto** como gasto propio. Si se seleccionan los dos miembros, se suma el **100 % una sola vez**. El gasto recurrente de la conjunta es el gasto real de la conjunta, no la aportación.
4. **Fórmula de gastos totales de la selección:**
   `gastos personales de los perfiles/ledgers seleccionados + suma de (gastos de cada conjunta × % del miembro seleccionado vigente en la fecha)`.
   Con un solo miembro se imputa su porcentaje; con los dos, el total una vez.
5. **Patrimonio personal:** `saldo de cuentas personales + parte en conjunta`. Las inversiones no se valoran en el MVP; las aportaciones son gasto con categoría `Inversión`. La conjunta se muestra siempre como línea separada, nunca como una cuenta personal más.
6. **Plan recurrente:** solo aplica a gastos/ingresos reales. La aportación a la conjunta es una transferencia recurrente o puntual, sin categoría de gasto.

Ejemplo 50/50: aportas 400 € y la conjunta gasta 350 €. El saldo de la conjunta son 50 €; tu parte son 25 €; tu gasto imputado es 175 €. Si se seleccionan los dos miembros, el gasto de la conjunta cuenta 350 € una sola vez.

Ejemplo 40/60: si tu porcentaje vigente es 40 %, un gasto nuevo de 350 € te imputa 140 €. Los gastos anteriores al cambio conservan el 50/50 histórico.

## 5. Backup: decisión

- Se copia **toda la base SQLite**, sin selección parcial de tablas.
- **Si no ha cambiado ningún dato desde la última copia, no se hace una copia nueva.**
- No se copian PDFs porque no se almacenan.
- Cifrado, frecuencia y retención se detallan en `02-arquitectura.md` y `04-seguridad-y-modelo-amenazas.md`.
- Retención: **7 diarios, 4 semanales y 12 mensuales**.
- Los backups viven fuera del repo y cuentan para el límite de 5 GB.

## 6. Fuera de alcance del MVP

- Autenticación, login, MFA, passkeys, sesiones de usuario, roles y permisos.
- Guardar PDFs originales, backups de PDFs o historial de documentos.
- Backup parcial por tablas o exclusión de movimientos.
- Docker, contenedores, nube, acceso remoto, VPN y publicación en internet.
- Open banking, scraping, credenciales bancarias y APIs externas.
- Importación CSV de movimientos.
- Multidivisa y tipos de cambio.
- Aplicación móvil, PWA, notificaciones y voz/chat.
- Presupuestos, fiscalidad, deudas y planificación fiscal.
- Categorización automática por reglas; las recomendaciones de catálogo usan un LLM local en loopback y requieren confirmación. No se envían datos fuera del equipo.
- OCR local en el MVP: se asume PDF con capa de texto; un PDF escaneado se rechaza con error claro. OCR queda como mejora futura si aparece un extracto escaneado.
- Plantillas de extracción guardadas por el usuario: la extracción es automática sin plantillas.
- Multiusuario real: los perfiles no son cuentas ni barreras de seguridad. Uso inicial: un único usuario de Windows con perfiles Personal y Demo.
- Adaptadores de banco con nombres o formatos concretos en el código.
- Seguimiento de inversiones por operación, rentabilidad fina e importación CSV de inversiones (el seguimiento agregado de aportado vs valor actual ya está implementado en `08-adr-inversiones.md`).
- Reconocimiento de logos o validación fuerte de institución: solo existe aviso orientativo si el nombre no aparece en el texto.
- Inversiones en cuentas conjuntas (fuera de la fase futura inicial; cuando se hagan, solo personales).

## 7. Criterios de éxito

- Un PDF de prueba o del usuario se procesa en el momento, se extraen movimientos automáticamente sin plantilla y el PDF se descarta.
- Se pueden abrir cualquier combinación de los ledgers reales sin mezclar el demo; inicialmente existen Personal y Demo.
- El dashboard muestra por separado saldo personal, parte en conjunta y gastos totales; los gastos de conjunta se reparten según el porcentaje vigente sin duplicarse.
- Las aportaciones a inversión se registran como gasto con categoría `Inversión`; en `/investments` se compara el aportado con el valor actual mediante valoraciones manuales en ledgers personales/demo.
- El porcentaje de conjunta se puede cambiar con vigencia hoy o futura sin alterar el histórico.
- La UI muestra la fecha del último import, qué instituciones están pendientes en el mes y un aviso mensual «tienes que actualizar los datos».
- La app propone categorías (por ejemplo compra comida o pagos entre particulares) con movimientos de ejemplo y el usuario decide si las crea.
- La detección de gastos recurrentes usa coincidencia de concepto/importe y nunca crea planes sin confirmación.
- Existe un backup completo cifrado de la base con retención 7/4/12, que no crea copia si no hay cambios, y una restauración probada mensualmente.
- El perfil demo se puede resetear para partir de cero.
- La app arranca solo cuando el usuario ejecuta `start.cmd` y escucha únicamente en loopback con HTTPS local.
- El uso de disco se mantiene por debajo de 5 GB.
- El repositorio público no contiene datos, PDFs, claves, certificados ni nombres de bancos.
- Cada PR pasa la mini auditoría de seguridad (`pr-security`) de datos sensibles y patrones de puerta trasera.
- Todos los tests son unitarios o de arquitectura; build con warnings como errores y formato limpio.

## 8. Preguntas abiertas que afectan al alcance

- ¿Qué pasa si borras un perfil que pertenece a una conjunta? Decidido en F5: se bloquea hasta resolver la conjunta.
- ¿Quieres un conjunto de categorías por defecto además de `Inversión`, o solo `Inversión` y el resto las creas tú?
- **¿Qué debe incluir la exportación borrado?** Decidido en F5: JSON completo sin PDFs y CSV de movimientos; borrado de perfil bloqueado si pertenece a una conjunta.
- ¿Se confirma que todos los PDFs de extractos tendrán capa de texto seleccionable? Si alguno es escaneado, se rechazará sin OCR.
