# Starts the Windows client of a pull request from CI's build:
# play.ps1 <pull-request>
# Works in Windows PowerShell 5.1 and in PowerShell 7.
param(
    [Parameter(Mandatory = $true, Position = 0)]
    [int]$PullRequest
)

# 'Continue', not 'Stop': in Windows PowerShell 5.1 a redirected stderr of a native command (gh) becomes an
# error record, and 'Stop' would end the script with a raw error before our own words are shown. Every gh call
# checks $LASTEXITCODE; the file commands below ask for -ErrorAction Stop themselves.
$ErrorActionPreference = 'Continue'
$repo = 'fredrikgrahn8-ux/Gametest'

function Stop-Play([string]$Message) {
    [Console]::Error.WriteLine($Message)
    exit 1
}

if (-not (Get-Command gh -ErrorAction SilentlyContinue)) {
    Stop-Play 'The GitHub command line tool (gh) is not installed. Install it with: winget install GitHub.cli'
}

& gh auth status *> $null
if ($LASTEXITCODE -ne 0) {
    Stop-Play 'gh is not logged in. Log in with the read-only token, as the pull request description says (gh auth login).'
}

$sha = & gh api "repos/$repo/pulls/$PullRequest" --jq .head.sha 2>$null
if ($LASTEXITCODE -ne 0 -or [string]::IsNullOrWhiteSpace($sha)) {
    Stop-Play "Pull request #$PullRequest was not found in $repo, or it cannot be read with this login."
}
$sha = ([string]$sha).Trim()
$short = $sha.Substring(0, 7)

$cache = Join-Path $env:LOCALAPPDATA 'Gametest'
$dir = Join-Path $cache $sha
$exe = Join-Path $dir 'Gametest.exe'

if (-not (Test-Path -LiteralPath $exe)) {
    $run = & gh run list --repo $repo --workflow ci.yml --commit $sha --status success --limit 1 `
        --json databaseId --jq '.[0].databaseId' 2>$null
    if ($LASTEXITCODE -ne 0 -or [string]::IsNullOrWhiteSpace($run) -or ([string]$run).Trim() -eq 'null') {
        Stop-Play "Pull request #$PullRequest has no successful run of ci.yml for its head commit $short. Wait for CI to pass."
    }
    $run = ([string]$run).Trim()

    New-Item -ItemType Directory -Force -Path $cache -ErrorAction Stop | Out-Null
    $tmp = Join-Path $cache ('.download-' + [guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory -Path $tmp -ErrorAction Stop | Out-Null
    try {
        & gh run download $run --repo $repo -n client-windows -D $tmp
        if ($LASTEXITCODE -ne 0) {
            Stop-Play "The download of the client build of run $run failed."
        }
        if (-not (Test-Path -LiteralPath (Join-Path $tmp 'Gametest.exe'))) {
            Stop-Play "The downloaded build of run $run has no Gametest.exe, so it is not a client build."
        }
        if (Test-Path -LiteralPath $dir) {
            Remove-Item -LiteralPath $dir -Recurse -Force -ErrorAction Stop
        }
        Move-Item -LiteralPath $tmp -Destination $dir -ErrorAction Stop
    }
    finally {
        if (Test-Path -LiteralPath $tmp) {
            Remove-Item -LiteralPath $tmp -Recurse -Force -ErrorAction SilentlyContinue
        }
    }
}

Write-Output "client of pull request #$PullRequest, commit $short"
Start-Process -FilePath $exe -WorkingDirectory $dir -ErrorAction Stop
