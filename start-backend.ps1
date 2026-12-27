# Interactive launcher for YuviAI Chat API (saves secrets to dotnet user-secrets only).
$ErrorActionPreference = "Stop"

$apiDir = Join-Path $PSScriptRoot "backend\YuviAI.Api"
if (-not (Test-Path $apiDir)) {
    throw "Could not find backend\YuviAI.Api next to this script."
}

$secretsOutput = dotnet user-secrets list --project $apiDir 2>$null
$hasDb = $secretsOutput -match "ConnectionStrings:DefaultConnection"
$hasJwt = $secretsOutput -match "Jwt:SecretKey"

if (-not $hasDb) {
    Write-Host "`n--- First-time YuviAI Backend Setup ---" -ForegroundColor Yellow
    $mysqlUser = Read-Host "MySQL username (press Enter for 'root')"
    if ([string]::IsNullOrWhiteSpace($mysqlUser)) { $mysqlUser = "root" }

    $mysqlPort = Read-Host "MySQL port (press Enter for '3306')"
    if ([string]::IsNullOrWhiteSpace($mysqlPort)) { $mysqlPort = "3306" }

    $secureDbPass = Read-Host "MySQL password" -AsSecureString
    $dbPassPtr = [System.Runtime.InteropServices.Marshal]::SecureStringToBSTR($secureDbPass)
    try {
        $dbPass = [System.Runtime.InteropServices.Marshal]::PtrToStringBSTR($dbPassPtr)
    } finally {
        [System.Runtime.InteropServices.Marshal]::ZeroFreeBSTR($dbPassPtr)
    }

    $connStr = "Server=localhost;Port=$mysqlPort;Database=yuviai_chat;User=$mysqlUser;Password=$dbPass;"
    dotnet user-secrets set "ConnectionStrings:DefaultConnection" $connStr --project $apiDir | Out-Null
    dotnet user-secrets set "Database:AutoMigrate" "true" --project $apiDir | Out-Null

    $mysqlCmd = Get-Command mysql -ErrorAction SilentlyContinue
    $mysqlExe = if ($mysqlCmd) { $mysqlCmd.Source } else { $null }
    if (-not $mysqlExe -and (Test-Path "C:\Program Files\MySQL\MySQL Server 8.0\bin\mysql.exe")) {
        $mysqlExe = "C:\Program Files\MySQL\MySQL Server 8.0\bin\mysql.exe"
    }
    if ($mysqlExe) {
        Write-Host "Ensuring database 'yuviai_chat' exists..." -ForegroundColor Cyan
        $env:MYSQL_PWD = $dbPass
        try {
            & $mysqlExe -u $mysqlUser -P $mysqlPort -e "CREATE DATABASE IF NOT EXISTS yuviai_chat CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;"
        } catch {
            Write-Host "Note: Could not auto-create database. Create 'yuviai_chat' in MySQL Workbench if needed." -ForegroundColor DarkYellow
        } finally {
            Remove-Item Env:MYSQL_PWD -ErrorAction SilentlyContinue
        }
    }

    $geminiKey = Read-Host "Google Gemini API key (optional - press Enter for demo mode)"
    if (-not [string]::IsNullOrWhiteSpace($geminiKey)) {
        dotnet user-secrets set "Gemini:ApiKey" $geminiKey --project $apiDir | Out-Null
    }

    $adminEmail = Read-Host "Admin email (press Enter for 'admin@yuviai.local')"
    if ([string]::IsNullOrWhiteSpace($adminEmail)) { $adminEmail = "admin@yuviai.local" }
    dotnet user-secrets set "AdminSeed:Email" $adminEmail --project $apiDir | Out-Null

    $secureAdminPass = Read-Host "Admin password (min 8 chars, upper+lower+number)" -AsSecureString
    $adminPtr = [System.Runtime.InteropServices.Marshal]::SecureStringToBSTR($secureAdminPass)
    try {
        $adminPass = [System.Runtime.InteropServices.Marshal]::PtrToStringBSTR($adminPtr)
    } finally {
        [System.Runtime.InteropServices.Marshal]::ZeroFreeBSTR($adminPtr)
    }
    dotnet user-secrets set "AdminSeed:Password" $adminPass --project $apiDir | Out-Null
}

if (-not $hasJwt) {
    $rng = [System.Security.Cryptography.RandomNumberGenerator]::Create()
    $bytes = New-Object byte[] 48
    $rng.GetBytes($bytes)
    $rng.Dispose()
    $jwtSecret = [Convert]::ToBase64String($bytes)
    dotnet user-secrets set "Jwt:SecretKey" $jwtSecret --project $apiDir | Out-Null
}

Write-Host "`nStarting YuviAI Chat API on http://localhost:5080 and https://localhost:7080..." -ForegroundColor Green
Set-Location $apiDir
dotnet run --launch-profile https
