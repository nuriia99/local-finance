# 01 — Visión y alcance

> Estado: borrador v0.2 · 2026-12-24
> Producto: **Local Finance**
> Etiquetas: **[Cerrado]**, **[Propuesto]**, **[Abierto]**

## 1. Visión

Aplicación local para Windows de finanzas personales y cuentas conjuntas. Funciona sin nube, sin login y sin conexión bancaria: los movimientos entran desde PDFs de extractos y el usuario gestiona perfiles, cuentas, categorías, recurrentes, inversiones y dashboards.

Los perfiles separan datos, no usuarios. Todo vive en una única base SQLite y el acceso al equipo Windows es la frontera real de seguridad.

El repositorio es público y contiene solo código, documentación y fixtures sintéticos. El código es agnóstico de banco: no conoce nombres ni formatos concretos de ninguna entidad financiera.

## 2. Decisiones cerradas

| Tema | Decisión |
|---|---|
| Nombre | **Local Finance**; prefijo de código `LocalFinance` |
| Sistema | Solo Windows 10/11 x64 |
| Arranque | Manual mediante `start.cmd`; sin servicio, sin bandeja, sin autoarranque |
| Acceso | **Sin login, sin Identity, sin MFA, sin sesiones de usuario** |
| Perfiles | Se crean y se cambian libremente; todos los perfiles son accesibles desde la app |
| Demo | Perfil demo obligatorio, editable, con datos mock y posibilidad de importar PDFs de prueba; no se mezcla con datos reales |
| Persistencia | SQLite + EF Core; **una sola base de datos** para todos los perfiles |
| Separación | Cada dato financiero queda asignado a un perfil o a una conjunta; el demo nunca se combina con reales |
| Moneda | **EUR** únicamente; UI en español (es-ES) |
| Bancos | **Agnóstico**: el usuario crea la institución y la plantilla de extracción; no hay nombres ni lógica de banco en el código, docs ni fixtures |
| PDFs | Se leen en el momento de la subida y se descartan; **no se guarda el PDF ni en la BD ni en disco de forma persistente** |
| Backups | Copia local de datos de aplicación; PDFs nunca; alcance exacto de movimientos importados pendiente de confirmar |
| Capacidad | Máximo **5 GB** de datos de la app |
| HTTPS | Certificado local de confianza; sin HTTP expuesto |
| Tests | Solo unitarios y architecture tests; xUnit + FluentAssertions 7.x; **sin tests de integración** |
| Repo | GitHub **público**; sin datos, PDFs, claves ni nombres de bancos |
| Docker / nube | Fuera; ejecución local |

## 3. Alcance del MVP

- **Perfiles:** crear, editar, archivar y cambiar de perfil. Selector multiperfil para perfiles reales. El perfil demo existe siempre, se puede editar y admite PDFs de prueba; no se puede eliminar.
- **Bancos y cuentas:** el usuario define una institución con el nombre que quiera y crea cuentas personales o conjuntas; saldo inicial en EUR.
- **Conjunta:** cuenta compartida por dos miembros al 50/50; saldo visible aparte; gastos repartidos al 50%.
- **Importación PDF:** subida, extracción genérica, plantilla de extracción definida por el usuario, staging, revisión, deduplicación y confirmación. El PDF no se conserve tras procesarlo.
- **Categorías y reglas:** categorías propias por perfil/ledger, reglas de categorización, corrección manual y métrica de acierto de reglas.
- **Dashboard:** saldo personal, parte en conjunta, inversiones, gastos recurrentes, gastos por categoría y total de gastos de todas las cuentas.
- **Recurrentes:** planes manuales y detección de candidatos con confirmación; nunca alta automática.
- **Transferencias:** internas y aportaciones a conjunta; planificación, registro manual o importado y conciliación.
- **Inversiones:** fondos indexados/ETF en EUR; aportado frente a valor actual, con fecha de valoración.
- **Demo:** datos mock completos, editable, con PDFs de prueba para ver el flujo y usarlo en el portfolio. Nunca se mezcla con perfiles reales.
- **Backup de aplicación:** copia local de los datos de aplicación que no se recuperan reimportando PDFs. Sin PDFs. Pendiente cerrar si incluye movimientos importados.
- **Exportación y borrado de datos:** se mantiene como requisito.

## 4. Contabilidad de la conjunta — propuesta a confirmar

La conjunta es siempre de dos miembros al **50/50**.

1. **Aportación personal → conjunta:** es una **transferencia**, no ingreso ni gasto de consumo. Reduce el saldo personal y aumenta el saldo de la conjunta. No se presenta como ganancia.
2. **Saldo de la conjunta:** se muestra el total y la parte de cada miembro: `saldo conjunto × 50 %`. Esa parte se muestra en una línea aparte y se propone incluirla en el patrimonio personal.
3. **Gastos de la conjunta:** cada miembro computa el **50 %** como gasto propio. Si se seleccionan los dos miembros, se suma el **100 % una sola vez**.
4. **Fórmula de gastos totales de la selección:**
   `gastos personales de los perfiles seleccionados + suma de (gastos de cada conjunta × 50 % por miembro seleccionado)`.
   Con un solo miembro se imputa la mitad; con los dos, el total una vez.
5. **Patrimonio personal propuesto:** `saldo de cuentas personales + valor de inversiones + parte en conjunta`. La conjunta se muestra siempre como línea separada, nunca como una cuenta personal más.
6. **Aportación recurrente:** se muestra como transferencia recurrente o compromiso, no como gasto de consumo, para no duplicar el gasto cuando la conjunta lo gasta.

> Esta propuesta sustituye la decisión inicial de contar la aportación como «gasto recurrente» del perfil. Si se mantiene como gasto, habrá que excluir los gastos de la conjunta o restar la aportación en el total combinado. Pendiente de confirmación.

Ejemplo: aportas 400 € y la conjunta gasta 350 € en el período. El saldo de la conjunta son 50 €; tu parte son 25 €; tu gasto imputado es 175 €. Si se seleccionan los dos miembros, el gasto de la conjunta cuenta 350 € una sola vez.

## 5. Fuera de alcance del MVP

- Autenticación, login, MFA, passkeys, sesiones de usuario, roles y permisos.
- Guardar PDFs originales, backups de PDFs o historial de documentos.
- Backup completo de movimientos importados si se confirma que se reimportan.
- Docker, contenedores, nube, acceso remoto, VPN y publicación en internet.
- Open banking, scraping, credenciales bancarias y APIs externas.
- Importación CSV de movimientos.
- Multidivisa y tipos de cambio.
- Aplicación móvil, PWA, notificaciones y voz/chat.
- Presupuestos, fiscalidad, deudas y planificación fiscal.
- Categorización mediante modelo ML local; queda como posible mejora posterior. La métrica de acierto se mantiene para reglas.
- Multiusuario real: los perfiles no son cuentas ni barreras de seguridad.
- Adaptadores de banco con nombres o formatos concretos en el código.

## 6. Criterios de éxito

- Un PDF de prueba o del usuario se procesa en el momento, se extraen movimientos y el PDF se descarta.
- Se pueden crear y cambiar perfiles sin login y sin mezclar datos.
- El perfil demo permite importar PDFs de prueba y sirve para enseñar el producto sin datos reales.
- El dashboard muestra por separado saldo personal, parte en conjunta y gastos totales; los gastos de conjunta se reparten 50/50 sin duplicarse.
- La app arranca solo cuando el usuario ejecuta `start.cmd`, y escucha únicamente en loopback con HTTPS local.
- El uso de disco se mantiene por debajo de 5 GB.
- El repositorio público no contiene datos, PDFs, claves, certificados ni nombres de bancos.
- Todos los tests son unitarios o de arquitectura; el proyecto compila con warnings como errores y formato limpio.

## 7. Preguntas abiertas que afectan al alcance

- ¿La aportación a la conjunta es transferencia (propuesta) o gasto recurrente?
- ¿Confirmas el reparto 50/50 y que la parte de conjunta sume al patrimonio personal?
- ¿El backup de aplicación incluye movimientos importados o solo datos no reimportables?
- ¿El perfil demo puede importar cualquier PDF de prueba o se restringe a una carpeta de fixtures?
- ¿Los perfiles de pareja/madre comparten tu usuario de Windows o usan cuentas Windows distintas?
