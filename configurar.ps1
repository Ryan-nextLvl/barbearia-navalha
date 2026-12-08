# Configura os segredos do projeto neste computador. Nada é gravado no repositório.
param(
    [string]$GoogleClientId,
    [string]$EmailDono,
    [string]$Usuario = "postgres",
    [int]$Porta = 5432,
    [securestring]$SenhaSegura
)

$ErrorActionPreference = "Stop"
$api = Join-Path $PSScriptRoot "src/BarbeariaApp.Api"
$arquivo = Join-Path $api "appsettings.segredos.local.json"

function New-Segredo([int]$bytes) {
    $b = [byte[]]::new($bytes)
    $gerador = [System.Security.Cryptography.RandomNumberGenerator]::Create()
    $gerador.GetBytes($b)
    [Convert]::ToBase64String($b).Replace('+', 'x').Replace('/', 'y').TrimEnd('=')
}

if (-not $SenhaSegura) { $SenhaSegura = Read-Host "Senha do usuário '$Usuario' do PostgreSQL (não aparece na tela)" -AsSecureString }
$senha = [System.Net.NetworkCredential]::new("", $SenhaSegura).Password

$psql = Get-ChildItem "C:\Program Files\PostgreSQL\*\bin\psql.exe" -ErrorAction SilentlyContinue | Select-Object -Last 1
if ($psql) {
    $env:PGPASSWORD = $senha
    $ErrorActionPreference = "Continue"
    & $psql.FullName -w -h localhost -p $Porta -U $Usuario -d postgres -c "select 1" *> $null
    $falhou = $LASTEXITCODE -ne 0
    $ErrorActionPreference = "Stop"
    Remove-Item Env:PGPASSWORD
    if ($falhou) {
        Write-Host "O PostgreSQL recusou essa senha. Nada foi alterado; rode de novo." -ForegroundColor Red
        return
    }
}

$segredos = @{}
if (Test-Path $arquivo) {
    (Get-Content $arquivo -Raw -Encoding UTF8 | ConvertFrom-Json).PSObject.Properties |
        ForEach-Object { $segredos[$_.Name] = $_.Value }
}
$segredos["ConnectionStrings:Padrao"] = "Host=localhost;Port=$Porta;Database=barbearia;Username=$Usuario;Password='$($senha.Replace("'", "''"))'"
if (-not $segredos["Jwt:Chave"]) { $segredos["Jwt:Chave"] = New-Segredo 48 }
if (-not $segredos["Admin:Senha"]) {
    $segredos["Admin:Email"] = "admin@navalha.local"
    $segredos["Admin:Senha"] = "a1-" + (New-Segredo 15)
}
if ($GoogleClientId) { $segredos["Google:ClientId"] = $GoogleClientId }
if ($EmailDono) { $segredos["Admin:EmailGoogle"] = $EmailDono }

$segredos | ConvertTo-Json | Set-Content $arquivo -Encoding UTF8
Write-Host "Pronto. Configuração gravada em $arquivo" -ForegroundColor Green
Write-Host "Para iniciar: dotnet run -c Release --project `"$api`""
