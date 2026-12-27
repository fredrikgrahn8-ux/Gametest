# Starts the Windows client of a pull request from CI's build:
# play.ps1 <pull-request> [-Full] [-Preset <name>] [-World <name> [-New]] [-Cheat]
# With $env:GAMETEST_SERVER (e.g. fredrik@192.168.50.55) it also starts the pull request's cluster on the development
# machine over SSH (key $HOME\.ssh\gametest_play), and stops it when the client is closed. -Preset starts that cluster
# with a preset from cluster/presets (such as two-apart) in place of the cluster's own. -World starts it on the world that
# is kept there under that name (such as fjord), or makes it; with -New the old one is put aside and a new one begins.
# -Cheat is for testing the server's step check: the client starts its second window with --cheat-speed, so that window
# claims 3 times run speed and is put back.
# Works in Windows PowerShell 5.1 and in PowerShell 7.
param(
    [Parameter(Mandatory = $true, Position = 0)]
    [int]$PullRequest,
    [switch]$Full,
    [string]$Preset = '',
    [string]$World = '',
    [switch]$New,
    [switch]$Cheat
)

# 'Continue', not 'Stop': in Windows PowerShell 5.1 a redirected stderr of a native command (gh) becomes an
# error record, and 'Stop' would end the script with a raw error before our own words are shown. Every gh call
# checks $LASTEXITCODE; the file commands below ask for -ErrorAction Stop themselves.
$ErrorActionPreference = 'Continue'
$repo = 'fredrikgrahn8-ux/Gametest'

$server = $env:GAMETEST_SERVER
if ($Full -and [string]::IsNullOrWhiteSpace($server)) {
    [Console]::Error.WriteLine('-Full needs GAMETEST_SERVER: it starts the full cluster on the development machine.')
    exit 1
}

function Stop-Play([string]$Message) {
    [Console]::Error.WriteLine($Message)
    exit 1
}

if ($Preset -ne '') {
    if ([string]::IsNullOrWhiteSpace($server)) {
        Stop-Play '-Preset needs GAMETEST_SERVER: it starts the cluster on the development machine with that preset.'
    }
    # The same words the development machine's forced command accepts: a-z, 0-9 and -, not starting with -.
    if ($Preset -cnotmatch '^[a-z0-9][a-z0-9-]*\z') {
        Stop-Play "-Preset '$Preset' is not a preset name: only a-z, 0-9 and -, such as two-apart."
    }
}

$named = $PSBoundParameters.ContainsKey('World')
if ($New -and -not $named) {
    Stop-Play '-New needs -World: it puts that world aside and begins a new one.'
}
$worldName = ''
if ($named) {
    if ([string]::IsNullOrWhiteSpace($server)) {
        Stop-Play '-World needs GAMETEST_SERVER: the world is kept on the development machine.'
    }
    if ($Full) {
        Stop-Play '-World cannot be used with -Full.'
    }
    # The same words the development machine's forced command accepts, once in lower case.
    $worldName = $World.ToLowerInvariant()
    if ($worldName -cnotmatch '^[a-z0-9][a-z0-9-]{0,31}\z') {
        Stop-Play "-World '$World' is not a name for a world: a-z, 0-9 and -, at most 32 signs, such as fjord."
    }
}

if (-not (Get-Command gh -ErrorAction SilentlyContinue)) {
    Stop-Play 'The GitHub command line tool (gh) is not installed. Install it with: winget install GitHub.cli'
}

& gh auth status *> $null
if ($LASTEXITCODE -ne 0) {
    Stop-Play 'gh is not logged in. Log in with the read-only token, as the pull request description says (gh auth login).'
}

# What is fetched here is run, with the owner's files and logins. Anybody can open a pull request from a copy of the
# repository, so only one whose commit is in this repository is taken: GitHub says so, and nothing in the pull request can.
# A copy that has been deleted has no repository at all, and its line is empty. Two lines come back, the repository and the
# commit; there is no " in the filter, because Windows PowerShell 5.1 drops it on the way to gh.
$head = @(& gh api "repos/$repo/pulls/$PullRequest" --jq '.head.repo.full_name, .head.sha' 2>$null)
if ($LASTEXITCODE -ne 0 -or $head.Count -ne 2 -or [string]::IsNullOrWhiteSpace($head[1])) {
    Stop-Play "Pull request #$PullRequest was not found in $repo, or it cannot be read with this login."
}
if (([string]$head[0]).Trim() -cne $repo) {
    Stop-Play "Pull request #$PullRequest is not from $repo itself: its build is not fetched and not run."
}
$sha = ([string]$head[1]).Trim()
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

# The client's own arguments (Godot keeps what follows --): -Cheat has the first window start the second one cheating.
# (An empty -ArgumentList is an error, so it is splatted only when there is something to pass.)
$clientArgs = @{}
if ($Cheat) {
    $clientArgs = @{ ArgumentList = @('--', '--cheat-second') }
    Write-Output 'cheating: the second window will claim 3 times run speed and should be put back by the server'
}

if ([string]::IsNullOrWhiteSpace($server)) {
    Start-Process -FilePath $exe -WorkingDirectory $dir @clientArgs -ErrorAction Stop
    return
}

# The cluster on the development machine: one SSH command; its input is the heartbeat.
$command = "cluster $PullRequest"
if ($Full) { $command += ' full' }
elseif ($Preset -ne '') { $command += ' small' }
if ($Preset -ne '') { $command += " $Preset" }
if ($named) { $command += " world $worldName" }
if ($New) { $command += ' new' }
$psi = New-Object System.Diagnostics.ProcessStartInfo
$psi.FileName = 'ssh'
if ($env:GAMETEST_SSH) { $psi.FileName = $env:GAMETEST_SSH }  # for tests only: a stub in place of ssh
$psi.Arguments = '-T -i "' + (Join-Path $HOME '.ssh\gametest_play') + '" -o BatchMode=yes -o ServerAliveInterval=15 -o ServerAliveCountMax=4 ' + $server + ' "' + $command + '"'
$psi.UseShellExecute = $false
$psi.RedirectStandardInput = $true
$psi.RedirectStandardOutput = $true
$psi.RedirectStandardError = $true
$psi.CreateNoWindow = $true
$ssh = New-Object System.Diagnostics.Process
$ssh.StartInfo = $psi
$lines = New-Object System.Collections.Concurrent.ConcurrentQueue[string]
$onLine = {
    if ($null -ne $EventArgs.Data) { $Event.MessageData.Enqueue([string]$EventArgs.Data) }
}
$subs = @()
$subs += Register-ObjectEvent -InputObject $ssh -EventName OutputDataReceived -Action $onLine -MessageData $lines
$subs += Register-ObjectEvent -InputObject $ssh -EventName ErrorDataReceived -Action $onLine -MessageData $lines
$started = $false
$stoppedSeen = $false
$ofWorld = @()  # what cluster.sh says of the kept world, before the servers' own many lines
$result = ''
try {
    try {
        [void]$ssh.Start()
        $started = $true
    }
    catch {
        Stop-Play 'ssh could not be started. Windows OpenSSH is an optional feature (Settings, Optional features).'
    }
    $ssh.BeginOutputReadLine()
    $ssh.BeginErrorReadLine()
    $writer = $ssh.StandardInput
    $writer.NewLine = "`n"
    $writer.AutoFlush = $true

    function Show-Lines {
        $line = $null
        $seen = ''
        while ($lines.TryDequeue([ref]$line)) {
            Write-Host $line
            $t = $line.Trim()
            if ($t -eq 'stopped') { $script:stoppedSeen = $true }
            if ($named -and ($t.StartsWith("`"$worldName`"") -or $t -eq "a new world, `"$worldName`"" -or $t -like '* worlds are put aside, *')) { $script:ofWorld += $t }
            # A 'busy' line wins over anything else seen in the same batch, and nothing replaces it.
            if ($t -like 'busy*') { $seen = $t }
            elseif ($seen -notlike 'busy*' -and ($t -eq 'ready' -or $t -eq 'refused' -or $t -eq 'not ready')) { $seen = $t }
        }
        return $seen
    }

    $result = ''
    $deadline = (Get-Date).AddSeconds(200)
    while ($result -eq '' -and (Get-Date) -lt $deadline) {
        Start-Sleep -Milliseconds 200
        $result = Show-Lines
        if ($result -eq '' -and $ssh.HasExited) {
            Start-Sleep -Milliseconds 500
            $result = Show-Lines
            if ($result -eq '') { $result = 'ended' }
        }
    }
    if ($result -eq '') { $result = 'timeout' }
    if ($result -ne 'ready') {
        if ($result -like 'busy*') { Stop-Play 'The cluster is busy: another cluster is running on the development machine (see the line above). Wait a few minutes and start again; if it stays busy, ask the AI to stop it.' }
        if ($result -eq 'refused' -and $named) { Stop-Play 'The development machine refused the command: its scripts may be from before worlds could be kept. Ask the AI.' }
        if ($result -eq 'not ready' -and $named) { Stop-Play 'The cluster did not get ready: see the line above.' }
        if ($result -eq 'refused') { Stop-Play 'The development machine refused the command.' }
        if ($result -eq 'not ready') { Stop-Play 'The cluster did not get ready.' }
        if ($result -eq 'timeout') { Stop-Play 'The cluster was not ready within 200 seconds.' }
        Stop-Play 'The connection to the development machine ended before the cluster was ready (is GAMETEST_SERVER right, and the key in place?).'
    }

    $ofWorld | ForEach-Object { Write-Host $_ }
    Start-Process -FilePath $exe -WorkingDirectory $dir @clientArgs -ErrorAction Stop
    $startedAt = Get-Date
    $prefix = $dir.TrimEnd('\') + '\'
    $nextBeat = Get-Date
    $nextPoll = (Get-Date).AddSeconds(2)
    $first = $true
    while ($true) {
        $now = Get-Date
        if ($now -ge $nextBeat) {
            try { $writer.WriteLine('alive') } catch { }
            $nextBeat = $now.AddSeconds(15)
        }
        [void](Show-Lines)
        if ($ssh.HasExited) {
            Write-Host 'The connection to the development machine ended; the server stops the cluster within a minute.'
            break
        }
        if ($now -ge $nextPoll) {
            $nextPoll = $now.AddSeconds(2)
            $running = @(Get-Process -Name ([System.IO.Path]::GetFileNameWithoutExtension($exe)) -ErrorAction SilentlyContinue | Where-Object {
                    $p = $null
                    try { $p = $_.Path } catch { }
                    $p -and $p.StartsWith($prefix, [System.StringComparison]::OrdinalIgnoreCase)
                })
            # Give the client a few seconds to show up before concluding it is gone.
            if ($running.Count -gt 0) { $first = $false }
            elseif (-not $first -or $now -gt $startedAt.AddSeconds(20)) { break }
        }
        Start-Sleep -Milliseconds 250
    }
}
finally {
    if ($started) {
        try { $ssh.StandardInput.Close() } catch { }
        # After 'ready' the cluster is up; after 'not ready' or a timeout it may be half-started. After 'busy', 'refused'
        # or 'ended' nothing of ours is running, so the wait is short and silent.
        $halfStarted = ($result -eq 'not ready' -or $result -eq 'timeout')
        $quiet = ($result -ne 'ready' -and -not $halfStarted)
        if ($result -eq 'ready') { Write-Host 'stopping the cluster on the development machine (up to a minute)...' }
        elseif ($halfStarted) { Write-Host 'stopping the half-started cluster on the development machine...' }
        if ($ssh.WaitForExit($(if ($quiet) { 3000 } else { 60000 }))) {
            Start-Sleep -Milliseconds 300
            [void](Show-Lines)
            if (-not $quiet) {
                if ($stoppedSeen) { Write-Host 'the cluster has stopped' }
                else { Write-Host 'the connection has ended' }
            }
        }
        else {
            if (-not $quiet) { Write-Host 'the cluster did not say it stopped within a minute; if the next start says busy, wait a minute and try again' }
            try { $ssh.Kill() } catch { }
        }
        Start-Sleep -Milliseconds 300
        $line = $null
        foreach ($sub in $subs) { Unregister-Event -SubscriptionId $sub.Id -ErrorAction SilentlyContinue }
        while ($lines.TryDequeue([ref]$line)) { Write-Host $line }
    }
}
