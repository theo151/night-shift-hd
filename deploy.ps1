# Night Shift - one click: cloud-build the Windows PC version and start it (Windows).
# Started by DEPLOY.bat. Safe to run again: it updates the same repository, rebuilds, and downloads the new build.
#
# What it does:
#   1. installs Git and the GitHub CLI if they are missing (via winget)
#   2. signs you in to GitHub in your browser
#   3. creates a public repository, stores your Unity login as encrypted repository secrets
#   4. uploads the project and starts the cloud build (GitHub Actions + your Unity licence)
#   5. waits for the build, publishes it as a GitHub release (your test link), downloads it and starts the game

$ErrorActionPreference = 'Continue'   # native tools report through exit codes; every step is checked
$ProgressPreference = 'SilentlyContinue'
Set-Location -LiteralPath $PSScriptRoot

function Say($t, $c = 'Gray') { Write-Host $t -ForegroundColor $c }
function Step($n, $t) { Write-Host ''; Write-Host ("[$n] " + $t) -ForegroundColor Yellow }
function Fail($t) { Write-Host ''; Write-Host ('STOPPED: ' + $t) -ForegroundColor Red; Write-Host ''; Read-Host 'Press Enter to close'; exit 1 }
function Ask($q, $def) { $a = Read-Host ($q + $(if ($def) { " [$def]" } else { '' })); if ([string]::IsNullOrWhiteSpace($a)) { return $def }; return $a.Trim() }
function YesNo($q) { $a = Read-Host ($q + ' (y/n)'); return $a -match '^(y|yes|j|ja)$' }
function RefreshPath { $env:Path = [Environment]::GetEnvironmentVariable('Path', 'Machine') + ';' + [Environment]::GetEnvironmentVariable('Path', 'User') }
function Have($cmd) { return [bool](Get-Command $cmd -ErrorAction SilentlyContinue) }
function SetSecret($name, $value) {
    # value goes through stdin (no trailing newline, no quoting problems with special characters)
    $psi = New-Object System.Diagnostics.ProcessStartInfo
    $psi.FileName = (Get-Command gh).Source; $psi.Arguments = "secret set $name --repo $repo"
    $psi.UseShellExecute = $false; $psi.RedirectStandardInput = $true; $psi.CreateNoWindow = $true
    # raw UTF-8 bytes straight to the pipe: Windows PowerShell would otherwise re-encode non-ASCII letters (ae/oe/aa) and may add a BOM
    $p = [System.Diagnostics.Process]::Start($psi); $bytes = (New-Object System.Text.UTF8Encoding($false)).GetBytes($value)
    $p.StandardInput.BaseStream.Write($bytes, 0, $bytes.Length); $p.StandardInput.BaseStream.Flush(); $p.StandardInput.BaseStream.Close(); $p.WaitForExit()
    if ($p.ExitCode -ne 0) { Fail "Could not store the secret $name." }
}
function Run { param([string]$exe, [string[]]$a) & $exe @a; if ($LASTEXITCODE -ne 0) { Fail ("'$exe $($a -join ' ')' failed (exit $LASTEXITCODE).") } }

Clear-Host
Say '  NIGHT SHIFT  -  build for PC and play' 'White'
Say '  -------------------------------------'
Say '  This takes about 5 minutes of your time, then about 60-90 minutes of cloud building the first time'
Say '  (later builds reuse a cache). Leave this window open: it starts the game when the build is ready.'

if (-not (Test-Path '.\Assets\Scripts\Core\Boot.cs')) { Fail 'Run this from inside the NightShiftHD folder (unzip the whole folder first).' }

# ------------------------------------------------------------------ 1. tools
Step 1 'Checking tools (Git, GitHub CLI)'
RefreshPath
$need = @()
if (-not (Have 'git')) { $need += @{ id = 'Git.Git'; name = 'Git' } }
if (-not (Have 'gh')) { $need += @{ id = 'GitHub.cli'; name = 'GitHub CLI' } }
if ($need.Count -gt 0) {
    if (-not (Have 'winget')) { Fail 'winget is missing. Install "App Installer" from the Microsoft Store, then run DEPLOY.bat again.' }
    foreach ($n in $need) {
        Say ("  installing " + $n.name + ' ...')
        winget install --id $n.id -e --source winget --accept-package-agreements --accept-source-agreements --silent | Out-Null
    }
    RefreshPath
    if (-not (Have 'git')) { $g = 'C:\Program Files\Git\cmd'; if (Test-Path $g) { $env:Path += ";$g" } }
    if (-not (Have 'gh')) { $g = 'C:\Program Files\GitHub CLI'; if (Test-Path $g) { $env:Path += ";$g" } }
    if (-not (Have 'git') -or -not (Have 'gh')) { Fail 'The tools installed but Windows has not picked them up yet. Close this window and double-click DEPLOY.bat again.' }
}
Say '  ok' 'Green'

# ------------------------------------------------------------------ 2. GitHub sign-in
Step 2 'GitHub account'
gh auth status 2>$null | Out-Null
$signedIn = ($LASTEXITCODE -eq 0)
if ($signedIn) {
    $scopes = (gh auth status 2>&1 | Out-String)
    if ($scopes -notmatch 'workflow') { Say '  adding permission to upload build workflows ...'; gh auth refresh -h github.com -s workflow }
} else {
    Say '  No GitHub account yet? Create one free at github.com first (the sign-in page has a "Create an account" link).'
    Say '  A browser window will open. Copy the one-time code shown here, paste it there, and approve.'
    Read-Host '  Press Enter to continue'
    gh auth login --hostname github.com --git-protocol https --web --scopes 'workflow'
    if ($LASTEXITCODE -ne 0) { Fail 'GitHub sign-in did not complete.' }
}
gh auth setup-git | Out-Null
$login = (gh api user --jq .login).Trim()
$uid = (gh api user --jq .id).Trim()
Say ("  signed in as $login") 'Green'

# ------------------------------------------------------------------ 3. repository
Step 3 'Repository'
$saved = if (Test-Path '.\.repo-name') { (Get-Content '.\.repo-name' -Raw).Trim() } else { 'night-shift-hd' }
$repoName = Ask '  Repository name' $saved
Set-Content -Path '.\.repo-name' -Value $repoName
$repo = "$login/$repoName"
gh repo view $repo --json name 2>$null | Out-Null
if ($LASTEXITCODE -eq 0) { Say "  using existing $repo" }
else {
    Say '  creating a PUBLIC repository (public = free unlimited cloud builds on Windows machines)'
    Run 'gh' @('repo', 'create', $repo, '--public', '--description', 'Night Shift - a rain-soaked neon lift-cab game (Unity HDRP, Windows)')
}

# ------------------------------------------------------------------ 4. Unity login -> secrets
Step 4 'Unity account (the cloud build uses your free Unity Personal licence)'
$secretList = (gh secret list --repo $repo 2>$null | Out-String)
$haveUnity = ($secretList -match 'UNITY_USERNAME') -and ($secretList -match 'UNITY_PASSWORD')
$setUnity = $true
if ($haveUnity) { $setUnity = YesNo '  Unity login is already stored. Replace it?' }
if ($setUnity) {
    Say '  You need a Unity ID with 2-step verification OFF (the cloud machine cannot type a code).'
    Say '  Use the same Unity login as your earlier Night Shift builds.'
    if (YesNo '  Open id.unity.com in your browser?') { Start-Process 'https://id.unity.com' ; Read-Host '  Press Enter when your account is ready' }
    $uEmail = Ask '  Unity email' ''
    if (-not $uEmail) { Fail 'No Unity email given.' }
    $sec = Read-Host '  Unity password (hidden)' -AsSecureString
    $bstr = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($sec)
    $uPass = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($bstr); [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($bstr)
    if (-not $uPass) { Fail 'No Unity password given.' }
    $sec2 = Read-Host '  Type the password again (hidden)' -AsSecureString
    $b2 = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($sec2); $uPass2 = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($b2); [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($b2)
    if ($uPass -cne $uPass2) { Fail 'The two passwords did not match. Run DEPLOY.bat again.' }
    $uPass2 = $null
    if ($uPass -ne $uPass.Trim()) { Say '  Note: the password starts or ends with a space. That is kept exactly as typed.' 'DarkYellow' }
    Say ("  Email: " + $uEmail + "   Password: " + $uPass.Length + " characters") 'White'
    if (-not (YesNo '  Is that right? (You must be able to sign in at id.unity.com with exactly this email + password - not with Google/Apple)')) { Fail 'Cancelled. Run DEPLOY.bat again.' }
    SetSecret 'UNITY_USERNAME' $uEmail
    SetSecret 'UNITY_PASSWORD' $uPass
    $uPass = $null
    Say '  stored as encrypted GitHub secrets (never written to disk or uploaded with the code)' 'Green'
}

# ------------------------------------------------------------------ 5. upload
Step 5 'Uploading the project'
# the cloud build recipe ships in Tools\ci; put it where GitHub Actions looks for it
New-Item -ItemType Directory -Force -Path '.\.github\workflows' | Out-Null
Copy-Item '.\Tools\ci\windows-build.yml' '.\.github\workflows\windows-build.yml' -Force
if (-not (Test-Path '.git')) { Run 'git' @('init', '-q', '-b', 'main') }
git config user.name 2>$null | Out-Null; if ($LASTEXITCODE -ne 0) { git config user.name $login }
git config user.email 2>$null | Out-Null; if ($LASTEXITCODE -ne 0) { git config user.email "$uid+$login@users.noreply.github.com" }
git config core.autocrlf false
git config http.postBuffer 524288000
$remoteUrl = "https://github.com/$repo.git"
git remote get-url origin 2>$null | Out-Null
if ($LASTEXITCODE -eq 0) { git remote set-url origin $remoteUrl } else { git remote add origin $remoteUrl }
Run 'git' @('add', '-A')
git diff --cached --quiet
$changed = ($LASTEXITCODE -ne 0)
if ($changed) { Run 'git' @('commit', '-q', '-m', ('Night Shift deploy ' + (Get-Date -Format 'yyyy-MM-dd HH:mm'))) }
git fetch -q origin main 2>$null
if ($LASTEXITCODE -eq 0) { git branch --set-upstream-to=origin/main main 2>$null | Out-Null }
$startedAt = (Get-Date).ToUniversalTime()
git push -u origin main
if ($LASTEXITCODE -ne 0) {
    Say '  The repository on GitHub has a different history (for example, an older upload from another folder).'
    if (YesNo '  Replace what is on GitHub with this folder?') { git push -u --force origin main; if ($LASTEXITCODE -ne 0) { Fail 'Upload failed.' } }
    else { Fail 'Upload cancelled. Run again and choose a new repository name.' }
}
Say '  ok' 'Green'

# ------------------------------------------------------------------ 6. build
Step 6 'Cloud build (Windows PC)'
$runId = $null
for ($i = 0; $i -lt 20 -and -not $runId; $i++) {
    Start-Sleep -Seconds 6
    $runs = (gh run list --repo $repo --workflow windows-build.yml --limit 1 --json databaseId,createdAt | Out-String) | ConvertFrom-Json
    if ($runs -and $runs.Count -gt 0 -and ([datetime]$runs[0].createdAt).ToUniversalTime() -ge $startedAt.AddSeconds(-30)) { $runId = $runs[0].databaseId }
    if (-not $runId -and $i -eq 3) { gh workflow run windows-build.yml --repo $repo --ref main 2>$null | Out-Null }
}
if (-not $runId) { Fail "The build did not start. Open https://github.com/$repo/actions and press 'Run workflow' on 'Windows build'." }
Say "  build started: https://github.com/$repo/actions/runs/$runId"
Say '  The first build installs Unity in the cloud and compiles every HDRP shader: about 60-90 minutes.'
Say '  Later builds reuse a cache and are faster. Progress below refreshes every 30 seconds.'
gh run watch $runId --repo $repo --interval 30 --exit-status
$ok = ($LASTEXITCODE -eq 0)

# ------------------------------------------------------------------ 7. result: release link, download, play
$url = "https://github.com/$repo/releases/latest"
if ($ok) {
    Write-Host ''
    Say '  READY' 'Green'
    Say "  Test link: $url" 'White'
    Set-Content -Path '.\PLAY-LINK.txt' -Value $url
    Step 7 'Downloading the build'
    $play = Join-Path $PSScriptRoot 'Play'
    if (Test-Path $play) { Get-ChildItem $play | Remove-Item -Recurse -Force -ErrorAction SilentlyContinue }
    New-Item -ItemType Directory -Force -Path $play | Out-Null
    gh release download --repo $repo --pattern 'NightShift-Windows.zip' --dir $play --clobber
    if ($LASTEXITCODE -ne 0) { Say "  Download failed - get it from $url" 'DarkYellow'; Start-Process $url }
    else {
        Expand-Archive -Path (Join-Path $play 'NightShift-Windows.zip') -DestinationPath $play -Force
        Remove-Item (Join-Path $play 'NightShift-Windows.zip') -Force
        $exe = Join-Path $play 'NightShift.exe'
        Say "  installed in $play" 'Green'
        Say '  Starting Night Shift ...' 'White'
        Start-Process $exe -WorkingDirectory $play
    }
} else {
    gh run view $runId --repo $repo --log-failed > '.\build-error-log.txt' 2>$null
    Write-Host ''
    Say '  The cloud build failed.' 'Red'
    Say '  The error log was saved as build-error-log.txt in this folder.'
    Say '  Send that file to Claude in the chat; once fixed, just double-click DEPLOY.bat again.'
    Say '  (If the log mentions licence activation: check 2-step verification is OFF on your Unity account,'
    Say '   log in once at unity.com, then run DEPLOY.bat again and choose to replace the Unity login.)'
    Start-Process 'notepad.exe' '.\build-error-log.txt'
}
Write-Host ''
Read-Host 'Press Enter to close'
