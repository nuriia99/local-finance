$ErrorActionPreference = 'Stop'

Write-Host 'Comprobando el certificado HTTPS local de confianza...'
dotnet dev-certs https --check --trust

if ($LASTEXITCODE -ne 0) {
    Write-Host 'Creando y confiando en el certificado HTTPS local...'
    dotnet dev-certs https --trust
}

if ($LASTEXITCODE -ne 0) {
    Write-Error 'No se ha podido crear o confiar en el certificado HTTPS local.'
    exit 1
}

Write-Host 'Certificado HTTPS local listo. Kestrel usara CN=localhost desde CurrentUser\My.'
