# Has two bots play an evening on the development machine, and opens the page that says where every cell went:
# economy.ps1 <pull-request> [-Alone] [-Days <1-28>]
# -Alone sends one bot, which comes to the lift and finds that it takes two. -Days plays so many evenings after each other,
# when the game has an order each day. An evening takes about eleven minutes, and nobody can play meanwhile.
# It asks the development machine over SSH, as play.ps1 does ($env:GAMETEST_SERVER, such as fredrik@192.168.50.55, and the
# key $HOME\.ssh\gametest_play), prints what it says as it comes, and saves the two pages, page.html and missing.html, in
# $HOME\gametest-economy\<pull request>-<date and time>. Ctrl+C, or a closed window, stops the bots and their servers.
# Exit code: 0 when the evening is green, 1 when it is not or when no page came.
# Works in Windows PowerShell 5.1 and in PowerShell 7. tools/economy.test.sh tests it, in PowerShell 7 on Linux.
param(
    [Parameter(Mandatory = $true, Position = 0)]
    [int]$PullRequest,
    [switch]$Alone,
    [int]$Days = 0
)

$ErrorActionPreference = 'Continue'

function Stop-Economy([string]$Message) {
    [Console]::Error.WriteLine($Message)
    exit 1
}

$server = $env:GAMETEST_SERVER
if ([string]::IsNullOrWhiteSpace($server)) {
    Stop-Economy 'economy needs GAMETEST_SERVER: the bots play on the development machine.'
}
# The same numbers the development machine's forced command accepts.
if ($PullRequest -lt 1 -or $PullRequest -gt 999999) {
    Stop-Economy "'$PullRequest' is not the number of a pull request."
}
if ($PSBoundParameters.ContainsKey('Days') -and ($Days -lt 1 -or $Days -gt 28)) {
    Stop-Economy "-Days is 1 to 28, and not $Days."
}

$command = "economy $PullRequest"
if ($Alone) { $command += ' alone' }
if ($Days -gt 0) { $command += " $Days" }

$psi = New-Object System.Diagnostics.ProcessStartInfo
$psi.FileName = 'ssh'
if ($env:GAMETEST_SSH) { $psi.FileName = $env:GAMETEST_SSH }  # for tests only: a stub in place of ssh
$psi.Arguments = '-T -i "' + (Join-Path $HOME '.ssh\gametest_play') + '" -o BatchMode=yes -o ConnectTimeout=20 -o ServerAliveInterval=15 -o ServerAliveCountMax=4 ' + $server + ' "' + $command + '"'
$psi.UseShellExecute = $false
$psi.RedirectStandardInput = $true
$psi.RedirectStandardOutput = $true
$psi.RedirectStandardError = $true
$psi.StandardOutputEncoding = New-Object System.Text.UTF8Encoding($false)
$psi.CreateNoWindow = $true
$ssh = New-Object System.Diagnostics.Process
$ssh.StartInfo = $psi

$pages = @{}     # name: the page's bytes
$verdict = @()   # what there is to say of the evening
$reason = ''     # the line that says best why no page came
$inPage = ''     # the page that is being read
$base64 = $null

function Read-Line([string]$Text) {
    $t = $Text.Trim()
    if ($script:inPage -ne '') {
        if ($t -ne "$($script:inPage)-end") { [void]$script:base64.Append($t); return }
        try { $script:pages[$script:inPage] = [Convert]::FromBase64String($script:base64.ToString()) }
        catch { $script:reason = "the $($script:inPage) came broken" }
        $script:inPage = ''
    }
    elseif ($t -eq 'page-begin' -or $t -eq 'missing-begin') {
        $script:inPage = $t.Substring(0, $t.Length - '-begin'.Length)
        $script:base64 = New-Object System.Text.StringBuilder
    }
    elseif ($t.StartsWith('verdict: ')) { $script:verdict += $t.Substring('verdict: '.Length) }
    else {
        Write-Host $Text
        # What the bots' own script and the forced command say comes before what the servers and ssh say.
        $isOurs = $t -like 'economy bots: *' -or $t -like 'busy: *' -or $t -eq 'refused'
        if ($t -ne '' -and $t -ne 'stopped' -and ($isOurs -or -not $script:reasonIsOurs)) {
            $script:reason = $t
            $script:reasonIsOurs = $isOurs
        }
    }
}
$reasonIsOurs = $false

$started = $false
$isOver = $false
$exitCode = 1
try {
    try {
        [void]$ssh.Start()
        $started = $true
    }
    catch {
        Stop-Economy 'ssh could not be started. Windows OpenSSH is an optional feature (Settings, Optional features).'
    }
    $writer = $ssh.StandardInput
    $writer.NewLine = "`n"
    $writer.AutoFlush = $true
    Write-Host "the bots of pull request #$PullRequest are asked for; an evening takes about eleven minutes"
    $began = Get-Date
    $nextBeat = $began
    $told = 0
    $streams = @($ssh.StandardOutput, $ssh.StandardError) | ForEach-Object { @{ Reader = $_; Next = $_.ReadLineAsync() } }
    while ($streams.Count -gt 0) {
        if ((Get-Date) -ge $nextBeat) {
            try { $writer.WriteLine('alive') } catch { }
            $nextBeat = (Get-Date).AddSeconds(15)
        }
        $minutes = [int][Math]::Floor(((Get-Date) - $began).TotalMinutes)
        if ($minutes -gt $told -and $inPage -eq '') {
            $told = $minutes
            Write-Host "  $minutes min"
        }
        try { [void]$streams[0].Next.Wait(200) } catch { }
        foreach ($stream in $streams) {
            while ($null -ne $stream.Next -and $stream.Next.IsCompleted) {
                $line = $null
                try { $line = $stream.Next.Result } catch { }
                if ($null -eq $line) { $stream.Next = $null }
                else {
                    Read-Line $line
                    $stream.Next = $stream.Reader.ReadLineAsync()
                }
            }
        }
        $streams = @($streams | Where-Object { $null -ne $_.Next })
    }
    if ($ssh.WaitForExit(10000)) { $exitCode = $ssh.ExitCode }
    $isOver = $true
}
finally {
    if ($started) {
        try { $ssh.StandardInput.Close() } catch { }
        if (-not $isOver) {
            Write-Host 'stopping the bots and their servers on the development machine (up to a minute)...'
            if (-not $ssh.WaitForExit(60000)) { try { $ssh.Kill() } catch { } }
        }
    }
}

if (-not $pages.ContainsKey('page')) {
    if ($inPage -ne '') { Stop-Economy 'No page came: the connection ended in the middle of it.' }
    if ($reason -eq 'refused') { Stop-Economy 'No page came: the development machine refused the command. Its scripts may be from before the economy bots. Ask the AI.' }
    if ($reason -eq '') { Stop-Economy 'No page came, and the development machine said nothing. Is GAMETEST_SERVER right, and the key in place?' }
    Stop-Economy "No page came: $reason"
}

$dir = Join-Path (Join-Path $HOME 'gametest-economy') ("$PullRequest-" + (Get-Date).ToString('yyyy-MM-dd-HHmm', [Globalization.CultureInfo]::InvariantCulture))
New-Item -ItemType Directory -Force -Path $dir -ErrorAction Stop | Out-Null
foreach ($name in $pages.Keys) {
    [System.IO.File]::WriteAllBytes((Join-Path $dir "$name.html"), $pages[$name])
}
$page = Join-Path $dir 'page.html'
Write-Host ''
Write-Host "the page: $page"
if ($pages.ContainsKey('missing')) { Write-Host "and how it looks when a cell is missing: $(Join-Path $dir 'missing.html')" }
if ($env:GAMETEST_OPEN) { & $env:GAMETEST_OPEN $page }  # for tests only: a stub in place of the browser
else { Invoke-Item -LiteralPath $page }
Write-Host ''
$verdict | ForEach-Object { Write-Host $_ }
if ($exitCode -ne 0) {
    Write-Host 'The evening is red.'
    exit 1
}
Write-Host 'The evening is green.'
exit 0
