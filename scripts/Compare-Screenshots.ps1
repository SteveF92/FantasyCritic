<#
.SYNOPSIS
    Captures every page and modal from two client builds and reports what changed.

.DESCRIPTION
    Builds the client app at a base commit (HEAD by default) in a temporary git worktree, builds the
    working tree's client as usual, then runs the Screenshots tests in src/FantasyCritic.UiTests. They
    start two copies of Web on the Docker MySQL, one serving each build, and capture each page at 1600,
    800 and 375px, and each modal those pages open, from both. The working tree's side is also scanned
    with axe.

    Results go to src/FantasyCritic.UiTests/TestResults/screenshots/:
      report.html  what changed, most changed pixels first, with the base, the working tree and a diff
      axe.md       axe violations by rule and by page

    The base worktree is kept between runs in the temp folder, with its node_modules and its last build,
    so a second run against the same commit doesn't build it again. The working tree's generated API
    client is copied into it, since the API doesn't change between the two.

    Start the database first:
      docker compose -f infrastructure/docker-compose-mysql.yaml up

.EXAMPLE
    # From repo root: the working tree against the last commit.
    scripts/Compare-Screenshots.ps1

.EXAMPLE
    # Against an earlier commit, only the League pages, reusing the last builds:
    scripts/Compare-Screenshots.ps1 -Base HEAD~3 -Filter "FullyQualifiedName~league" -SkipClientBuild
#>

param(
    [string]$Base = "HEAD",
    [string]$Filter,
    [switch]$Headed,
    [switch]$SkipClientBuild
)

$ErrorActionPreference = "Stop"

$repoRoot = Resolve-Path (Join-Path $PSScriptRoot "..")
$srcDir = Join-Path $repoRoot "src"
$clientAppDir = Join-Path $srcDir "FantasyCritic.VueClientApp"
$uiTestsProject = Join-Path $srcDir "FantasyCritic.UiTests/FantasyCritic.UiTests.csproj"
$worktree = Join-Path ([IO.Path]::GetTempPath()) "FantasyCritic-screenshot-base"
$baseClientDir = Join-Path $worktree "src/FantasyCritic.VueClientApp"

function Invoke-Step {
    param(
        [string]$Label,
        [scriptblock]$Action
    )

    Write-Host ""
    Write-Host "==> $Label"
    # npm, Vite and git write progress to stderr, which Windows PowerShell turns into errors when output is
    # redirected. A step fails on its exit code instead.
    $ErrorActionPreference = "Continue"
    & $Action
    if ($LASTEXITCODE -ne 0) {
        throw "$Label failed (exit code $LASTEXITCODE)."
    }
}

function Get-Fingerprint {
    param([string[]]$Paths)

    $hashes = foreach ($path in $Paths) {
        Get-ChildItem $path -File -Recurse | Sort-Object FullName | ForEach-Object { (Get-FileHash $_.FullName -Algorithm SHA256).Hash }
    }

    return ($hashes -join "")
}

$baseCommit = (git -C $repoRoot rev-parse --verify "$Base^{commit}").Trim()
if ($LASTEXITCODE -ne 0) {
    throw "$Base is not a commit."
}

$baseDescription = "$Base ($($baseCommit.Substring(0, 9)))"

if (-not $SkipClientBuild) {
    Invoke-Step "Build Web (Release)" {
        dotnet build (Join-Path $srcDir "FantasyCritic.Web/FantasyCritic.Web.csproj") -c Release
    }

    Invoke-Step "Regenerate API clients" {
        $env:NSWAG_CONFIGURATION = "Release"
        try {
            & (Join-Path $PSScriptRoot "Regenerate-ApiClient.ps1")
        }
        finally {
            Remove-Item Env:NSWAG_CONFIGURATION
        }
    }

    Invoke-Step "Build the working tree's client app (npm run build)" {
        Push-Location $clientAppDir
        try {
            npm run build
        }
        finally {
            Pop-Location
        }
    }
}

$registered = (git -C $repoRoot worktree list --porcelain) -contains "worktree $($worktree.Replace('\', '/'))"
if (-not $registered) {
    if (Test-Path $worktree) {
        Remove-Item $worktree -Recurse -Force
    }

    Invoke-Step "Create the base worktree at $baseDescription" {
        git -C $repoRoot worktree add --detach $worktree $baseCommit
    }
}
else {
    Invoke-Step "Check out $baseDescription in the base worktree" {
        git -C $worktree checkout --detach --force $baseCommit
    }
}

$lockHash = (Get-FileHash (Join-Path $baseClientDir "package-lock.json") -Algorithm SHA256).Hash
$lockMarker = Join-Path $baseClientDir "node_modules/.screenshot-lock-hash"
if (-not (Test-Path $lockMarker) -or (Get-Content $lockMarker) -ne $lockHash) {
    Invoke-Step "Install the base's packages (npm ci)" {
        Push-Location $baseClientDir
        try {
            npm ci
        }
        finally {
            Pop-Location
        }
    }

    Set-Content $lockMarker $lockHash
}

$generated = "src/api/generated"
$workingGenerated = Join-Path $clientAppDir $generated
if (-not (Test-Path $workingGenerated)) {
    throw "There is no generated API client at $workingGenerated. Run without -SkipClientBuild."
}

$baseGenerated = Join-Path $baseClientDir $generated
if (Test-Path $baseGenerated) {
    Remove-Item $baseGenerated -Recurse -Force
}

Copy-Item $workingGenerated $baseGenerated -Recurse

$buildFingerprint = "$baseCommit " + (Get-Fingerprint @($baseGenerated))
$buildMarker = Join-Path $baseClientDir "dist/.screenshot-build"
if (-not (Test-Path $buildMarker) -or (Get-Content $buildMarker) -ne $buildFingerprint) {
    Invoke-Step "Build the base's client app (npm run build)" {
        Push-Location $baseClientDir
        try {
            npm run build
        }
        finally {
            Pop-Location
        }
    }

    Set-Content $buildMarker $buildFingerprint
}

Invoke-Step "Build UI tests (Release)" {
    dotnet build $uiTestsProject -c Release
}

$testFilter = "TestCategory=Screenshots"
if ($Filter) {
    $testFilter = "$testFilter&($Filter)"
}

$env:UI_SCREENSHOTS_BASE_DIST = Join-Path $baseClientDir "dist"
$env:UI_SCREENSHOTS_BASE_DESCRIPTION = $baseDescription
if ($Headed) {
    $env:UI_TESTS_HEADED = "1"
}

try {
    Invoke-Step "Capture screenshots" {
        dotnet test $uiTestsProject -c Release --no-build --filter $testFilter
    }
}
finally {
    Remove-Item Env:UI_SCREENSHOTS_BASE_DIST
    Remove-Item Env:UI_SCREENSHOTS_BASE_DESCRIPTION
    if ($Headed) {
        Remove-Item Env:UI_TESTS_HEADED
    }

    Write-Host ""
    Write-Host "Report: $(Join-Path $srcDir 'FantasyCritic.UiTests/TestResults/screenshots/report.html')"
    Write-Host "Axe:    $(Join-Path $srcDir 'FantasyCritic.UiTests/TestResults/screenshots/axe.md')"
}
