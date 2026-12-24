# 03 — Modelo de datos

> Estado: propuesta v0.2 · 2026-12-24
> Base: SQLite + EF Core. Una sola base de datos. Sin tablas de autenticación. Sin PDFs almacenados.

## 1. Enfoque de separación: `Profile` + `Ledger`

El usuario pidió que todos los datos vivan en la misma base, pero asignados a un perfil para que no se mezclen. Para que una cuenta conjunta sea compartida sin duplicar movimientos, se separan dos conceptos:

- **`Profile`**: la persona o entidad visible en el selector (yo, pareja, madre, demo).
- **`Ledger`**: la partición técnica de datos. Todo dato financiero pertenece a un `Ledger`.

| Tipo de `Ledger` | Propietario | Uso |
|---|---|---|
| `Personal` | Un `Profile` real | Datos personales de ese perfil |
| `Joint` | Dos `Profile` reales como miembros | Cuenta conjunta compartida al 50/50 |
| `Demo` | Un `Profile` demo | Datos mock y PDFs de prueba |

Así, cada fila queda asignada a un perfil (directamente o a través de una conjunta) y no se duplican los movimientos de la conjunta entre miembros.

Reglas de selección:

- Se pueden combinar varios perfiles reales.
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

La conjunta del MVP tiene exactamente dos miembros y reparto 50/50 derivado, no configurable. Si en el futuro se quiere otro reparto, se añade un campo de porcentaje.

### 2.2 Instituciones y plantillas de extracción

No hay tabla `Bank` con bancos conocidos ni código de adaptadores. La institución es un dato del usuario.

| Entidad | Campos principales | Notas |
|---|---|---|
| `Institution` | `Id`, `LedgerId`, `Name`, `CreatedAt` | Nombre elegido por el usuario; nunca se versiona en el repo |
| `ExtractionTemplate` | `Id`, `LedgerId`, `InstitutionId?`, `Name`, `RulesJson`, `Version`, `CreatedAt`, `UpdatedAt` | Reglas de extracción del usuario; datos, no código |

- El worker no conoce instituciones ni plantillas: extrae texto/bloques/tablas de forma genérica.
- La app aplica `ExtractionTemplate` para convertir el layout en movimientos.
- Un usuario puede crear una institución llamada como quiera y una plantilla para sus PDFs; no se recompila ni se añade código por banco.

### 2.3 Cuentas e importaciones

| Entidad | Campos principales | Notas |
|---|---|---|
| `Account` | `Id`, `LedgerId`, `InstitutionId?`, `Name`, `Type`, `OpeningBalanceCents`, `IsArchived` | `Ledger.Kind` decide si es personal o conjunta |
| `ImportBatch` | `Id`, `LedgerId`, `AccountId`, `SourceSha256`, `ImportedAt`, `ExtractionTemplateId?`, `ExtractorVersion`, `Status`, `ExtractedCount` | Sin PDF, sin nombre de archivo, sin ruta |

- No existe `StoredFilePath`, `FileName`, `PdfPath` ni entidad `PdfDocument`.
- El PDF se procesa en el momento y se descarta; en la BD quedan solo movimientos extraídos, hash y metadatos mínimos.
- `SourceSha256` sirve para deduplicar reimportaciones; no permite reconstruir el PDF.

### 2.4 Movimientos y transferencias

| Entidad | Campos principales | Notas |
|---|---|---|
| `Transaction` | `Id`, `LedgerId`, `AccountId`, `ImportBatchId?`, `Date`, `ValueDate?`, `Description`, `AmountCents`, `BalanceCents?`, `Reference?`, `CategoryId?`, `CategorySource`, `Kind`, `TransferId?` | Importe con signo en céntimos |
| `Transfer` | `Id`, `Kind` (`Internal`/`JointContribution`), `Date`, `AmountCents`, `Note?`, `RecurringPlanId?` | Agrupa las dos patas del traspaso |

- `Transaction.Kind`: `Normal` o `Transfer`.
- Una transferencia son dos `Transaction` con `Kind = Transfer`, mismo `TransferId`, cuentas distintas e importe opuesto. Puede existir una sola pata importada hasta conciliar.
- `JointContribution`: pata de salida en cuenta personal y pata de entrada en cuenta conjunta.
- Las transferencias y aportaciones **no** se cuentan como ingreso ni gasto.
- `CategoryId` debe ser nulo en transferencias.

### 2.5 Categorías y reglas

| Entidad | Campos principales | Notas |
|---|---|---|
| `Category` | `Id`, `LedgerId`, `Name`, `ParentId?`, `Color?`, `SystemKey?`, `IsArchived` | Categorías propias por ledger; `SystemKey` permite agrupar entre perfiles |
| `CategorizationRule` | `Id`, `LedgerId`, `Name`, `MatchPattern`, `CategoryId`, `Priority`, `IsActive`, `MatchCount`, `ManualOverrideCount` | Reglas del mismo ledger que la categoría |
| `RuleMatchMetric` | `Id`, `LedgerId`, `RuleId`, `Period`, `Matched`, `ManualOverrides` | Métrica de acierto; no implica modelo ML |

Propuesta: categorías por ledger; en el dashboard combinado se agrupa por `SystemKey` si existe y, si no, por nombre. Si se quiere catálogo único compartido, se cambia antes de implementar.

### 2.6 Recurrentes

| Entidad | Campos principales | Notas |
|---|---|---|
| `RecurringPlan` | `Id`, `LedgerId`, `Kind` (`Expense`/`Income`/`Transfer`), `Name`, `AmountCents`, `Cadence`, `DayOfMonth`, `NextDueDate`, `FromAccountId?`, `ToAccountId?`, `CategoryId?`, `IsJointContribution`, `IsActive`, `StartDate`, `EndDate?` | Plan esperado; no crea movimientos reales por sí solo |
| `RecurringCandidate` | Derivado, no persistido necesariamente | Se calcula desde movimientos y el usuario confirma o descarta |

- Los candidatos se calculan por repetición de importe/concepto/cadencia; nunca se convierten en plan ni en movimiento sin confirmación.
- Una aportación recurrente a conjunta es `RecurringPlan.Kind = Transfer` con `IsJointContribution = true` y origen en el ledger personal del miembro.
- El plan se concilia con movimientos reales manuales o importados. Si no hay importación, el usuario registra el movimiento a mano.

### 2.7 Inversiones

| Entidad | Campos principales | Notas |
|---|---|---|
| `Investment` | `Id`, `LedgerId`, `Name`, `Type`, `IsArchived` | Propuesta: fondos indexados/ETF personales |
| `InvestmentValuation` | `Id`, `LedgerId`, `InvestmentId`, `ValuationDate`, `ContributedCents`, `CurrentValueCents`, `Note?` | Snapshot aportado vs valor actual |

No hay operaciones de compra/venta ni rentabilidad ponderada en el MVP. Si aparece, se añade un libro de operaciones.

### 2.8 Entidades que NO existen

- `User`, `Role`, `UserClaim`, `UserLogin`, `UserToken`: no hay login.
- `Session` de usuario: no hay sesión autenticada.
- `PdfDocument`, `PdfFile`, `StoredFilePath`: el PDF no se guarda.
- `Bank` con catálogo de bancos: solo `Institution` definida por el usuario.
- `ExternalApiCredential`, `BankConnection`: no hay open banking ni scraping.
- Tablas de backup: el backup es un archivo de aplicación, no una tabla.

## 3. Relaciones

```
Profile 1 ── 0..1 Ledger (Personal/Demo)
Profile N ── N Ledger (Joint)  vía JointMember (2 miembros por conjunta en MVP)
Ledger 1 ── N Account
Ledger 1 ── N Institution
Ledger 1 ── N ExtractionTemplate
Ledger 1 ── N Category
Ledger 1 ── N CategorizationRule
Ledger 1 ── N ImportBatch
Ledger 1 ── N RecurringPlan
Ledger 1 ── N Investment
Institution 1 ── N Account
Institution 1 ── N ExtractionTemplate
Account 1 ── N Transaction
ImportBatch 0..1 ── N Transaction
Transfer 1 ── 2 Transaction (Kind = Transfer)
RecurringPlan 0..1 ── N Transfer
Category 1 ── N Transaction (solo Kind = Normal)
Category 1 ── N CategorizationRule
Investment 1 ── N InvestmentValuation
```

## 4. Contabilidad de la conjunta al 50/50

Ejemplo: perfil «yo» aporta 400 €/mes a una conjunta. La conjunta gasta 350 € en supermercado.

| Hecho | Tipo | Saldo personal | Saldo conjunta | Gasto imputado a «yo» |
|---|---|---|---|---|
| Aportación 400 € | Transferencia `JointContribution` | −400 € | +400 € | 0 € |
| Gasto conjunto 350 € | Gasto normal en ledger `Joint` | 0 € | −350 € | +175 € |

- Saldo de la conjunta: 50 €.
- Parte de «yo» en la conjunta: 25 € (50 %), mostrada como línea aparte.
- Gasto de «yo» en el período: 175 € por la conjunta, más sus gastos personales.
- Si se seleccionan «yo» y «pareja»: la conjunta cuenta 350 € una sola vez; la parte en conjunta suma 50 € una sola vez.
- Patrimonio personal propuesto: cuentas personales + inversiones + parte en conjunta.
- Si el usuario quiere que la aportación aparezca en «gastos recurrentes», se muestra en una lista de **compromisos/transferencias recurrentes**, separada del gasto de consumo. Pendiente de confirmar.

## 5. Invariantes

1. Todo dato financiero (`Account`, `Transaction`, `ImportBatch`, `Institution`, `ExtractionTemplate`, `Category`, `CategorizationRule`, `RecurringPlan`, `Investment`, `InvestmentValuation`) tiene un `LedgerId` válido.
2. `Account.LedgerId`, `Transaction.LedgerId` y `Transaction.Account.LedgerId` deben coincidir.
3. `Category.LedgerId`, `RecurringPlan.LedgerId` y `ImportBatch.LedgerId` deben coincidir con el ledger de sus referencias.
4. Todo `Ledger` `Personal` o `Demo` tiene exactamente un `Profile` propietario. Un `Ledger` `Joint` no tiene `OwnerProfileId`.
5. Un `Ledger` `Demo` solo puede pertenecer al perfil demo. Un perfil real no puede acceder a un ledger demo.
6. Un `Ledger` `Joint` solo admite miembros reales, exactamente dos en el MVP. El perfil demo no puede ser miembro.
7. No se pueden crear transferencias entre un ledger demo y cualquier ledger real.
8. Una selección multiperfil es válida si todos los perfiles son reales, o si es exactamente el perfil demo. Nunca mezcla.
9. Los gastos de una conjunta se reparten 50/50 entre sus miembros; una selección con los dos miembros los cuenta una sola vez.
10. Las transferencias y aportaciones no son ingreso ni gasto de consumo. No llevan categoría.
11. El saldo de la conjunta no es una cuenta personal: se muestra aparte. La parte de cada miembro es el 50 % y puede sumarse al patrimonio personal como línea separada.
12. Los importes se guardan en céntimos enteros y moneda fija EUR. No hay campo de moneda variable.
13. El perfil demo siempre existe y no se elimina. Es editable, puede importar PDFs de prueba y nunca se mezcla con reales.
14. El PDF no se persiste: no hay ruta, nombre de archivo ni blob en la BD. Solo hash y metadatos de importación.
15. Cualquier plantilla de extracción es dato del usuario; el código no contiene nombres ni reglas de bancos concretos.
16. El borrado de un perfil real no puede dejar huérfanos: se propone archivar; el borrado físico exige decisión explícita y elimina o reasigna sus datos. Pendiente.

## 6. Índices y restricciones propuestos

- `Transaction(LedgerId, Date)` para dashboards.
- `Transaction(AccountId, Date)` para extractos y conciliación.
- `Transaction(TransferId)` y `Transfer(RecurringPlanId)`.
- `ImportBatch(LedgerId, SourceSha256)` único para evitar reimportar el mismo PDF en el mismo ledger.
- `Account(LedgerId, IsArchived)`.
- `Institution(LedgerId, Name)` único.
- `ExtractionTemplate(LedgerId, Name, Version)`.
- `Category(LedgerId, Name)` único.
- `CategorizationRule(LedgerId, Priority)`.
- `RecurringPlan(LedgerId, IsActive, NextDueDate)`.
- `InvestmentValuation(InvestmentId, ValuationDate)`.

La huella de deduplicación de movimientos se decidirá con las plantillas del usuario: referencia bancaria si aparece; si no, combinación de cuenta, fecha, importe y descripción normalizada, con revisión manual en caso de colisión.

## 7. Backup de datos de aplicación

- El PDF no entra en ningún backup porque no se almacena.
- Propuesta: backup local de datos de aplicación (perfiles, ledgers, cuentas, categorías, reglas, plantillas, recurrentes, inversiones y configuración).
- Pendiente decidir si incluye `Transaction` e `ImportBatch`. Si se excluyen, se reimportan los PDFs; si se incluyen, el backup es más completo pero contiene movimientos.
- Cifrado, frecuencia y retención del backup quedan pendientes de decisión.
- El backup no es el repositorio: los datos de usuario nunca se suben a GitHub.

## 8. Límite de 5 GB

- La app mide el tamaño de la base, backups locales, logs y temporales.
- Al acercarse al límite, avisa y bloquea nuevas importaciones o exige limpiar logs/backups/histórico.
- No hay PDFs almacenados que consuman cuota.
- La base y los backups viven fuera del repo.

## 9. Puntos abiertos del modelo

- ¿Aportación a conjunta como transferencia o gasto recurrente?
- ¿La parte de conjunta (50 %) suma al patrimonio personal?
- ¿El backup incluye movimientos importados o solo datos no reimportables?
- ¿Categorías por ledger o catálogo compartido?
- ¿Borrado/archivado de perfiles y qué pasa con sus datos?
- ¿Cómo se define la plantilla de extracción: reglas, mapeo de columnas o ambas?
- ¿Inversiones solo personales o también en conjunta?
- ¿Se permite más de dos miembros en una conjunta en el futuro?
