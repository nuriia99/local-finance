# 04 — Seguridad y modelo de amenazas

> Estado: borrador v0.2 · 2026-12-24
> Cambios: repo público; sin login; sin almacenamiento de PDFs; parser agnóstico; backup local de datos de aplicación (alcance pendiente).

## 1. Modelo de seguridad

- **No hay autenticación de usuario.** No hay Identity, contraseñas, passkeys, TOTP, lockout ni sesiones de usuario.
- **Los perfiles no son control de acceso.** Son particiones de datos para no mezclar información; cualquiera que use tu sesión de Windows puede ver todos los perfiles.
- **La frontera real es tu cuenta de Windows** y el disco cifrado. La app no protege frente a alguien que ya tiene tu sesión abierta o acceso a tus archivos.
- **El repositorio es público** y contiene solo código, documentación y fixtures sintéticos. Nunca datos, PDFs, backups, certificados, claves ni nombres de instituciones financieras.
- **El código es agnóstico de banco.** El nombre de la institución y la plantilla de extracción son datos del usuario que viven en SQLite, fuera del repo.
- **El PDF no se guarda.** Se lee en el momento de la subida, se extrae la información y se descarta.
- **Hay backup local de datos de aplicación.** No incluye PDFs porque no se almacenan. Falta cerrar si incluye movimientos importados; el cifrado y la retención están pendientes.

Se eliminan por decisión explícita: login, MFA, passkeys, cookies de sesión de usuario, rate limiting de login y auditoría de acceso.

Se mantienen:

- HTTPS local con certificado de confianza.
- Escucha solo en loopback.
- Protección CSRF/antiforgery y cabeceras de seguridad.
- Aislamiento lógico demo/real y tests de la regla.
- PDF como entrada no confiable y worker aislado.
- Logs sin PII.
- Exportación/borrado (pendiente confirmar alcance).
- Backup local de datos de aplicación sin PDFs.

## 2. Activos a proteger

| Activo | Ubicación | Sensibilidad |
|---|---|---|
| Base SQLite | `%LOCALAPPDATA%\LocalFinance\localfinance.db` | Alta: movimientos, saldos, categorías, nombres de instituciones, notas |
| Backup de aplicación | Carpeta local elegida | Alta: copia de datos de configuración y, según alcance, movimientos |
| PDFs | Solo en memoria o temporal efímero durante la importación | Alta mientras se procesa; no debe persistir |
| Logs | Carpeta local | Media: no deben contener PII ni importes |
| Certificado y clave privada | Almacén de certificados de Windows | Media-alta: suplantación local |
| Código y fixtures | Repositorio GitHub público | Público; sin datos reales ni nombres de bancos |
| Exportaciones | Carpeta elegida por el usuario | Alta: fuera del control de la app |

## 3. Supuestos

1. Windows 10/11 x64, un único usuario de confianza usando la app.
2. El disco está cifrado (BitLocker) o el equipo no sale de un entorno controlado.
3. No hay exposición a LAN ni internet; Kestrel solo escucha en loopback.
4. No hay otros usuarios ni procesos no confiables en la misma sesión de Windows.
5. Los PDFs vienen del usuario o del banco, pero se tratan como entrada no confiable.
6. El repositorio no contiene datos reales, PDFs, claves, certificados ni nombres de bancos.
7. El usuario acepta que no hay autenticación y que los perfiles no protegen de otros usuarios de Windows.

Si el perfil de la pareja o de la madre se usa desde el mismo usuario de Windows, esa persona puede ver todos los demás perfiles. Si se necesita privacidad entre personas, hacen falta cuentas Windows distintas o volver a introducir autenticación; no es el caso decidido.

## 4. Amenazas y mitigaciones

| Amenaza | Riesgo | Mitigación |
|---|---|---|
| Acceso físico al equipo | Lectura de datos y backup | BitLocker, bloqueo de pantalla, ACL de la carpeta de datos |
| Otro usuario de Windows | Acceso a la BD si comparte cuenta | Cuenta Windows separada; ACL solo para el usuario de la app |
| Página web maliciosa en el navegador | POST/GET a `localhost` para modificar o borrar datos | Antiforgery en formularios, SameSite estricto, validación de `Origin`/`Referer`, CSP, sin CORS abierto |
| PDF malicioso o corrupto | Cuelgue, consumo de memoria, explotación del parser | Worker separado, tamaño máximo, timeout, límite de memoria, sin red, sin acceso a BD, salida JSON validada |
| Fuga del PDF procesado | Persistencia accidental | Sin guardado en BD ni carpeta; temporal efímero borrado; sin nombre original en BD |
| Path traversal | Escritura/lectura fuera de carpeta | No usar nombres originales; sin escritura persistente de PDFs |
| XSS en vistas Razor | Ejecución de script en la app local | Codificación Razor, CSP estricta, sin HTML sin escapar |
| Logs con PII | Fuga en logs o capturas | Logging estructurado sin IBAN, importes, nombres ni tokens; revisión de plantillas |
| Mezcla demo/real | Dashboard con datos falsos y reales, contaminación | `Ledger` separado, selección validada, demo no miembro de conjuntas, tests unitarios de alcance |
| Demo con PDF real por error | Datos reales en perfil de portfolio | Aviso claro; política de solo PDFs de prueba; demo no se sube al repo |
| Repo público con datos | Exposición permanente e irreversible | `.gitignore` estricto, fixtures sintéticos, revisión de historial; datos fuera del repo |
| Nombres de bancos en repo | Revelar entidades usadas | Código agnóstico; institución/plantilla solo en SQLite; docs y tests sin nombres |
| Certificado/clave en repo | Suplantación local | Certificado en almacén Windows; clave privada nunca en git; regenerable |
| Backup local con datos | Robo o fuga | Cifrado local, ACL, ubicación fuera del repo; alcance pendiente |
| Dependencia comprometida | Código malicioso en build | Versiones estables, lock centralizado, revisión de dependencias, sin paquetes innecesarios |
| Pérdida de disco | Pérdida de datos | Backup local de aplicación; reimportar PDFs para movimientos |

## 5. Repositorio público

**Decisión tomada: el repositorio es público.** No es necesario que sea privado si contiene solo código, documentación y fixtures sintéticos.

Condiciones obligatorias:

- Datos, SQLite, PDFs, backups, exportaciones, logs, certificados, claves y `.env` fuera de git y en `.gitignore` desde el primer commit.
- `*.pdf` ignorado; nunca se sube un PDF, ni real ni de prueba.
- Fixtures de PDF **sintéticos**, genéricos, sin nombres de bancos ni datos personales.
- README y capturas solo con datos del perfil demo.
- Revisar `git status` y el historial antes de cada push; un secreto publicado deja de ser secreto.
- No incluir rutas absolutas con tu usuario de Windows en documentación o configuración de ejemplo.
- Los nombres de instituciones que introduzcas en la app viven en SQLite y no se versionan.
- Activar branch protection, PR y CI; no usar `pull_request_target` con secretos en un repo público.

El repo no debe contener nombres de bancos ni información de extractos. El código no tiene adaptadores por banco; las plantillas son datos locales.

## 6. PDF y worker aislado

- El worker no recibe credenciales ni cadena de conexión.
- Solo recibe el contenido del PDF o un temporal efímero y un límite de recursos.
- No tiene acceso de red; si en Windows no se puede garantizar con token restringido, se documenta la limitación y se usan límites de proceso + revisión de dependencias.
- Salida esperada: JSON de layout/texto validado; cualquier cambio de esquema exige actualizar el contrato y los tests.
- El PDF no se guarda en BD ni en carpeta de datos; el temporal se borra al terminar.
- La plantilla de extracción es del usuario y vive en SQLite; no se sube al repo.

## 7. HTTPS local y certificado

- Kestrel solo en `127.0.0.1`/`localhost`, sin binding a `0.0.0.0`.
- Certificado local de confianza instalado en el almacén del usuario Windows; clave privada no exportable al repo.
- Sin HTTP alternativo; si se abre HTTP por error, no debe servir la app.
- Aunque no haya login, se usa HTTPS para contexto seguro, cookies `Secure` de antiforgery y evitar avisos.
- El certificado se puede regenerar; si se pierde, no hay datos que recuperar por ello.

## 8. Secretos y configuración

- No hay claves de API ni credenciales bancarias.
- La configuración sensible es la ruta de datos, la ruta de backup y el certificado local.
- `appsettings*.json` no contiene secretos; si en el futuro aparece una clave, va a `dotnet user-secrets` en local o variable de entorno, nunca al repo.
- Las claves de Data Protection, si se usan para antiforgery, se guardan fuera del repo con ACL de usuario.
- El backup local debe estar fuera del repo y con ACL restringida; cifrado pendiente de concretar.

## 9. Backup de aplicación

- No incluye PDFs: no se almacenan.
- Propuesta: incluir perfiles, ledgers, cuentas, instituciones, plantillas, categorías, reglas, recurrentes, inversiones y configuración.
- Pendiente: decidir si incluye `Transaction` e `ImportBatch`; si se excluyen, se reimportan los PDFs.
- Pendiente: cifrado, frecuencia, retención y ubicación.
- El backup no se sube a GitHub ni se guarda dentro del repo.

## 10. Demo y aislamiento

- El demo es un `Profile` + `Ledger` `Demo`; sus datos son semilla determinista.
- Es editable y puede importar PDFs de prueba para ver el flujo y usarlo en portfolio.
- No puede ser miembro de conjunta ni transferir con ledgers reales.
- La consulta multiperfil rechaza cualquier mezcla de demo con reales.
- La UI muestra el modo demo de forma inequívoca.
- El demo nunca debe contener datos reales; los PDFs de prueba se descartan tras procesar.
- Pendiente: decidir si el demo se puede resetear o si basta con borrar sus movimientos.

## 11. Riesgos aceptados y pendientes

Aceptados explícitamente:

- Sin autenticación: cualquiera con la sesión Windows puede ver todo.
- Sin tests de integración: EF/SQLite, certificado, worker y lanzador no tienen cobertura automática real.
- Repo público: el código y la arquitectura son públicos.

Pendientes:

- ¿Mismo usuario de Windows para pareja/madre?
- ¿BitLocker activo?
- ¿Alcance, cifrado y retención del backup?
- ¿Retención/exportación de datos?
- ¿El demo puede importar cualquier PDF de prueba?
- ¿Confirmar que la parte de conjunta suma al patrimonio personal?
