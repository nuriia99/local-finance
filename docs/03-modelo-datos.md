# 03 — Modelo de datos

> Estado: propuesta v0.4 · 2026-12-24
> Base: SQLite + EF Core. Una sola base de datos. Sin tablas de autenticación. Sin PDFs almacenados.

## 1. Enfoque de separación: `Profile` + `Ledger`

El usuario pidió que todos los datos vivan en la misma base, pero asignados a un perfil para que no se mezclen. Para que una cuenta conjunta sea compartida sin duplicar movimientos, se separan dos conceptos:

- **`Profile`**: la persona visible en el selector. Inicialmente **Personal** y **Demo**; la arquitectura admite más si hiciera falta.
- **`Ledger`**: la partición técnica de datos. Todo dato financiero pertenece a un `Ledger`.

| Tipo de `Ledger` | Propietario | Uso |
|---|---|---|
| `Personal` | Un `Profile` real | Datos personales; puede haber varios por perfil |
| `Joint` | Dos `Profile` reales como miembros | Cuenta conjunta compartida con reparto editable; por defecto 50/50 |
| `Demo` | Un `Profile` demo | Datos mock y PDFs de prueba |

Se pueden crear más perfiles y ledgers personales si hace falta, aunque el uso inicial es un único usuario Windows con **Personal** y **Demo**. Cada conjunta tiene exactamente dos miembros reales y un reparto por porcentaje editable (por defecto 50/50; puede ser 40/60, etc.) con histórico por fecha. El demo solo se consulta solo; nunca se mezcla con reales.

Reglas de selección:

- Se puede abrir cualquier conjunto no vacío de ledgers reales.
- El perfil demo solo se selecciona solo; nunca se mezcla con reales.
- Una conjunta se incluye en la selección si alguno de sus miembros está seleccionado; se agrega una sola vez.
- El demo no puede ser miembro de una conjunta ni transferir a/desde ella.
- El demo puede importar PDFs de prueba, pero no datos reales.

## 2. Entidades

### 2.1 Perfiles y particiones

| Entidad | Campos principales | Notas |
|---|---|---|
| `Profile` | `Id`, `Name`, `Kind` (`Real`/`Demo`), `IsArchived`, `CreatedAt` | El demo es obligatorio y no se elimina |
| `Ledger` | `Id`, `Kind` (`Personal`/`Joint`/`Demo`), `Name`, `OwnerProfileId?`, `CreatedAt` | `OwnerProfileId` solo para `Personal`/`Demo` |
| `JointMember` | `LedgerId`, `ProfileId`, `JoinedAt` | Solo perfiles reales; exactamente dos en el MVP |
| `JointShare` | `Id`, `LedgerId`, `ProfileId`, `ShareBasisPoints`, `ValidFrom`, `CreatedAt` | Histórico de porcentajes; `10000` = 100 % |

- Un `Profile` real puede tener uno o varios `Ledger` `Personal`.
- El perfil demo tiene exactamente un `Ledger` `Demo`.
- `JointShare.ShareBasisPoints` va de 1 a 9999; para cada fecha, los dos miembros deben sumar exactamente 10000.
- Al crear la conjunta se inserta 5000/5000 con `ValidFrom` = fecha de alta.
- Al cambiar el reparto se insertan dos filas nuevas para ambos miembros con la misma `ValidFrom` (fecha de vigencia) y suma 10000. El histórico no se modifica.
- El porcentaje vigente de una fecha es el último `ValidFrom <= fecha`; el porcentaje actual usa la fecha de hoy.

### 2.2 Instituciones y extracción automática

No hay tabla `Bank` con bancos conocidos, ni código de adaptadores, ni plantillas de extracción. La institución es solo una etiqueta del usuario.

| Entidad | Campos principales | Notas |
|---|---|---|
| `Institution` | `Id`, `LedgerId`, `Name`, `CreatedAt` | Nombre elegido por el usuario; nunca se versiona en el repo |

- El worker no conoce instituciones: extrae texto/bloques/tablas de forma genérica.
- La app detecta automáticamente la tabla de movimientos y sus columnas (fecha, concepto, importe, saldo) por cabeceras y formato.
- No se guarda ninguna configuración de extracción por institución ni plantilla. El staging permite revisar, editar, quitar o añadir filas antes de confirmar; los formatos de fecha y importe habituales se detectan sin código por banco.
- Cabeceras reconocidas: fecha, concepto/descripción/detalle/movimiento, importe/monto/cantidad y saldo/balance; admite dos columnas de fecha y descripciones entre columnas.
- Fechas admitidas: `dd/mm/aaaa`, `dd-mm-aa`, `dd.mm.aaaa`, `aaaa/mm/dd`, `aaaa-mm-dd` y mes abreviado (`dd MMM aaaa`). Importes admitidos: separadores español e inglés, signo delante o detrás, paréntesis para negativos y símbolos/códigos de moneda.
- Si la confianza es baja, el import se marca para revisión; no se crea una plantilla.
- El logo y la cabecera del banco se ignoran. La comprobación de que el PDF corresponde a la institución es orientativa: se busca el nombre de la institución en el texto del PDF y, si no aparece, el staging muestra un aviso no bloqueante. No se guardan logos ni datos del PDF.
- No hay OCR en el MVP: se asume PDF con capa de texto. Un PDF escaneado se rechaza con error claro.

### 2.3 Cuentas e importaciones

| Entidad | Campos principales | Notas |
|---|---|---|
| `Account` | `Id`, `LedgerId`, `InstitutionId?`, `Name`, `Type`, `OpeningBalanceCents`, `IsArchived` | `Ledger.Kind` decide si es personal o conjunta |
| `ImportBatch` | `Id`, `LedgerId`, `AccountId`, `InstitutionId`, `SourceSha256`, `ImportedAt`, `ExtractorVersion`, `Status`, `ExtractedCount` | Sin PDF, sin nombre de archivo, sin ruta, sin plantilla |

- No existe `StoredFilePath`, `FileName`, `PdfPath` ni entidad `PdfDocument`.
- El PDF se procesa en el momento y se descarta; en la BD quedan solo movimientos extraídos, hash y metadatos mínimos.
- `SourceSha256` sirve para deduplicar reimportaciones; no permite reconstruir el PDF.
- `ImportBatch.InstitutionId` debe coincidir con la institución de la cuenta; se guarda para el histórico de actualizaciones.

**Última actualización y pendientes:**

- La cadencia es **mensual fija** (mes natural), no configurable.
- Última actualización global = máximo `ImportedAt` con `Status = Completed`.
- Última actualización por institución = máximo `ImportedAt` con `Status = Completed`.
- Institución al día = tiene importación completada en el mes natural actual.
- Institución pendiente = tiene cuentas activas y no tiene importación completada en el mes actual (o nunca importó).
- Si hay alguna institución activa pendiente, la UI muestra el aviso «Tienes que actualizar los datos» y la lista de pendientes.
- Se puede desglosar por cuenta porque un extracto puede cubrir solo una cuenta.

### 2.4 Movimientos y transferencias

| Entidad | Campos principales | Notas |
|---|---|---|
| `Transaction` | `Id`, `LedgerId`, `AccountId`, `ImportBatchId?`, `Date`, `ValueDate?`, `Description`, `AmountCents`, `BalanceCents?`, `Reference?`, `CategoryId?`, `CategorySource`, `AppliedRuleId?`, `Kind`, `TransferId?` | Importe con signo en céntimos; `CategorySource` (`None`/`Manual`/`Rule`) permite medir cambios manuales sobre reglas |
| `Transfer` | `Id`, `Kind` (`Internal`/`JointContribution`), `Date`, `AmountCents`, `Note?`, `RecurringPlanId?` | Agrupa las dos patas del traspaso |

- `Transaction.Kind`: `Normal` o `Transfer`.
- Una transferencia son dos `Transaction` con `Kind = Transfer`, mismo `TransferId`, cuentas distintas e importe opuesto. Puede existir una sola pata importada hasta conciliar.
- `JointContribution`: pata de salida en cuenta personal y pata de entrada en cuenta conjunta.
- Las transferencias y aportaciones **no** se cuentan como ingreso ni gasto.
- `CategoryId` debe ser nulo en transferencias.
- La aportación a conjunta **no** es un `RecurringPlan.Kind = Expense`; si es periódica, es un plan `Transfer` sin gasto.

### 2.5 Categorías y reglas

| Entidad | Campos principales | Notas |
|---|---|---|
| `Category` | `Id`, `LedgerId`, `Name`, `ParentId?`, `Color?`, `SystemKey?`, `IsArchived` | Categorías propias por ledger; `SystemKey` permite agrupar entre perfiles |
| `CategorizationRule` | `Id`, `LedgerId`, `Name`, `MatchPattern`, `CategoryId`, `Priority`, `IsActive`, `MatchCount`, `ManualOverrideCount` | Reglas del mismo ledger que la categoría |
| `RuleMatchMetric` | `Id`, `LedgerId`, `RuleId`, `Period`, `Matched`, `ManualOverrides` | Métrica de acierto; no implica modelo ML |

Categorías por ledger (confirmado). En el dashboard combinado se agrupa por `SystemKey` si existe y, si no, por nombre. Cada ledger nuevo incluye al menos la categoría por defecto `Inversión` para registrar aportaciones como gasto normal.

- Las reglas activas se evalúan por prioridad ascendente; el patrón se compara sin distinguir mayúsculas ni acentos.
- Se aplican a movimientos normales sin categoría: al registrar un gasto/ingreso sin categoría, al confirmar una importación PDF y al pulsar «Aplicar reglas».
- Cada acierto incrementa `MatchCount` y `RuleMatchMetric(Period, Matched)` con periodo `yyyy-MM`; si un movimiento asignado por regla se cambia manualmente, se incrementa `ManualOverrideCount` y `ManualOverrides`.
- El porcentaje de acierto mostrado es `aciertos / (aciertos + cambios manuales)`.

### 2.6 Recurrentes

| Entidad | Campos principales | Notas |
|---|---|---|
| `RecurringPlan` | `Id`, `LedgerId`, `Kind` (`Expense`/`Income`/`Transfer`), `Name`, `AmountCents`, `Cadence`, `DayOfMonth`, `NextDueDate`, `FromAccountId?`, `ToAccountId?`, `CategoryId?`, `IsJointContribution`, `IsActive`, `StartDate`, `EndDate?` | Plan esperado; no crea movimientos reales por sí solo |
| `RecurringCandidate` | Derivado, no persistido necesariamente | Se calcula desde movimientos y el usuario confirma o descarta |

- **Criterios de candidato a gasto recurrente (MVP, mensual):**
  - mismo ledger y misma cuenta;
  - al menos 3 ocurrencias completadas;
  - mismo signo de gasto (importe negativo);
  - intervalos entre 25 y 35 días;
  - la coincidencia se cumple si **(mismo concepto + importe similar) o (concepto similar + mismo importe)**:
    - mismo concepto = descripción normalizada igual;
    - concepto similar = al menos un token significativo en común o similitud alta tras normalizar;
    - mismo importe = mismo importe en céntimos;
    - importe similar = diferencia ≤ 10 % del importe mediano de las ocurrencias;
  - se excluyen transferencias, aportaciones a conjunta, devoluciones y movimientos ya vinculados a un plan activo.
- Los candidatos se muestran con sus ocurrencias y el usuario confirma o descarta; nunca se convierten en plan ni en movimiento automáticamente. Otros periodos (semanal, trimestral, anual) se crean a mano en el MVP.
- La conciliación de un plan activo busca un movimiento real en la cuenta de origen dentro del mes de `NextDueDate` que cumpla la misma regla de concepto/importe; el plan se muestra como conciliado o pendiente y nunca suma gasto por sí mismo.
- Una aportación recurrente a conjunta es `RecurringPlan.Kind = Transfer` con `IsJointContribution = true` y origen en el ledger personal del miembro.
- El **gasto recurrente** de una conjunta es un gasto real de la conjunta; se imputa a cada miembro según su porcentaje vigente en la fecha del gasto.
- El plan se concilia con movimientos reales manuales o importados. Si no hay importación, el usuario registra el movimiento a mano.

### 2.7 Recomendaciones de categorías (derivadas, no persistidas)

No hay una tabla de sugerencias: se calculan bajo demanda y se muestran en la UI.

- Ventana analizada: últimos 6 meses o 500 movimientos, lo que ocurra primero.
- Las propuestas las genera un **LLM local** configurado en loopback (`LocalFinance:Llm:Endpoint` y `LocalFinance:Llm:Model`); nunca se envían movimientos fuera del equipo.
- La app prepara una lista JSON con `transactionId`, `ledgerId`, fecha, concepto e importe; el modelo devuelve propuestas de nombre, motivo y transacciones de ejemplo.
- La app valida que el ledger existe, que el nombre es válido, que no duplica una categoría existente y que todos los `transactionId` pertenecen al mismo ledger y a movimientos candidatos.
- `CategorySuggestion` (DTO): nombre propuesto, motivo y movimientos de ejemplo con fecha, concepto e importe.
- El usuario acepta, renombra o descarta. Al aceptar, se crea la categoría en su ledger y se asignan los movimientos de ejemplo. Nunca se crea ni asigna nada automáticamente.
- Si el LLM local no está configurado o falla, la UI muestra el error y no inventa sugerencias en código.

### 2.8 Inversiones

| Entidad | Campos principales | Notas |
|---|---|---|
| `Investment` | `Id`, `LedgerId`, `Kind` (`Fund`/`Stock`/`Deposit`/`Crypto`/`Pension`/`Other`), `Name`, `CreatedAt` | Solo ledgers `Personal` o `Demo`; nombre único por ledger |
| `InvestmentValuation` | `Id`, `InvestmentId`, `Date`, `ValueCents`, `CreatedAt` | Valoración manual; fecha no futura y valor no negativo |

- Una aportación a inversión se sigue registrando como **gasto normal** con categoría `Inversión`.
- **Aportado** = suma de gastos normales (importe negativo) con categoría `Inversión` del ledger.
- **Valor actual** = última valoración por fecha de cada inversión (desempate por `CreatedAt`); el total del ledger suma las últimas valoraciones.
- **Diferencia** = valor actual − aportado.
- Las inversiones siguen al ledger: borrar perfil/ledger las elimina por cascada; el backup, la exportación JSON y el reset demo las incluyen. Decisión completa en `08-adr-inversiones.md`.

### 2.9 Entidades que NO existen

- `User`, `Role`, `UserClaim`, `UserLogin`, `UserToken`: no hay login.
- `Session` de usuario: no hay sesión autenticada.
- `PdfDocument`, `PdfFile`, `StoredFilePath`: el PDF no se guarda.
- `Bank` con catálogo de bancos: solo `Institution` definida por el usuario.
- `ExtractionTemplate` o cualquier plantilla de extracción: el motor detecta la tabla y las columnas automáticamente.
- `ExternalApiCredential`, `BankConnection`: no hay open banking ni scraping.
- Tablas de backup: el backup es un fichero cifrado de la base completa, no una tabla.

## 3. Relaciones

```
Profile 1 ── 1..N Ledger (Personal)
Profile 1 ── 1 Ledger (Demo)
Profile N ── N Ledger (Joint)  vía JointMember (2 miembros por conjunta en MVP)
Ledger 1 ── N JointShare
Profile 1 ── N JointShare  (histórico de porcentaje por ledger conjunto)
Ledger 1 ── N Account
Ledger 1 ── N Institution
Ledger 1 ── N Category
Ledger 1 ── N CategorizationRule
Ledger 1 ── N ImportBatch
Ledger 1 ── N RecurringPlan
Ledger 1 ── N Investment
Investment 1 ── N InvestmentValuation
Institution 1 ── N Account
Institution 1 ── N ImportBatch
Account 1 ── N Transaction
ImportBatch 0..1 ── N Transaction
Transfer 1 ── 2 Transaction (Kind = Transfer)
RecurringPlan 0..1 ── N Transfer
Category 1 ── N Transaction (solo Kind = Normal)
Category 1 ── N CategorizationRule
```

## 4. Contabilidad de la conjunta con porcentaje editable

El reparto por defecto es 50/50 y se puede cambiar (por ejemplo, 40/60) con fecha de vigencia **hoy o futura**; nunca se aplica al pasado. Los gastos y saldos anteriores conservan el porcentaje histórico; los nuevos usan el porcentaje vigente.

Ejemplo 50/50: perfil «yo» aporta 400 €/mes a una conjunta. La conjunta gasta 350 € en supermercado.

| Hecho | Tipo | Saldo personal | Saldo conjunta | Gasto imputado a «yo» |
|---|---|---|---|---|
| Aportación 400 € | Transferencia `JointContribution` | −400 € | +400 € | 0 € |
| Gasto conjunto 350 € | Gasto normal en ledger `Joint` | 0 € | −350 € | +175 € |

- Saldo de la conjunta: 50 €.
- Parte de «yo» en la conjunta: `50 € × 50 % = 25 €`, mostrada como línea aparte.
- Gasto de «yo» en el período: `350 € × 50 % = 175 €`, más sus gastos personales.
- Si se seleccionan «yo» y «pareja»: la conjunta cuenta 350 € una sola vez; la parte en conjunta suma 50 € una sola vez.
- Patrimonio personal: cuentas personales + parte en conjunta. Las inversiones no se valoran en el MVP; sus aportaciones son gasto con categoría `Inversión`.
- La aportación no es gasto recurrente. El gasto recurrente es el gasto real de la conjunta, repartido según el porcentaje vigente.

Ejemplo 40/60: si el porcentaje vigente de «yo» es 40 %, un gasto nuevo de 350 € imputa `350 × 40 % = 140 €`. Un gasto anterior al cambio conserva el 50 % histórico.

## 5. Invariantes

1. Todo dato financiero (`Account`, `Transaction`, `ImportBatch`, `Institution`, `Category`, `CategorizationRule`, `RecurringPlan`) tiene un `LedgerId` válido.
2. `Account.LedgerId`, `Transaction.LedgerId` y `Transaction.Account.LedgerId` deben coincidir.
3. `Category.LedgerId`, `RecurringPlan.LedgerId` y `ImportBatch.LedgerId` deben coincidir con el ledger de sus referencias.
4. Todo `Ledger` `Personal` o `Demo` tiene exactamente un `Profile` propietario. Un `Ledger` `Joint` no tiene `OwnerProfileId`.
5. Un `Profile` real puede tener varios `Ledger` `Personal`; el demo tiene exactamente un `Ledger` `Demo`.
6. Un `Ledger` `Joint` solo admite miembros reales, exactamente dos en el MVP. El perfil demo no puede ser miembro.
7. No se pueden crear transferencias entre un ledger demo y cualquier ledger real.
8. Una selección es válida si contiene solo ledgers reales, o si es exactamente el ledger demo. Nunca mezcla.
9. Los gastos de una conjunta se reparten según el porcentaje vigente en la fecha del gasto; una selección con los dos miembros los cuenta una sola vez.
10. Las transferencias y aportaciones no son ingreso ni gasto de consumo. No llevan categoría.
11. El saldo de la conjunta no es una cuenta personal: se muestra aparte. La parte de cada miembro es `saldo × porcentaje vigente` y se suma al patrimonio personal como línea separada.
12. Los importes se guardan en céntimos enteros y moneda fija EUR. No hay campo de moneda variable.
13. El perfil demo siempre existe y no se elimina. Es editable, puede importar PDFs de prueba y nunca se mezcla con reales.
14. El PDF no se persiste: no hay ruta, nombre de archivo ni blob en la BD. Solo hash y metadatos de importación.
15. No se persiste ninguna plantilla de extracción: el motor automático trabaja con el layout del PDF y el staging se revisa por importación. El código no contiene nombres ni reglas de bancos concretos.
16. `ImportBatch.InstitutionId` debe coincidir con la institución de la cuenta y se usa para calcular última actualización y pendientes.
17. El borrado físico de un perfil real elimina todos sus datos relacionados: ledgers personales, cuentas, movimientos, importaciones, categorías, reglas y planes recurrentes. Si el perfil es miembro de una conjunta, el borrado se bloquea hasta resolver la conjunta.
18. Para cada conjunta y fecha, los porcentajes de sus dos miembros deben existir y sumar exactamente 10000 basis points. Un miembro debe tener entre 1 y 9999.
19. Un cambio de porcentaje se registra como nuevo `JointShare` con `ValidFrom` igual a hoy o una fecha futura; no se modifica el histórico anterior ni se permiten fechas pasadas.
20. El reset del perfil demo elimina sus datos y los vuelve a sembrar desde cero; no afecta a ledgers reales.
21. Las recomendaciones de categorías son derivadas: no se persisten como entidad ni crean/asignan categorías sin confirmación del usuario.

## 6. Índices y restricciones propuestos

- `Transaction(LedgerId, Date)` para dashboards.
- `Transaction(AccountId, Date)` para extractos y conciliación.
- `Transaction(TransferId)` y `Transfer(RecurringPlanId)`.
- `ImportBatch(LedgerId, SourceSha256)` único para evitar reimportar el mismo PDF en el mismo ledger.
- `ImportBatch(InstitutionId, ImportedAt)` para estado de actualización.
- `JointShare(LedgerId, ProfileId, ValidFrom)` único y `JointShare(LedgerId, ValidFrom)` para resolver el porcentaje vigente.
- `Account(LedgerId, IsArchived)`.
- `Institution(LedgerId, Name)` único.
- `Category(LedgerId, Name)` único.
- `CategorizationRule(LedgerId, Priority)`.
- `RecurringPlan(LedgerId, IsActive, NextDueDate)`.

La huella de deduplicación de movimientos se decidirá con la extracción automática: referencia bancaria si aparece; si no, combinación de cuenta, fecha, importe y descripción normalizada, con revisión manual en caso de colisión.

## 7. Backup de la base completa

- Se copia **toda la base SQLite**, no un subconjunto de tablas.
- El PDF no entra en el backup porque no se almacena.
- Se comprime y se cifra; la copia incluye perfiles, ledgers, porcentajes históricos, instituciones, cuentas, movimientos, categorías, reglas, recurrentes, inversiones, valoraciones y configuración.
- **Si `DataVersion` no cambió desde el último backup válido, no se crea copia.** El estado de la última copia se guarda fuera de la BD. `DataVersion` se incrementa con triggers de SQLite en cada escritura de datos.
- Frecuencia: al arrancar si la última copia tiene más de 24 h, tras importación con límite de una por hora, y manual; siempre con la comprobación de cambios.
- Retención: 7 diarios / 4 semanales / 12 mensuales.
- Cifrado y clave: AES-256-GCM con clave maestra aleatoria protegida con DPAPI; sin frase de recuperación offline (si se pierde el perfil de Windows, el backup no se puede descifrar). El detalle está en `02-arquitectura.md`.
- Restauración: se descifra, se valida y se sustituye la BD con la app en estado seguro; se conserva la BD actual como `.pre-restore` hasta confirmar. Prueba manual mensual.
- El backup no es el repositorio: los datos de usuario nunca se suben a GitHub.

## 8. Límite de 5 GB

- La app mide el tamaño del directorio de datos: base SQLite, backups, claves, estado y temporales.
- Al llegar al 90 % avisa en dashboard y backup; al alcanzar el 100 % bloquea nuevas importaciones PDF y backups nuevos hasta liberar espacio.
- No hay PDFs almacenados que consuman cuota.
- La base y los backups viven fuera del repo.

## 9. Exportación y borrado

- **Exportación JSON completa** de todos los datos de la app sin PDFs: perfiles, ledgers, conjuntas y porcentajes, instituciones, cuentas, categorías, movimientos, lotes de importación, planes recurrentes, reglas y métricas.
- **Exportación CSV de movimientos** con fecha, ledger, cuenta, concepto, importe, tipo y categoría.
- Las exportaciones se descargan desde el navegador a la carpeta que elija el usuario, no se cifran y nunca se versionan en el repo.
- El borrado de perfil real elimina sus datos; si pertenece a una conjunta, se bloquea.

## 10. Puntos abiertos del modelo

- ¿Qué categorías por defecto además de `Inversión`?
- ¿Se confirma que todos los PDFs tendrán capa de texto? Sin OCR, un PDF escaneado se rechaza.
- ¿Se permite más de dos miembros en una conjunta en el futuro?
