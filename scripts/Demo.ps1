param(
    [switch]$Admin,
    [ValidateRange(1024, 65535)][int]$Port = 5080
)

$ErrorActionPreference = 'Stop'
Set-Location (Split-Path $PSScriptRoot)
$started = $false
$pgPort = 55433
$base = "http://localhost:$Port"

function Assert-CommandSucceeded([string]$message) {
    if ($LASTEXITCODE -ne 0) { throw $message }
}

try {
    if (Test-Path '.local\sdk\dotnet.exe') {
        $env:DOTNET_ROOT = (Resolve-Path '.local\sdk').Path
        $env:Path = "$env:DOTNET_ROOT;$env:Path"
    }
    if (!(Get-Command dotnet -ErrorAction SilentlyContinue) -or !(dotnet --list-sdks | Select-String '^10\.')) {
        throw 'Для запуска нужен .NET SDK 10.'
    }
    $standardBin = "$env:ProgramFiles\PostgreSQL\17\bin"
    if (Test-Path "$standardBin\pg_ctl.exe") { $env:Path = "$standardBin;$env:Path" }
    foreach ($tool in 'initdb.exe','pg_ctl.exe','postgres.exe') {
        if (!(Get-Command $tool -ErrorAction SilentlyContinue)) {
            throw 'Установите сервер PostgreSQL 17 или добавьте его каталог bin в PATH.'
        }
    }
    if ([Net.NetworkInformation.IPGlobalProperties]::GetIPGlobalProperties().GetActiveTcpListeners().Port -contains $Port) {
        throw "Порт $Port занят. Закройте другой сервер или укажите свободный порт, например demo.bat -Port 5081."
    }

    # Демо не читает ключ или подключение из User Secrets разработчика.
    $env:DOTNET_ENVIRONMENT = 'Production'
    $env:ASPNETCORE_ENVIRONMENT = 'Production'
    Remove-Item Env:AdminApiKey -ErrorAction SilentlyContinue
    if ($Admin) {
        $inputKey = Read-Host 'Задайте ключ для этого запуска (латинские буквы и цифры, от 12 символов)' -AsSecureString
        $env:AdminApiKey = [PSCredential]::new('admin', $inputKey).GetNetworkCredential().Password
        if ($env:AdminApiKey -cnotmatch '^[A-Za-z0-9]{12,}$') { throw 'Ключ должен содержать от 12 латинских букв или цифр.' }
    }

    Write-Host 'Подготовка зависимостей и сборка...'
    dotnet tool restore
    Assert-CommandSucceeded 'Не удалось восстановить dotnet-ef. Проверьте подключение к NuGet.'
    dotnet build TransitPlanner.sln --verbosity quiet
    Assert-CommandSucceeded 'Сборка завершилась с ошибкой.'

    # Отдельный кластер доступен только с этого компьютера, пароль защищён профилем Windows.
    $root = Join-Path $env:LOCALAPPDATA 'TransitPlannerDemo'
    $data = Join-Path $root 'pgdata'
    $store = Join-Path $root 'postgres.xml'
    $log = Join-Path $root 'postgres.log'
    if (!(Test-Path $root)) { New-Item -ItemType Directory -Path $root | Out-Null }
    if (!(Test-Path $data)) {
        $password = [guid]::NewGuid().ToString('N') + [guid]::NewGuid().ToString('N')
        $credential = [PSCredential]::new('planner', (ConvertTo-SecureString $password -AsPlainText -Force))
        $credential | Export-Clixml -LiteralPath $store
        $temp = New-TemporaryFile
        try {
            Set-Content -LiteralPath $temp.FullName -Encoding ascii -Value $password
            initdb.exe -D $data -U planner --auth=scram-sha-256 --pwfile=$($temp.FullName) -E UTF8 --locale=Russian_Russia.1251
            Assert-CommandSucceeded 'Ошибка инициализации PostgreSQL.'
        } finally {
            Remove-Item -LiteralPath $temp.FullName
        }
    }
    if (!(Test-Path $store) -or !(Test-Path "$data\PG_VERSION")) {
        throw "Каталог $root не содержит полной конфигурации демобазы. Проверьте его или используйте ручной запуск."
    }
    $password = (Import-Clixml -LiteralPath $store).GetNetworkCredential().Password
    $env:ConnectionStrings__DefaultConnection = "Host=127.0.0.1;Port=$pgPort;Database=transit_planner_db;Username=planner;Password=$password"
    pg_ctl.exe status -D $data *> $null
    if ($LASTEXITCODE -ne 0) {
        pg_ctl.exe -D $data -l $log -o "-h 127.0.0.1 -p $pgPort" -w start
        Assert-CommandSucceeded "Не удалось запустить демобазу. Проверьте порт $pgPort и $log."
        $started = $true
    }

    # EF проверяет наличие базы до её создания. При сбое показываем весь вывод команды.
    Write-Host 'Проверка базы и применение миграций...'
    $migrationOutput = dotnet ef database update --no-build --project TransitPlanner.API
    if ($LASTEXITCODE -ne 0) {
        $migrationOutput | Out-Host
        throw 'Не удалось применить миграции.'
    }
    Write-Host 'Схема базы данных актуальна.'
    dotnet run --project TransitPlanner.API --no-build --no-launch-profile -- --seed
    Assert-CommandSucceeded 'Не удалось загрузить демонстрационные данные.'
    Write-Host "После запуска откройте $base/ или $base/swagger. Для остановки нажмите Ctrl+C."
    dotnet run --project TransitPlanner.API --no-build --no-launch-profile -- --urls $base
    Assert-CommandSucceeded 'Сервер завершился с ошибкой.'
} catch {
    Write-Host $_.Exception.Message -ForegroundColor Red
    exit 1
} finally {
    if ($started) { pg_ctl.exe -D $data -m fast -w stop }
}
