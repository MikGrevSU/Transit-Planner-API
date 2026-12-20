$ErrorActionPreference = 'Stop'
Set-Location (Split-Path $PSScriptRoot)
$base = 'http://localhost:5080'
$server = $null

function Test-PlannerReady {
    try {
        $homePage = Invoke-WebRequest "$base/" -UseBasicParsing -TimeoutSec 3
        if ($homePage.Content -notmatch 'js/planner.js') { return $false }
        $response = Invoke-WebRequest "$base/api/stops" -UseBasicParsing -TimeoutSec 5
        return $response.StatusCode -eq 200
    } catch { return $false }
}

try {
    if (Test-Path '.local\sdk\dotnet.exe') {
        $env:DOTNET_ROOT = (Resolve-Path .local\sdk).Path
        $env:Path = "$env:DOTNET_ROOT;$env:Path"
    }
    if (!(Get-Command dotnet -ErrorAction SilentlyContinue) -or !(dotnet --list-sdks | Select-String '^10\.')) {
        throw 'Установите .NET SDK 10 и повторите запуск.'
    }
    if (Test-Path '.local\pgdata\PG_VERSION') {
        $version = Get-Content '.local\pgdata\PG_VERSION' -First 1
        $env:Path = "$env:ProgramFiles\PostgreSQL\$version\bin;$env:Path"
        if (!(Get-Command pg_ctl.exe -ErrorAction SilentlyContinue)) { throw "Не найден PostgreSQL $version." }
        pg_ctl.exe status -D .local\pgdata *> $null
        if ($LASTEXITCODE -ne 0) {
            pg_ctl.exe -D .local\pgdata -l .local\pg.log -o '-p 55432 -h 127.0.0.1' -w start
            if ($LASTEXITCODE -ne 0) { throw 'Не удалось запустить локальный PostgreSQL. Проверьте .local\pg.log.' }
        }
    }
    if (!(Test-PlannerReady)) {
        Write-Host 'Сборка Transit Planner...'
        dotnet build TransitPlanner.API -v quiet
        if ($LASTEXITCODE -ne 0) { throw 'Ошибка сборки. Проверьте установленный SDK и доступ к пакетам NuGet.' }
        $env:ASPNETCORE_ENVIRONMENT = 'Development'
        $server = Start-Process dotnet -WindowStyle Hidden -WorkingDirectory (Resolve-Path TransitPlanner.API).Path -ArgumentList @('bin\Debug\net10.0\TransitPlanner.API.dll','--urls',$base) -PassThru
        $deadline = (Get-Date).AddSeconds(45)
        while (!(Test-PlannerReady)) {
            if ($server.HasExited) { throw 'Сервер завершился. Проверьте, свободен ли порт 5080. Для диагностики выполните dotnet run --project TransitPlanner.API.' }
            if ((Get-Date) -gt $deadline) { throw 'Сервер или база не готовы. Проверьте PostgreSQL, User Secrets и миграции по README.' }
            Start-Sleep -Milliseconds 500
        }
    }
    Write-Host "Сайт готов. $base/"
    Start-Process "$base/"
    if ($server) {
        Write-Host 'Оставьте окно открытым. Для остановки сервера нажмите Ctrl+C.'
        while (!$server.HasExited) { Start-Sleep -Seconds 1 }
    }
} catch {
    Write-Host $_.Exception.Message -ForegroundColor Red
    exit 1
} finally {
    if ($server -and !$server.HasExited) { $server.Kill() }
}
