<#
.SYNOPSIS
    Nis TicketBooking: backend-in në http://localhost:5265 dhe frontend-in në http://localhost:5173.
.DESCRIPTION
    Kontrollon .NET, Node.js dhe dosjet, instalon varësitë kur mungojnë, nis të dy pjesët,
    shton të dhënat demo dhe hap shfletuesin. Përdor databazën demo-data\ticketbooking-demo.db.
    Nuk kërkon administrator dhe nuk mbyll programe që nuk i ka nisur vetë.
.EXAMPLE
    powershell -ExecutionPolicy Bypass -File .\Start-TicketBooking.ps1
.EXAMPLE
    powershell -ExecutionPolicy Bypass -File .\Start-TicketBooking.ps1 -Stop
#>
param(
    [switch]$Stop,
    [switch]$NoBrowser
)

$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$frontend = Join-Path $root 'TicketBooking.Frontend'
$bootstrap = Join-Path $root 'TicketBooking.Bootstrap'
$dataFolder = Join-Path $root 'demo-data'
$stateFile = Join-Path $dataFolder 'running.json'
$backendUrl = 'http://localhost:5265'
$frontendUrl = 'http://localhost:5173'

function Write-Step([string]$Text) { Write-Host "==> $Text" -ForegroundColor Cyan }
function Exit-WithError([string]$Text) { Write-Host "GABIM: $Text" -ForegroundColor Red; exit 1 }

function Test-Url([string]$Url) {
    try { return (Invoke-WebRequest -Uri $Url -UseBasicParsing -TimeoutSec 3).StatusCode -eq 200 } catch { return $false }
}

function Test-Port([int]$Port) {
    return [bool](Get-NetTCPConnection -LocalPort $Port -State Listen -ErrorAction SilentlyContinue)
}

function Wait-Url([string]$Url, [System.Diagnostics.Process]$Process, [string]$Name) {
    $deadline = (Get-Date).AddSeconds(60)
    while (-not (Test-Url $Url)) {
        if ($Process.HasExited) { Exit-WithError "$Name u mbyll para se të niste. Shiko dritaren e tij." }
        if ((Get-Date) -gt $deadline) { Exit-WithError "$Name nuk u përgjigj brenda 60 sekondave." }
        Start-Sleep -Milliseconds 500
    }
}

# Opens a minimized window. On an error the window stays open, so the message can be read.
function Start-Window([string]$Title, [string]$Folder, [string]$Command) {
    return Start-Process -FilePath 'cmd.exe' -ArgumentList "/c title $Title & $Command || pause" -WorkingDirectory $Folder -WindowStyle Minimized -PassThru
}

# Windows PowerShell returns a JSON list as one object, so the items are sent on one by one.
function Read-Started {
    $entries = Get-Content $stateFile -Raw | ConvertFrom-Json
    foreach ($entry in $entries) { $entry }
}

function Stop-Started {
    if (-not (Test-Path $stateFile)) { Write-Host 'Nuk ka asgjë të nisur nga ky skript.'; return }
    foreach ($entry in Read-Started) {
        $process = Get-Process -Id $entry.Id -ErrorAction SilentlyContinue
        # The start time proves that Windows has not given the same id to another program.
        if ($process -and $process.StartTime.Ticks -eq $entry.Started) {
            & taskkill.exe /PID $entry.Id /T /F | Out-Null
            Write-Host "U ndal: $($entry.Name)"
        }
    }
    Remove-Item $stateFile
}

if ($Stop) { Stop-Started; exit 0 }

Write-Step 'Kontrollo programet dhe dosjet'
foreach ($folder in $bootstrap, $frontend) {
    if (-not (Test-Path $folder)) { Exit-WithError "Mungon dosja $folder. Nise skriptin nga dosja kryesore e projektit." }
}
if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) { Exit-WithError 'Mungon .NET SDK 10: https://dotnet.microsoft.com/download' }
if (-not (& dotnet --list-sdks | Where-Object { [int]($_ -split '\.')[0] -ge 10 })) { Exit-WithError 'Duhet .NET SDK 10 ose më i ri: https://dotnet.microsoft.com/download' }
if (-not (Get-Command node -ErrorAction SilentlyContinue)) { Exit-WithError 'Mungon Node.js 22 ose më i ri: https://nodejs.org' }
if ([int]((& node --version).TrimStart('v') -split '\.')[0] -lt 22) { Exit-WithError 'Duhet Node.js 22 ose më i ri: https://nodejs.org' }
New-Item -ItemType Directory -Force $dataFolder | Out-Null

$started = @()
function Save-Started([string]$Name, [System.Diagnostics.Process]$Process) {
    $script:started += [pscustomobject]@{ Name = $Name; Id = $Process.Id; Started = $Process.StartTime.Ticks }
    ConvertTo-Json @($script:started) | Set-Content $stateFile -Encoding utf8
}

if (Test-Url "$backendUrl/api/events") {
    Write-Host "Backend-i është tashmë i ndezur në $backendUrl; po përdoret ai."
    if (Test-Path $stateFile) { $started = @(Read-Started) }
}
elseif (Test-Port 5265) { Exit-WithError 'Porta 5265 përdoret nga një program tjetër. Mbylle atë dhe provo përsëri.' }
else {
    Write-Step 'Ndërto backend-in (herën e parë shkarkon paketat)'
    & dotnet build $bootstrap -c Release --nologo -v quiet
    if ($LASTEXITCODE -ne 0) { Exit-WithError 'Ndërtimi i backend-it dështoi.' }

    Write-Step 'Nis backend-in'
    $previous = $env:ConnectionStrings__Default
    try {
        $env:ConnectionStrings__Default = "Data Source=$(Join-Path $dataFolder 'ticketbooking-demo.db')"
        $process = Start-Window 'TicketBooking Backend' $root 'dotnet run -c Release --no-build --project TicketBooking.Bootstrap --launch-profile http'
    }
    finally { $env:ConnectionStrings__Default = $previous }
    Save-Started 'Backend' $process
    Wait-Url "$backendUrl/api/events" $process 'Backend-i'

    # Only the demo database that this script opened is filled, never a backend started by someone else.
    Write-Step 'Shto eventet demo që mungojnë'
    & node (Join-Path $frontend 'scripts\seed-demo.mjs') $backendUrl
    if ($LASTEXITCODE -ne 0) { Exit-WithError 'Të dhënat demo nuk u shtuan.' }
}

if (Test-Url $frontendUrl) { Write-Host "Frontend-i është tashmë i ndezur në $frontendUrl." }
elseif (Test-Port 5173) { Exit-WithError 'Porta 5173 përdoret nga një program tjetër. Mbylle atë dhe provo përsëri.' }
else {
    if (-not (Test-Path (Join-Path $frontend 'node_modules\vite'))) {
        Write-Step 'Instalo paketat e frontend-it'
        Push-Location $frontend
        try { & npm.cmd ci --no-audit --no-fund } finally { Pop-Location }
        if ($LASTEXITCODE -ne 0) { Exit-WithError 'Instalimi i paketave dështoi.' }
    }
    Write-Step 'Nis frontend-in'
    $process = Start-Window 'TicketBooking Frontend' $frontend 'npm run dev'
    Save-Started 'Frontend' $process
    Wait-Url $frontendUrl $process 'Frontend-i'
}

Write-Host ''
Write-Host 'TicketBooking është gati.' -ForegroundColor Green
Write-Host "  Faqja:   $frontendUrl"
Write-Host "  API-ja:  $backendUrl/swagger"
Write-Host '  Ndalja:  powershell -ExecutionPolicy Bypass -File .\Start-TicketBooking.ps1 -Stop'
if (-not $NoBrowser) { Start-Process $frontendUrl }
