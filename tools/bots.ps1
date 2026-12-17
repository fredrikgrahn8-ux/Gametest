# Sends bots of a pull request from CI's build at the cluster on the home network, and prints measurements 4, 6 and 7:
# bots.ps1 <pull-request> <count> [seconds]
# The count is 1 to 200; the seconds default to 90. Works in Windows PowerShell 5.1 and in PowerShell 7.
param(
    [Parameter(Mandatory = $true, Position = 0)]
    [int]$PullRequest,
    [Parameter(Mandatory = $true, Position = 1)]
    [string]$Count,
    [Parameter(Position = 2)]
    [string]$Seconds = '90'
)

# 'Continue', not 'Stop': in Windows PowerShell 5.1 a redirected stderr of a native command (gh) becomes an
# error record, and 'Stop' would end the script with a raw error before our own words are shown. Every gh call
# checks $LASTEXITCODE; the file commands below ask for -ErrorAction Stop themselves.
$ErrorActionPreference = 'Continue'
$repo = 'fredrikgrahn8-ux/Gametest'

function Stop-Bots([string]$Message) {
    [Console]::Error.WriteLine($Message)
    exit 1
}

if ($Count -notmatch '^[0-9]{1,3}$' -or [int]$Count -lt 1 -or [int]$Count -gt 200) {
    Stop-Bots "The count must be a whole number from 1 to 200, but it is '$Count'."
}
if ($Seconds -notmatch '^[0-9]{1,9}$' -or [int]$Seconds -lt 1) {
    Stop-Bots "The seconds must be a positive whole number, but they are '$Seconds'."
}

if (-not (Get-Command gh -ErrorAction SilentlyContinue)) {
    Stop-Bots 'The GitHub command line tool (gh) is not installed. Install it with: winget install GitHub.cli'
}

& gh auth status *> $null
if ($LASTEXITCODE -ne 0) {
    Stop-Bots 'gh is not logged in. Log in with the read-only token, as the pull request description says (gh auth login).'
}

$sha = & gh api "repos/$repo/pulls/$PullRequest" --jq .head.sha 2>$null
if ($LASTEXITCODE -ne 0 -or [string]::IsNullOrWhiteSpace($sha)) {
    Stop-Bots "Pull request #$PullRequest was not found in $repo, or it cannot be read with this login."
}
$sha = ([string]$sha).Trim()
$short = $sha.Substring(0, 7)

$cache = Join-Path $env:LOCALAPPDATA 'Gametest'
$dir = Join-Path $cache "bot-$sha"
$exe = Join-Path $dir 'Gametest.Bot.exe'

if (-not (Test-Path -LiteralPath $exe)) {
    $run = & gh run list --repo $repo --workflow ci.yml --commit $sha --status success --limit 1 `
        --json databaseId --jq '.[0].databaseId' 2>$null
    if ($LASTEXITCODE -ne 0 -or [string]::IsNullOrWhiteSpace($run) -or ([string]$run).Trim() -eq 'null') {
        Stop-Bots "Pull request #$PullRequest has no successful run of ci.yml for its head commit $short. Wait for CI to pass."
    }
    $run = ([string]$run).Trim()

    New-Item -ItemType Directory -Force -Path $cache -ErrorAction Stop | Out-Null
    $tmp = Join-Path $cache ('.download-' + [guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory -Path $tmp -ErrorAction Stop | Out-Null
    try {
        & gh run download $run --repo $repo -n bot-windows -D $tmp
        if ($LASTEXITCODE -ne 0) {
            Stop-Bots "The download of the bot build of run $run failed."
        }
        if (-not (Test-Path -LiteralPath (Join-Path $tmp 'Gametest.Bot.exe'))) {
            Stop-Bots "The downloaded build of run $run has no Gametest.Bot.exe, so it is not a bot build."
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

Write-Output "bots of pull request #$PullRequest, commit $short"
# In this console, so its lines are shown here; its exit code is this script's.
& $exe --count $Count --seconds $Seconds
exit $LASTEXITCODE
