$ErrorActionPreference = 'Stop'

$repo = Resolve-Path (Join-Path $PSScriptRoot '..')
$envFile = Join-Path $repo '.env'

Get-Content $envFile | ForEach-Object {
    $line = $_.Trim()
    if (-not $line -or $line.StartsWith('#')) {
        return
    }

    $idx = $line.IndexOf('=')
    if ($idx -le 0) {
        return
    }

    $name = $line.Substring(0, $idx).Trim()
    $value = $line.Substring($idx + 1).Trim().Trim('"')
    [Environment]::SetEnvironmentVariable($name, $value, 'Process')
}

$env:ConnectionStrings__DefaultConnection = "Host=localhost;Port=5432;Database=$($env:POSTGRES_DB);Username=$($env:POSTGRES_USER);Password=$($env:POSTGRES_PASSWORD);GSS Encryption Mode=Disable"
$env:Transcript__BaseUrl = 'http://localhost:8081'
$env:ASPNETCORE_URLS = 'http://localhost:8080'
$env:ASPNETCORE_ENVIRONMENT = 'Development'
$env:DOTNET_ENVIRONMENT = 'Development'
$env:Security__DefaultRoles = 'Administrator,Reviewer,Publisher,Reader'

Set-Location $repo
dotnet run --no-build --project (Join-Path $repo 'src/EngineeringDigest.Admin/EngineeringDigest.Admin.csproj')
