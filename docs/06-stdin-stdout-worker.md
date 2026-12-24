# 06 — stdin/stdout: publicador y worker PDF

> Estado: explicación didáctica · 2026-12-24
> Acompaña a la decisión de comunicación de `02-arquitectura.md`.

## 1. Qué es stdin, stdout y stderr

Son tres flujos estándar que todo proceso tiene abiertos:

| Flujo | Nombre | Uso en este proyecto |
|---|---|---|
| 0 | `stdin` | Entrada. El worker recibe ahí los bytes del PDF |
| 1 | `stdout` | Salida normal. El worker escribe ahí el JSON de respuesta |
| 2 | `stderr` | Errores y logs. El worker escribe ahí diagnóstico |

El sistema operativo conecta esos flujos mediante **pipes** (tuberías). No es una API de red ni un broker: son bytes que pasan de un proceso a otro mientras ambos viven.

```
App publicadora ── bytes del PDF por stdin ──► Worker PDF
App publicadora ◄── JSON de respuesta por stdout ── Worker PDF
App publicadora ◄── logs y errores por stderr ── Worker PDF
```

La app hace de **publicadora** (envía la petición) y el worker es el **consumidor** (la procesa). No hay que confundirlo con RabbitMQ: aquí no hay cola, ni broker, ni acknowledgements persistentes.

## 2. Por qué encaja aquí

- El PDF se envía una vez y se procesa en el momento.
- La app necesita la respuesta para continuar con el staging y la confirmación.
- Es local, sin red, sin servicios extra y sin credenciales.
- El PDF no se guarda: vive en memoria mientras dura la petición.
- Un worker por PDF evita que un PDF corrupto tumbe la app principal.

Si necesitáramos repartir trabajo entre varias máquinas, reintentos persistentes o varios consumidores, usaríamos un broker como Rabbit. No es el caso.

## 3. El protocolo concreto

1. La app valida el PDF (tamaño, cabecera `%PDF-`) y lo lee en memoria.
2. La app arranca el worker como proceso hijo, con stdin/stdout/stderr redirigidos.
3. La app escribe los bytes crudos del PDF en **stdin** y cierra stdin. Cerrar stdin es la señal de fin de archivo.
4. El worker lee stdin hasta el final, extrae texto/bloques/tablas y escribe **un único JSON** en stdout.
5. El worker escribe logs en stderr. **Nunca** escribe texto de log en stdout.
6. La app lee stdout y stderr en paralelo, espera a que termine, valida el JSON y mira el código de salida.
7. Si el worker tarda o se pasa, la app lo mata. Los bytes del PDF se descartan.

### Reglas del contrato

- `stdout` contiene solo el JSON del contrato.
- `stderr` contiene logs; la app no los interpreta como resultado.
- El worker no conoce SQLite, ni categorías, ni plantillas, ni nombres de bancos.
- El worker no recibe rutas de la carpeta de datos.
- La app valida tamaño de salida, timeout y esquema JSON.
- Cualquier cambio incompatible del JSON sube `protocolVersion`.

## 4. Ejemplo didáctico del worker

Es un ejecutable de consola independiente. Lee bytes de stdin, hace la extracción y devuelve JSON por stdout. El ejemplo usa una página vacía para enseñar el contrato; la extracción real iría donde está el comentario.

```csharp
using System.Text.Json;

internal static class Program
{
    private const int MaxBytes = 50 * 1024 * 1024;

    public static async Task<int> Main()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        var stdout = Console.OpenStandardOutput();

        try
        {
            using var buffer = new MemoryStream();
            await CopyAsync(Console.OpenStandardInput(), buffer, MaxBytes);
            buffer.Position = 0;

            // Aquí va la extracción real: texto, bloques, tablas y OCR local.
            // El PDF está en buffer y no se escribe en disco.
            var response = new
            {
                protocolVersion = 1,
                status = "ok",
                pages = new[]
                {
                    new
                    {
                        number = 1,
                        width = 0,
                        height = 0,
                        blocks = Array.Empty<object>(),
                        tables = Array.Empty<object>()
                    }
                }
            };

            await JsonSerializer.SerializeAsync(stdout, response, options);
            await stdout.FlushAsync();
            return 0;
        }
        catch (InvalidDataException)
        {
            await WriteErrorAsync(stdout, options, "pdf_too_large");
            return 2;
        }
        catch (Exception ex)
        {
            await Console.Error.WriteLineAsync($"worker: {ex.GetType().Name}");
            await WriteErrorAsync(stdout, options, "worker_error");
            return 1;
        }
    }

    private static async Task WriteErrorAsync(Stream stdout, JsonSerializerOptions options, string code)
    {
        var error = new { protocolVersion = 1, status = "error", errorCode = code };
        await JsonSerializer.SerializeAsync(stdout, error, options);
        await stdout.FlushAsync();
    }

    private static async Task CopyAsync(Stream input, Stream output, int maxBytes)
    {
        var buffer = new byte[81920];
        long total = 0;
        int read;

        while ((read = await input.ReadAsync(buffer)) > 0)
        {
            total += read;
            if (total > maxBytes)
            {
                throw new InvalidDataException("pdf_too_large");
            }

            await output.WriteAsync(buffer.AsMemory(0, read));
        }
    }
}
```

Puntos importantes del ejemplo:

- Se usa `Console.OpenStandardInput()`/`OpenStandardOutput()` para bytes, no `Console.ReadLine()`/`WriteLine()`.
- Leer hasta que `ReadAsync` devuelve 0 es leer hasta el EOF que provoca el cierre de stdin.
- El límite de tamaño se comprueba también dentro del worker, no solo en la app.
- El JSON de error se escribe en stdout para que la app tenga una respuesta estructurada.
- El detalle técnico de la excepción va a stderr, nunca a stdout.

## 5. Ejemplo didáctico de la app publicadora

La app arranca el proceso, escribe el PDF por stdin y lee stdout/stderr **en paralelo**. Leerlos en serie puede bloquear el proceso si se llena el buffer de una tubería.

```csharp
using System.Diagnostics;
using System.Text.Json;

internal sealed class PdfWorkerClient
{
    private readonly string _workerPath;

    public PdfWorkerClient(string workerPath) => _workerPath = workerPath;

    public async Task<JsonDocument> ExtractAsync(
        byte[] pdfBytes,
        TimeSpan timeout,
        CancellationToken cancellationToken)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = _workerPath,
            UseShellExecute = false,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };

        using var process = new Process { StartInfo = startInfo };
        if (!process.Start())
        {
            throw new InvalidOperationException("No se pudo iniciar el worker.");
        }

        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutCts.CancelAfter(timeout);
        var token = timeoutCts.Token;

        try
        {
            // Se empieza a leer antes de escribir para no llenar los pipes.
            var stdoutTask = process.StandardOutput.ReadToEndAsync(token);
            var stderrTask = process.StandardError.ReadToEndAsync(token);

            await process.StandardInput.BaseStream.WriteAsync(pdfBytes, token);
            await process.StandardInput.BaseStream.FlushAsync(token);
            process.StandardInput.Close(); // EOF para el worker

            var stdout = await stdoutTask;
            var stderr = await stderrTask;
            await process.WaitForExitAsync(token);

            if (!string.IsNullOrWhiteSpace(stderr))
            {
                // Log local sin PII. No volcar el PDF ni datos personales.
            }

            var json = JsonDocument.Parse(stdout);
            if (process.ExitCode != 0)
            {
                // En la app real: validar status=error y devolver OperationResult fallido.
            }

            return json;
        }
        catch (OperationCanceledException)
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
            }

            throw;
        }
    }
}
```

### Qué hace cada paso

1. `ProcessStartInfo` configura el hijo sin shell (`UseShellExecute = false`) y redirige los tres flujos.
2. `StandardInput.BaseStream` se usa para bytes; `StandardInput.WriteLine` sería texto y no sirve para un PDF binario.
3. `StandardInput.Close()` indica EOF. Sin cerrar stdin, el worker se queda esperando más bytes.
4. `ReadToEndAsync` de stdout y stderr se lanza antes de escribir. Así se evita el interbloqueo clásico de pipes.
5. `WaitForExitAsync` espera el cierre; el timeout se aplica con un `CancellationTokenSource` enlazado.
6. Si el worker no termina, `Kill(entireProcessTree: true)` lo mata junto con sus hijos.
7. La app valida el JSON y el código de salida; no confía en el contenido bruto.

## 6. Errores típicos y cómo evitarlos

| Error | Qué pasa | Solución |
|---|---|---|
| Escribir el PDF con `StandardInput.Write` | Se corrompe el binario | Usar `StandardInput.BaseStream` |
| No cerrar stdin | El worker espera para siempre | Cerrar stdin tras escribir |
| Leer stdout y luego stderr | Interbloqueo si se llena un pipe | Leer ambos en paralelo |
| Escribir logs en stdout | La app intenta parsear logs como JSON | Logs solo por stderr |
| No poner timeout | Un PDF complicado deja la app colgada | Timeout + matar árbol de procesos |
| Pasar rutas de la BD al worker | El worker puede leer datos | Solo bytes del PDF por stdin |
| Guardar el PDF para “procesarlo luego” | Persistencia no deseada | Procesar en memoria y descartar |
| No comprobar tamaño | Consumo de memoria | Límite en app y en worker |

## 7. Relación con la seguridad de PR

El cliente anterior usa `Process.Start` y `ProcessStartInfo`. `scripts/check-backdoors.sh` los marca como patrón de riesgo y hace fallar el PR. Eso es intencional: el PR que añada el worker deberá justificar la excepción, limitar el uso a este cliente y pasar revisión humana.

El worker no debe usar red, shell, carga dinámica de ensamblados ni acceso a la base de datos. Si alguna de esas cosas aparece en su código, el PR debe explicarlo y revisarse.
