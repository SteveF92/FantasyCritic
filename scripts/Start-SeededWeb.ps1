<#
.SYNOPSIS
    Runs a second Web, on the seeded database, beside the usual one.

.DESCRIPTION
    For working on the client against the seeded database while the usual dev servers (4554 and 44477) stay on
    whatever database Web's user secrets name. Publishes Web to artifacts/seeded-web, so the copy that runs
    holds no locks on the Debug build the usual Web runs from, or the Release build the UI tests use. Then runs it
    on https://localhost:4564 against the Docker MySQL's fantasycritic database, with Discord and Postmark off
    whatever the user secrets hold.

    Its client is the Vite dev server on 44487, which .claude/launch.json starts as "client-seeded". Sign in with
    /dev/sign-in-as; the seeded admin is 00000000-0000-0000-0000-000000000000.

    The published copy doesn't follow server code changes: run this again to pick them up.

.EXAMPLE
    # From repo root:
    scripts/Start-SeededWeb.ps1
#>

$ErrorActionPreference = "Stop"

$repoRoot = Resolve-Path (Join-Path $PSScriptRoot "..")
$webProject = Join-Path $repoRoot "src/FantasyCritic.Web/FantasyCritic.Web.csproj"
$publishDir = Join-Path $repoRoot "artifacts/seeded-web"

dotnet publish $webProject -c Release -o $publishDir
if ($LASTEXITCODE -ne 0) {
    exit $LASTEXITCODE
}

$env:ASPNETCORE_ENVIRONMENT = "Development"
$env:ASPNETCORE_URLS = "https://localhost:4564"
$env:ConnectionStrings__DefaultConnection = "Server=localhost;Port=3307;Database=fantasycritic;Uid=fantasycritic;Pwd=afantasticpassword;SslMode=required;charset=utf8;"
$env:BaseAddress = "https://localhost:44487"
$env:Discord__BotToken = "secret"
$env:Postmark__ApiKey = "secret"

Set-Location $publishDir
dotnet FantasyCritic.Web.dll
exit $LASTEXITCODE
