param(
  [Parameter(Mandatory)][ValidateSet('Init','Migrate','Seed','Backup','Restore','Smoke','Stop')][string]$Action,
  [Parameter(Mandatory)][string]$PrivateRoot,
  [string]$Database = 'mealtrace_demo_golden',
  [int]$Port = 0,
  [string]$BackupFile
)
$ErrorActionPreference = 'Stop'
$pg = 'C:\Program Files\PostgreSQL\18\bin'
$repo = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$root = [IO.Path]::GetFullPath($PrivateRoot).TrimEnd('\')
$manifest = Join-Path $root 'private-identity.json'
$cluster = Join-Path $root 'cluster'
$user = 'mealtrace_demo_private'
if ($root.StartsWith($repo + '\',[StringComparison]::OrdinalIgnoreCase)) { throw 'PrivateRoot must be outside the repository.' }
if ($Database -notmatch '^mealtrace_demo_(golden|laptop_[1-5])$') { throw 'Database is outside the private demo allowlist.' }
if (!(Test-Path (Join-Path $pg 'psql.exe'))) { throw 'PostgreSQL 18 binaries are missing.' }
if ([string]::IsNullOrWhiteSpace($env:MEALTRACE_DEMO_PASSWORD)) { throw 'Set MEALTRACE_DEMO_PASSWORD in this process; never commit it.' }
$env:PGPASSWORD = $env:MEALTRACE_DEMO_PASSWORD
function Pg([string]$db,[string]$sql) {
  $queryFile = Join-Path $root ('query-' + [guid]::NewGuid().ToString('N') + '.sql')
  [IO.File]::WriteAllText($queryFile, $sql, [Text.UTF8Encoding]::new($false))
  try { $v = & (Join-Path $pg 'psql.exe') -X -qAt -v ON_ERROR_STOP=1 -h 127.0.0.1 -p $script:port -U $user -d $db -f $queryFile }
  finally { Remove-Item -LiteralPath $queryFile -ErrorAction SilentlyContinue }
  if ($LASTEXITCODE -ne 0) { throw "psql failed for $db" }
  return ($v | Out-String).Trim()
}
function Check-Private {
  if (!(Test-Path -LiteralPath $manifest)) { throw 'Private identity manifest missing.' }
  $m = Get-Content -LiteralPath $manifest -Raw | ConvertFrom-Json
  if ($m.host -cne '127.0.0.1' -or $m.user -cne $user -or $m.port -eq 5432 -or $m.port -lt 1024 -or $m.dataDirectory -cne $cluster -or $m.token -notmatch '^[0-9a-f-]{36}$') { throw 'Private identity mismatch.' }
  if ($Port -ne 0 -and $Port -ne [int]$m.port) { throw 'Requested port does not match private identity.' }
  $script:port = [int]$m.port
  $data = Pg 'postgres' 'SHOW data_directory'
  $who = Pg 'postgres' 'SELECT current_user'
  $serverPort = Pg 'postgres' 'SELECT inet_server_port()'
  $token = Pg 'postgres' 'SELECT token FROM __mealtrace_demo_identity'
  if ([IO.Path]::GetFullPath($data).TrimEnd('\') -cne $cluster -or $who -cne $user -or $serverPort -ne "$script:port" -or $token -cne $m.token) { throw 'Connected server is not the recorded private cluster.' }
  if ((Pg 'postgres' 'SELECT inet_server_addr()') -cne '127.0.0.1') { throw 'Server is not loopback-only.' }
}
function Check-Database([string]$db) {
  Check-Private
  if ((Pg 'postgres' "SELECT count(*) FROM pg_database WHERE datname='$db'") -cne '1') { throw "Database $db is missing." }
  if ((Pg $db 'SELECT current_database()') -cne $db) { throw 'Database identity mismatch.' }
}
if ($Action -eq 'Init') {
  if ($Port -le 1024 -or $Port -eq 5432 -or $Port -gt 65535) { throw 'Use an explicit high private port other than 5432.' }
  if (Test-Path -LiteralPath $root) { throw 'PrivateRoot already exists; refusing to reuse or reset it.' }
  New-Item -ItemType Directory -Path $root | Out-Null
  $pwfile = Join-Path $root 'initdb-password.tmp'
  try {
    Set-Content -LiteralPath $pwfile -Value $env:MEALTRACE_DEMO_PASSWORD -NoNewline -Encoding ascii
    & (Join-Path $pg 'initdb.exe') -D $cluster -U $user -A scram-sha-256 "--pwfile=$pwfile" --encoding=UTF8 --locale=C | Out-Null
    if ($LASTEXITCODE -ne 0) { throw 'initdb failed.' }
  } finally { Remove-Item -LiteralPath $pwfile -ErrorAction SilentlyContinue }
  $startArgs = "-D `"$cluster`" -l `"$(Join-Path $root 'postgres.log')`" -o `"-h 127.0.0.1 -p $Port`" -w start"
  $start = Start-Process -FilePath (Join-Path $pg 'pg_ctl.exe') -ArgumentList $startArgs -WindowStyle Hidden -PassThru -RedirectStandardOutput (Join-Path $root 'pgctl-start.log')
  $ready = $false
  for ($i=0; $i -lt 40; $i++) {
    & (Join-Path $pg 'pg_isready.exe') -h 127.0.0.1 -p $Port -U $user -q
    if ($LASTEXITCODE -eq 0) { $ready = $true; break }
    Start-Sleep -Milliseconds 500
  }
  if (!$ready) { throw 'Private server start failed.' }
  $script:port = $Port
  $token = [guid]::NewGuid().ToString()
  Pg 'postgres' "CREATE TABLE __mealtrace_demo_identity(token text NOT NULL); INSERT INTO __mealtrace_demo_identity VALUES ('$token')" | Out-Null
  @{host='127.0.0.1';port=$Port;user=$user;dataDirectory=$cluster;token=$token;sourceSha='a8f4520dda2c35a5eeba0ee5d46e43563617af25'} | ConvertTo-Json | Set-Content -LiteralPath $manifest
  Check-Private
  if ((Pg 'postgres' "SELECT count(*) FROM pg_database WHERE datname='$Database'") -ne '0') { throw 'Target database already exists.' }
  Pg 'postgres' "CREATE DATABASE $Database" | Out-Null
  Write-Output "INIT PASS host=127.0.0.1 port=$Port user=$user database=$Database"
  exit
}
Check-Private
if ($Action -eq 'Stop') {
  & (Join-Path $pg 'pg_ctl.exe') -D $cluster -m fast -w stop
  if ($LASTEXITCODE -ne 0) { throw 'Private stop failed.' }
  Write-Output 'STOP PASS'
  exit
}
if ($Action -eq 'Restore') {
  if ($Database -eq 'mealtrace_demo_golden') { throw 'Restore targets only laptop_1 through laptop_5.' }
  if (!$BackupFile -or !(Test-Path -LiteralPath $BackupFile)) { throw 'Backup file missing.' }
  if ((Pg 'postgres' "SELECT count(*) FROM pg_database WHERE datname='$Database'") -ne '0') { throw 'Restore target already exists; refusing replacement.' }
  Pg 'postgres' "CREATE DATABASE $Database" | Out-Null
  & (Join-Path $pg 'pg_restore.exe') -h 127.0.0.1 -p $script:port -U $user -d $Database --exit-on-error --no-owner --no-privileges $BackupFile
  if ($LASTEXITCODE -ne 0) { throw 'Restore failed; inspect the new private target.' }
  Check-Database $Database
  Write-Output "RESTORE PASS database=$Database"
  exit
}
Check-Database $Database
if ($Action -eq 'Migrate') {
  if ($Database -ne 'mealtrace_demo_golden') { throw 'Only the golden DB may be migrated.' }
  $cs = "Host=127.0.0.1;Port=$script:port;Database=$Database;Username=$user;Password=$env:MEALTRACE_DEMO_PASSWORD;Pooling=false;SSL Mode=Disable"
  $env:ConnectionStrings__MealTrace = $cs
  Push-Location $repo
  try { dotnet ef database update --project be/src/MealTrace.Infrastructure --startup-project be/src/MealTrace.Api --configuration Release }
  finally { Pop-Location; Remove-Item Env:ConnectionStrings__MealTrace -ErrorAction SilentlyContinue }
  if ($LASTEXITCODE -ne 0) { throw 'Migration failed.' }
  Write-Output "MIGRATE PASS applied=$(Pg $Database 'SELECT count(*) FROM "__EFMigrationsHistory"')"
} elseif ($Action -eq 'Seed') {
  if ($Database -ne 'mealtrace_demo_golden') { throw 'Only the golden DB may be seeded.' }
  if ((Pg $Database 'SELECT count(*) FROM "__EFMigrationsHistory"') -ne '30') { throw 'Expected 30 applied migrations before seed.' }
  if ((Pg $Database 'SELECT count(*) FROM "Classes"') -ne '0') { throw 'Seed target is not empty.' }
  & (Join-Path $pg 'psql.exe') -X -v ON_ERROR_STOP=1 -h 127.0.0.1 -p $script:port -U $user -d $Database -f (Join-Path $PSScriptRoot 'golden.sql') | Out-Null
  if ($LASTEXITCODE -ne 0) { throw 'Seed failed.' }
  Write-Output "SEED PASS sha256=$((Get-FileHash (Join-Path $PSScriptRoot 'golden.sql') -Algorithm SHA256).Hash)"
} elseif ($Action -eq 'Backup') {
  if ($Database -ne 'mealtrace_demo_golden') { throw 'Only the golden DB may be backed up.' }
  if (!$BackupFile -or (Test-Path -LiteralPath $BackupFile)) { throw 'Supply a new backup path outside the repository.' }
  if ([IO.Path]::GetFullPath($BackupFile).StartsWith($repo + '\',[StringComparison]::OrdinalIgnoreCase)) { throw 'Backup must be outside the repository.' }
  & (Join-Path $pg 'pg_dump.exe') -Fc -h 127.0.0.1 -p $script:port -U $user -d $Database -f $BackupFile
  if ($LASTEXITCODE -ne 0) { throw 'Backup failed.' }
  Write-Output "BACKUP PASS sha256=$((Get-FileHash $BackupFile -Algorithm SHA256).Hash)"
} elseif ($Action -eq 'Smoke') {
  $result = & (Join-Path $pg 'psql.exe') -X -qAt -v ON_ERROR_STOP=1 -h 127.0.0.1 -p $script:port -U $user -d $Database -f (Join-Path $PSScriptRoot 'smoke.sql')
  if ($LASTEXITCODE -ne 0 -or ($result | Out-String).Trim() -cne 'SMOKE PASS') { throw "Smoke failed: $result" }
  Write-Output "SMOKE PASS database=$Database migrations=$(Pg $Database 'SELECT count(*) FROM "__EFMigrationsHistory"')"
}
