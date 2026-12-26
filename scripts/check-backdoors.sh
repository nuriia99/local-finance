#!/usr/bin/env bash
set -euo pipefail

# Revisa codigo, scripts y configuracion en busca de patrones tipicos de puerta trasera.
# No imprime el contenido que coincide: solo archivo, etiqueta y lineas.

fail=0
declare -A ALLOWED=()
allowlist_file="${SECURITY_ALLOWLIST_FILE:-.github/security-allowlist.txt}"
if [[ -f "$allowlist_file" ]]; then
    while IFS='|' read -r allow_file allow_label _reason; do
        [[ -z "$allow_file" || "$allow_file" == \#* ]] && continue
        ALLOWED["$allow_file|$allow_label"]=1
    done < "$allowlist_file"
fi
mapfile -d '' files < <(git ls-files -z)

for file in "${files[@]}"; do
    case "$file" in
        *.cs|*.csproj|*.props|*.targets|*.json|*.jsonc|*.yml|*.yaml|*.ps1|*.psm1|*.sh|*.cmd|*.bat|*.js|*.ts|*.py|*.sql|*.xml|*.config|*.razor|*.cshtml|*.html)
            ;;
        *)
            continue
            ;;
    esac

    if [[ ! -f "$file" ]]; then
        continue
    fi

    check_pattern() {
        local label="$1"
        local pattern="$2"
        local insensitive="$3"
        local lines

        if [[ -n "${ALLOWED["$file|$label"]+x}" ]]; then
            echo "::notice file=$file::Excepcion de seguridad justificada: $label"
            return
        fi

        if [[ "$insensitive" == "1" ]]; then
            lines=$(grep -I -n -i -E -- "$pattern" "$file" 2>/dev/null | cut -d: -f1 || true)
        else
            lines=$(grep -I -n -E -- "$pattern" "$file" 2>/dev/null | cut -d: -f1 || true)
        fi

        if [[ -n "$lines" ]]; then
            echo "::error file=$file::Patron de riesgo ($label) en lineas: $(echo "$lines" | tr '\n' ' ')"
            fail=1
        fi
    }

    # Ejecucion de shell y descargas
    check_pattern "shell cmd" 'cm[d](\.exe)?[[:space:]]+/[cC]' 0
    check_pattern "shell PS" 'power[s]hell(\.exe)?|pw[s]h(\.exe)?' 0
    check_pattern "shell Unix" 'ba[s]h[[:space:]]+-[cC]|s[h][[:space:]]+-[cC]' 0
    check_pattern "ejecucion dinamica" 'Invoke-[E]xpression|I[E]X[[:space:]]*\(' 0
    check_pattern "descarga" 'Invoke-[W]ebRequest|Download[S]tring|Download[F]ile|Start-[B]itsTransfer' 0
    check_pattern "binario de descarga/ejecucion" 'cert[u]til|bits[a]dmin|ms[h]ta|w[s]cript|c[s]cript|reg[s]vr32|rund[l]l32' 0
    check_pattern "shell Python/JS" 'subproce[s]s|os\.s[y]stem|os\.p[o]pen|child_proce[s]s' 0

    # Carga dinamica, nativos y procesos
    check_pattern "carga dinamica .NET" 'Assembly\.L[o]ad|AssemblyLoad[C]ontext|C[S]harpScript|Reflection\.E[m]it|Dynamic[M]ethod' 0
    check_pattern "codigo nativo" 'Marshal\.GetDelegateFor[F]unctionPointer|Native[L]ibrary\.Load|D[l]lImport|Library[I]mport' 0
    check_pattern "proceso externo" 'Pro[c]ess\.Start|ProcessStart[I]nfo' 0
    check_pattern "codigo unsafe" 'unsafe[[:space:]]*\{|Allow[U]nsafeBlocks' 0

    # Red no justificada
    check_pattern "cliente/servidor de red" 'Http[C]lient|Web[C]lient|HttpWeb[R]equest|Web[R]equest|Tcp[C]lient|Tcp[L]istener|Udp[C]lient|Http[L]istener|Web[S]ocket|Smtp[C]lient' 0
    check_pattern "socket directo" 'Sock[e]t[[:space:]]*\(' 0
    check_pattern "named pipe" 'NamedPipe[S]erverStream|NamedPipe[C]lientStream' 0

    # Persistencia y autoarranque
    check_pattern "persistencia/autostart" 'sch[t]asks|Register-[S]cheduledTask|New-[S]ervice|Current[V]ersion\\\\Run|sc(\.exe)?[[:space:]]+create' 0

    # Ofuscacion
    check_pattern "base64/encoded" 'From[B]ase64String|Encoded[C]ommand|To[B]ase64String' 0
    check_pattern "eval/exec" 'e[v]al[[:space:]]*\(|e[x]ec[[:space:]]*\(' 0
done

if [[ "$fail" -ne 0 ]]; then
    echo "Mini auditoria de puertas traseras: revisar los archivos marcados y justificar cualquier excepcion en un PR revisado."
    exit 1
fi

echo "Mini auditoria de puertas traseras: no se detectan patrones de riesgo conocidos."
