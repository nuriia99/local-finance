# 04 — Seguridad y modelo de amenazas

> Estado: borrador v0.4 · 2026-12-24
> Cambios: backup completo cifrado; repo público con MIT; análisis de PR; PDFs sin persistencia; extracción automática sin plantillas; sin OCR; usuario único con perfiles Personal y Demo.

## 1. Modelo de seguridad

- **No hay autenticación de usuario.** No hay Identity, contraseñas, passkeys, TOTP, lockout ni sesiones de usuario.
- **Los perfiles y ledgers no son control de acceso.** Son particiones de datos; cualquiera que use tu sesión de Windows puede ver todos.
- **La frontera real es tu cuenta de Windows** y el disco cifrado.
- **El repositorio es público** (MIT) y contiene solo código, documentación y fixtures sintéticos. Nunca datos, PDFs, backups, certificados, claves ni nombres de instituciones financieras.
- **El código es agnóstico de banco.** El nombre de la institución vive en SQLite, fuera del repo. No hay plantillas de extracción ni código por banco.
- **El PDF no se guarda.** Se lee en el momento de la subida, se extrae y se descarta. Se asume PDF con capa de texto; un PDF escaneado se rechaza sin OCR.
- **Backup completo de la base SQLite**, cifrado, fuera del repo y con retención 7/4/12. No incluye PDFs porque no se almacenan. Si la base no cambió desde la última copia, no se crea una nueva.
- **Cada PR pasa una mini auditoría automática** de archivos/contenido sensible y patrones de puerta trasera (`pr-security`). No demuestra ausencia de puertas traseras.

## 2. Activos a proteger

| Activo | Ubicación | Sensibilidad |
|---|---|---|
| Base SQLite | `%LOCALAPPDATA%\LocalFinance\localfinance.db` | Alta: movimientos, saldos, categorías, nombres de instituciones, notas |
| Backups | `%LOCALAPPDATA%\LocalFinance\backups\` | Alta: copia completa cifrada de la base |
| Clave de backup | DPAPI del usuario | Crítica: sin ella el backup no se restaura |
| PDFs | Solo en memoria durante la importación | Alta mientras se procesa; no debe persistir |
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
8. La clave de backup está protegida con DPAPI del usuario; si se pierde el perfil de Windows, los backups no se pueden descifrar.

Uso inicial: un único usuario de Windows con dos perfiles, **Personal** y **Demo**. No hay login ni separación de seguridad entre perfiles: cualquiera con acceso a esa sesión de Windows puede verlos. Si en el futuro se usan cuentas Windows distintas o más usuarios, habría que reintroducir autenticación y revisar el modelo; no es el caso decidido.

## 4. Amenazas y mitigaciones

| Amenaza | Riesgo | Mitigación |
|---|---|---|
| Acceso físico al equipo | Lectura de datos y backups | BitLocker, bloqueo de pantalla, ACL de la carpeta de datos |
| Otro usuario de Windows | Acceso a la BD si comparte cuenta | Cuenta Windows separada; ACL solo para el usuario de la app |
| Página web maliciosa en el navegador | POST/GET a `localhost` para modificar o borrar datos | Antiforgery, SameSite estricto, validación de `Origin`/`Referer`, CSP, sin CORS abierto |
| PDF malicioso o corrupto | Cuelgue, consumo de memoria, explotación del parser | Worker separado, tamaño máximo, timeout, límite de memoria, sin red, sin acceso a BD, JSON validado |
| Fuga del PDF procesado | Persistencia accidental | Sin guardado en BD ni carpeta; entrada por stdin; sin nombre original en BD |
| XSS en vistas Razor | Ejecución de script en la app local | Codificación Razor, CSP estricta, sin HTML sin escapar |
| Logs con PII | Fuga en logs o capturas | Logging estructurado sin IBAN, importes, nombres ni tokens; revisión de logs |
| Mezcla demo/real | Dashboard con datos falsos y reales | `Ledger` separado, selección validada, demo no miembro de conjuntas, tests unitarios |
| Demo con PDF real por error | Datos reales en perfil de portfolio | Aviso claro; política de solo PDFs de prueba; demo no se sube al repo |
| Repo público con datos | Exposición permanente e irreversible | `.gitignore`, `pr-security`, fixtures sintéticos, revisión de historial |
| Nombres de bancos en repo | Revelar entidades usadas | Código agnóstico; institución solo en SQLite; docs/tests sin nombres |
| Secreto en un PR | Publicación accidental | Workflow `pr-security` + revisión humana; sin secretos en el repo |
| Puerta trasera en un PR | Ejecución de shell, descarga, red, persistencia o código dinámico no revisado | `check-backdoors.sh` sobre código/scripts + revisión humana; excepciones justificadas en un PR revisado |
| Escaneo estático insuficiente | Falso negativo | Reducir superficie, revisar dependencias y PRs; no sustituye revisión |
| Certificado/clave en repo | Suplantación local | Certificado en almacén Windows; clave privada nunca en git; regenerable |
| Backup robado | Fuga de toda la base | Cifrado autenticado, ACL, ubicación fuera del repo |
| Pérdida de la clave de backup | Backups irrecuperables | Clave DPAPI del usuario; se documenta que no hay recuperación sin el perfil de Windows |
| Dependencia comprometida | Código malicioso en build | Versiones estables, lock centralizado, revisión de dependencias |
| Pérdida de disco | Pérdida de datos | Backup completo cifrado; prueba de restauración manual mensual |

## 5. Repositorio público y licencia

**Decisión tomada: repo público con licencia MIT.** No es necesario que sea privado si contiene solo código, documentación y fixtures sintéticos.

Condiciones obligatorias:

- Datos, SQLite, PDFs, backups, exportaciones, logs, certificados, claves y `.env` fuera de git y en `.gitignore`.
- `*.pdf` ignorado; nunca se sube un PDF, ni real ni de prueba.
- Fixtures de PDF **sintéticos**, genéricos, sin nombres de bancos ni datos personales.
- README y capturas solo con datos del perfil demo.
- Revisar `git status` y el historial antes de cada push; un secreto publicado deja de ser secreto.
- No incluir rutas absolutas con tu usuario de Windows en documentación o configuración.
- Los nombres de instituciones que introduzcas en la app viven en SQLite y no se versionan.
- Activar branch protection, PR y CI; no usar `pull_request_target` con secretos.
- Workflow `pr-security` obligatorio en cada PR.

## 6. Análisis automático de PR

- Workflow `.github/workflows/pr-security.yml` en `pull_request` contra `main`, en push a `main` y manual.
- `scripts/check-sensitive.sh` sobre todo el árbol versionado.
- Bloquea extensiones/rutas sensibles: PDFs, SQLite, backups, certificados, claves, `.env`, logs, exports, CSV/XLS, archivos comprimidos, binarios e imágenes.
- Bloquea patrones: claves privadas, tokens de GitHub, API keys, contraseñas embebidas, cadenas de conexión, rutas absolutas de usuario e IBAN.
- `scripts/check-backdoors.sh` sobre código, scripts y configuración:
  - ejecución de shell (`cmd /c`, powershell, bash -c, etc.);
  - descargas (`Invoke-WebRequest`, `DownloadString`, `certutil`, `bitsadmin`, `mshta`, etc.);
  - carga dinámica de código (`Assembly.Load`, `CSharpScript`, `Reflection.Emit`, `DynamicMethod`);
  - P/Invoke o APIs nativas no revisadas (`DllImport`, `LibraryImport`, `NativeLibrary.Load`);
  - red no justificada (`HttpClient`, `WebClient`, sockets, `HttpListener`, named pipes);
  - persistencia/autostart (`schtasks`, `Register-ScheduledTask`, `CurrentVersion\Run`);
  - ofuscación (`FromBase64String`, `EncodedCommand`, `eval`, `exec`);
  - `Process.Start`/`ProcessStartInfo` sin revisión.
- No imprime el contenido sensible ni el código que coincide; solo archivo y línea.
- Revisa también los archivos ya versionados para detectar algo que se coló antes.
- No sustituye la revisión humana; es una red de seguridad.

## 7. PDF y worker aislado

- El worker no recibe credenciales ni cadena de conexión.
- Recibe los bytes del PDF por stdin, no por archivo persistente.
- No tiene acceso de red; si en Windows no se puede garantizar con token restringido, se documenta y se usan límites de proceso + revisión de dependencias.
- Salida esperada: JSON genérico validado; cualquier cambio de esquema exige actualizar contrato y tests.
- El PDF no se guarda en BD ni en carpeta de datos; se descarta al terminar.
- No hay plantillas de extracción: el motor detecta la tabla y columnas automáticamente; el staging permite corregir sin guardar configuración por banco.
- Sin OCR en el MVP: un PDF sin capa de texto se rechaza con error claro.

## 8. HTTPS local y certificado

- Kestrel solo en `127.0.0.1`/`localhost`, sin binding a `0.0.0.0`.
- Certificado local de confianza en el almacén del usuario Windows; clave privada fuera del repo.
- Sin HTTP alternativo.
- Aunque no haya login, se usa HTTPS para contexto seguro, cookies `Secure` de antiforgery y evitar avisos.
- Antiforgery con cookie `HttpOnly`, `Secure` y `SameSite=Strict`; validación automática en métodos no seguros.
- Middleware de cabeceras: CSP estricta sin `unsafe-inline`, `X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY`, `Referrer-Policy: no-referrer`, `Permissions-Policy`, `Cross-Origin-Opener-Policy` y `Cache-Control: no-store`.
- Las vistas Razor escapan por defecto y no usan estilos ni scripts inline.
- Las exportaciones se descargan sin cifrar y el usuario decide la carpeta; la UI avisa de que contienen datos financieros.
- El certificado se puede regenerar.

## 9. Backup completo cifrado

### Qué se copia

- Toda la base SQLite: perfiles, ledgers, instituciones, cuentas, movimientos, categorías, reglas, recurrentes y configuración. No hay tablas de inversiones en el MVP.
- No se copian PDFs porque no se almacenan.
- No hay backup parcial por tablas.

### Cifrado y clave

- Cifrado autenticado (AES-256-GCM o equivalente).
- Clave maestra aleatoria de 256 bits.
- Clave protegida con DPAPI del usuario y almacenada fuera del repo con ACL.
- Clave maestra protegida con DPAPI del usuario; si se pierde el perfil de Windows, el backup no se puede descifrar.
- La clave nunca se incluye dentro del backup ni en el repositorio.

### Cuándo no se copia

- `DataVersion` es un contador lógico incrementado por triggers de SQLite en cada escritura de datos.
- `backup-state.json` (fuera de la BD) guarda la última versión copiada y el archivo resultante.
- Si `DataVersion == LastBackupDataVersion` y el último backup existe y es válido, no se crea copia; se informa «sin cambios».
- Si no hay backup previo, falta el archivo, está corrupto o la versión cambió, se crea la copia.
- La comprobación es lógica, no por fecha del fichero. Abrir la app sin cambiar datos no genera copia.
- La versión se lee en el snapshot de lectura; si hay escrituras durante el backup, la siguiente ejecución verá la versión nueva.

### Frecuencia y retención

- Al arrancar la app si la última copia tiene más de 24 h y la base cambió.
- Tras una importación completada, con límite de una copia por hora y si cambió.
- Manual desde la UI; si no hay cambios, se salta y se avisa.
- Retención: 7 diarios, 4 semanales, 12 mensuales.
- Sin servicio ni tarea programada: si la app no se abre, no hay backup.
- Los backups cuentan para el límite de 5 GB; al alcanzarlo se bloquean nuevos backups e importaciones.

### Restauración

- Se descifra y valida el backup.
- Se sustituye la BD con la app en estado seguro.
- Se conserva la BD actual como `.pre-restore` hasta confirmar.
- Prueba de restauración manual **mensual** documentada; sin tests de integración.

## 10. Demo y aislamiento

- El demo es un `Profile` + `Ledger` `Demo`; sus datos son semilla determinista.
- Es editable y puede importar PDFs de prueba para ver el flujo y usarlo en portfolio.
- No puede ser miembro de conjunta ni transferir con ledgers reales.
- La consulta multiperfil rechaza cualquier mezcla de demo con reales.
- La UI muestra el modo demo de forma inequívoca.
- El demo nunca debe contener datos reales; los PDFs de prueba se descartan tras procesar.
- El demo se puede resetear para partir de cero; el reset no toca ledgers reales.

## 11. Riesgos aceptados y pendientes

Aceptados explícitamente:

- Sin autenticación: cualquiera con la sesión Windows puede ver todo.
- Sin tests de integración: EF/SQLite, certificado, worker y backup no tienen cobertura automática real.
- Repo público: el código y la arquitectura son públicos.

Pendientes:

- ¿BitLocker activo?
- ¿Qué pasa si se borra un perfil que pertenece a una conjunta? Decidido en F5: se bloquea hasta resolver la conjunta.
- ¿Qué categorías por defecto además de `Inversión`?
- **¿Qué incluye la exportación/borrado?** Decidido en F5: JSON completo sin PDFs y CSV de movimientos; el borrado de perfil se bloquea si pertenece a una conjunta.
- ¿Se confirma que todos los PDFs tendrán capa de texto? Sin OCR, uno escaneado se rechaza.
