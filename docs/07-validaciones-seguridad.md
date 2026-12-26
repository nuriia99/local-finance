# 07 — Mini auditoría de seguridad en cada PR

> Estado: explicación y checklist · 2026-12-24
> No es una garantía de ausencia de puertas traseras: es una red de seguridad automática más revisión humana.

## 1. Qué se busca

Cada PR debe pasar una **mini auditoría de seguridad** antes de entrar en `main`:

1. Que no se suban datos sensibles, archivos personales, secretos ni binarios peligrosos.
2. Que el código no introduzca patrones evidentes de puerta trasera o de hackeo.
3. Que los cambios en workflows, scripts de seguridad o permisos se revisen de forma explícita.
4. Que el nivel de seguridad siga siendo coherente con el tipo de proyecto.

El objetivo no es demostrar matemáticamente que no existe una puerta trasera. Es detectar lo evidente, reducir la superficie y obligar a que una persona revise lo que el escáner no puede entender.

## 2. Piezas del sistema

| Pieza | Ubicación | Función |
|---|---|---|
| Check de archivos y secretos | `scripts/check-sensitive.sh` | Bloquea extensiones/rutas sensibles y patrones de secretos |
| Check de puertas traseras | `scripts/check-backdoors.sh` | Bloquea APIs y patrones peligrosos en código, scripts y configuración |
| Workflow | `.github/workflows/pr-security.yml` | Ejecuta ambos scripts en cada PR y en `main` |
| Allowlist | `.github/security-allowlist.txt` | Excepciones estrechas y justificadas para la mini auditoría |
| Protección de rama | GitHub | Exige PR y el check `pr-security`; historial lineal; sin force push ni borrado |
| Plantilla de PR | `.github/pull_request_template.md` | Recuerda la revisión manual de seguridad |

### `check-sensitive.sh`

Revisa todo el árbol versionado, no solo el diff:

- Extensiones bloqueadas: PDFs, SQLite, backups, certificados, claves, `.env`, logs, CSV/Excel, comprimidos, binarios e imágenes.
- Rutas bloqueadas: `data/`, `pdfs/`, `backups/`, `exports/`, `logs/`, `secrets/`, `.ssh/`.
- Nombres bloqueados: `.env`, `secrets.json`, `appsettings.*.local.json`.
- Contenido: claves privadas, tokens de GitHub, API keys, contraseñas embebidas, cadenas de conexión, rutas absolutas de usuario e IBAN.
- Si encuentra algo, falla y muestra solo archivo y línea; no imprime el contenido.

### `check-backdoors.sh`

Revisa código, scripts y configuración (`.cs`, `.csproj`, `.json`, `.yml`, `.sh`, `.cmd`, `.ps1`, `.js`, `.py`, `.sql`, `.razor`, `.cshtml`, etc.):

- Ejecución de shell (`cmd /c`, PowerShell, `bash -c`, `sh -c`).
- Descargas y ejecución remota (`Invoke-WebRequest`, `DownloadString`, `certutil`, `bitsadmin`, `mshta`, etc.).
- Carga dinámica de código (`Assembly.Load`, `CSharpScript`, `Reflection.Emit`, `DynamicMethod`).
- Código nativo o P/Invoke no revisado (`DllImport`, `LibraryImport`, `NativeLibrary.Load`, punteros a función).
- Red no justificada (`HttpClient`, `WebClient`, sockets, `HttpListener`, named pipes).
- Persistencia y autoarranque (`schtasks`, `Register-ScheduledTask`, `New-Service`, `CurrentVersion\Run`).
- Ofuscación (`FromBase64String`, `EncodedCommand`, `eval`, `exec`).
- `Process.Start`/`ProcessStartInfo` sin revisión.
- Código `unsafe` o `AllowUnsafeBlocks`.

No imprime el código que coincide; solo archivo, etiqueta y línea.

## 3. Cómo se ejecuta

- En cada `pull_request` contra `main`.
- En cada push a `main`.
- Manualmente con `workflow_dispatch`.
- El agente nunca aprueba ni mergea PRs; solo puede crear rama, commit, push y abrir la PR. La aprobación y el merge son del usuario salvo instrucción explícita en ese mensaje.
- El job se llama `pr-security`; la protección de `main` lo exige antes de mergear.
- Permisos del workflow: `contents: read`; sin secretos.
- No se usa `pull_request_target`.

## 4. Límites de la mini auditoría

La auditoría automática **no puede**:

- Demostrar que no existe una puerta trasera.
- Entender lógica de negocio maliciosa escrita con APIs normales.
- Detectar un nombre de banco o un dato personal escrito en prosa.
- Analizar el comportamiento en tiempo de ejecución.
- Detectar ofuscación avanzada que no use los patrones conocidos.
- Sustituir una revisión de seguridad humana.

Por eso, cada PR incluye una checklist manual. El resultado del check se debe leer como «no se detectan patrones de riesgo conocidos», no como «es 100 % seguro».

## 5. Cómo actuar ante un hallazgo

1. Si es un falso positivo, se justifica en el PR.
2. La excepción debe ser **estrecha**: un archivo, una API concreta y un motivo claro.
3. Se registra en `.github/security-allowlist.txt` con formato `ruta|etiqueta|motivo`, se revisa en el PR y el script muestra un aviso, no la oculta.
4. No se añaden exclusiones amplias que apaguen el check para todo el repo.
5. Los cambios en `.github/workflows`, `scripts/`, la allowlist y la protección de rama se revisan con especial atención.
5. Si hay duda sobre si una API es necesaria o sobre el nivel de seguridad adecuado, se pregunta al usuario antes de decidir.

## 6. Nivel de seguridad según el proyecto

No todos los repos necesitan el mismo nivel:

| Tipo de proyecto | Controles mínimos |
|---|---|
| Local, un usuario, sin red | Datos fuera del repo, `.gitignore`, sin secretos, backup si aplica, HTTPS local si hay UI |
| Local con datos sensibles | Lo anterior + cifrado/backup, límites de entrada, worker aislado si procesa archivos no confiables |
| Web o API público | Auth/authz, CSRF, CSP, cookies seguras, rate limiting, secretos en vault, dependencias revisadas |
| Salud, finanzas o datos regulados | Revisión específica con el usuario; minimización, cifrado, retención y auditoría |
| Repo público | `pr-security`, licencia, fixtures sintéticos, sin datos ni nombres de clientes |

Si el tipo de proyecto no está claro o el control de seguridad a elegir no es obvio, se pregunta antes de asumirlo.

## 7. Reutilizar el sistema en otros repos

Las plantillas globales viven en `~/.config/opencode/security/`:

- `check-sensitive.sh`
- `check-backdoors.sh`
- `pr-security.yml`
- `pull_request_template.md`

Al crear un repo nuevo, se copian a `scripts/` y `.github/workflows/` y se adaptan solo las excepciones justificadas. El `AGENTS.md` global recuerda esta obligación y el nivel de seguridad esperado.
