& {
[Console]::OutputEncoding = [Text.Encoding]::UTF8
$ErrorActionPreference = 'SilentlyContinue'
$ProgressPreference = 'SilentlyContinue'
$inv = New-Object System.Collections.ArrayList
$win = New-Object System.Collections.ArrayList
$drv = New-Object System.Collections.ArrayList
$apps = New-Object System.Collections.ArrayList
$bad = New-Object System.Collections.ArrayList
$err = New-Object System.Collections.ArrayList
function Add-Inv([string]$g, [string]$k, $v) { if ($null -ne $v -and ([string]$v).Trim() -ne '') { [void]$inv.Add(@($g, $k, ([string]$v).Trim())) } }
function Go([double]$n) { if ($n -ge 1000) { '{0:N1} To' -f ($n / 1000) } else { '{0:N0} Go' -f $n } }

# ---------- 1. Inventaire ----------
Write-Host '@@STEP@@inv'
try {
  $os = Get-CimInstance Win32_OperatingSystem
  $cv = Get-ItemProperty 'HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion'
  $ver = if ($cv.DisplayVersion) { $cv.DisplayVersion } else { $cv.ReleaseId }
  Add-Inv 'Windows' 'Édition' (([string]$os.Caption) -replace '^Microsoft ', '')
  Add-Inv 'Windows' 'Version' ($ver + ' (build ' + $cv.CurrentBuild + '.' + $cv.UBR + ')')
  Add-Inv 'Windows' 'Nom du PC' $env:COMPUTERNAME
  if ($os.LastBootUpTime) { $up = (Get-Date) - $os.LastBootUpTime; Add-Inv 'Windows' 'Allumé depuis' ('{0} j {1} h {2} min' -f $up.Days, $up.Hours, $up.Minutes) }
  if ($os.InstallDate) { Add-Inv 'Windows' 'Installé le' $os.InstallDate.ToString('dd/MM/yyyy') }

  $cpu = Get-CimInstance Win32_Processor | Select-Object -First 1
  Add-Inv 'Processeur' 'Modèle' (([string]$cpu.Name) -replace '\s+', ' ')
  Add-Inv 'Processeur' 'Cœurs / threads' ([string]$cpu.NumberOfCores + ' / ' + [string]$cpu.NumberOfLogicalProcessors)
  if ($cpu.MaxClockSpeed) { Add-Inv 'Processeur' 'Fréquence' ('{0:N2} GHz' -f ($cpu.MaxClockSpeed / 1000)) }

  $cs = Get-CimInstance Win32_ComputerSystem
  $bb = Get-CimInstance Win32_BaseBoard
  $bios = Get-CimInstance Win32_BIOS
  Add-Inv 'Carte mère' 'Modèle' (([string]$bb.Manufacturer + ' ' + [string]$bb.Product).Trim())
  if ($cs.Model -and $cs.Model -notmatch 'To be filled|System Product') { Add-Inv 'Carte mère' 'PC' (([string]$cs.Manufacturer + ' ' + [string]$cs.Model).Trim()) }
  $bd = if ($bios.ReleaseDate) { ' du ' + $bios.ReleaseDate.ToString('dd/MM/yyyy') } else { '' }
  Add-Inv 'Carte mère' 'BIOS' ([string]$bios.SMBIOSBIOSVersion + $bd)
  try { $sb = Confirm-SecureBootUEFI -ErrorAction Stop; Add-Inv 'Carte mère' 'Démarrage sécurisé' $(if ($sb) { 'Activé' } else { 'Désactivé' }) } catch {}

  $mods = @(Get-CimInstance Win32_PhysicalMemory)
  $tot = ($mods | Measure-Object -Property Capacity -Sum).Sum
  if ($tot) { Add-Inv 'Mémoire' 'Total' ('{0:N0} Go' -f ($tot / 1GB)) }
  if ($mods.Count) {
    $sp = ($mods | Where-Object { $_.ConfiguredClockSpeed } | Select-Object -First 1).ConfiguredClockSpeed
    Add-Inv 'Mémoire' 'Barrettes' ([string]$mods.Count + ' × ' + ('{0:N0} Go' -f ($mods[0].Capacity / 1GB)) + $(if ($sp) { ' à ' + $sp + ' MT/s' } else { '' }))
    $mk = (($mods | ForEach-Object { ([string]$_.Manufacturer).Trim() } | Where-Object { $_ -and $_ -notmatch '^(Unknown|0+)$' } | Select-Object -Unique) -join ', ')
    Add-Inv 'Mémoire' 'Marque' $mk
  }
  $free = [math]::Round($os.FreePhysicalMemory / 1MB, 1)
  Add-Inv 'Mémoire' 'Libre maintenant' ('{0:N1} Go' -f $free)

  $vk = 'HKLM:\SYSTEM\CurrentControlSet\Control\Class\{4d36e968-e325-11ce-bfc1-08002be10318}'
  $vram = @{}
  Get-ChildItem $vk -ErrorAction SilentlyContinue | ForEach-Object {
    $p = Get-ItemProperty $_.PSPath -ErrorAction SilentlyContinue
    if ($p.DriverDesc -and $p.'HardwareInformation.qwMemorySize') { $vram[[string]$p.DriverDesc] = [double]$p.'HardwareInformation.qwMemorySize' }
  }
  foreach ($v in @(Get-CimInstance Win32_VideoController)) {
    if ([string]$v.Name -match 'Basic Display|Virtual|Parsec|Meta |Remote') { continue }
    $d = if ($v.DriverDate) { ' du ' + $v.DriverDate.ToString('dd/MM/yyyy') } else { '' }
    $m = if ($vram.ContainsKey([string]$v.Name)) { ' · ' + ('{0:N0} Go' -f ($vram[[string]$v.Name] / 1GB)) } elseif ($v.AdapterRAM -gt 0) { ' · ' + ('{0:N0} Go' -f ($v.AdapterRAM / 1GB)) } else { '' }
    Add-Inv 'Carte graphique' ([string]$v.Name) ('Pilote ' + $v.DriverVersion + $d + $m)
    if ($v.CurrentHorizontalResolution) { Add-Inv 'Écrans' ([string]$v.Name) ([string]$v.CurrentHorizontalResolution + ' × ' + [string]$v.CurrentVerticalResolution + ' à ' + [string]$v.CurrentRefreshRate + ' Hz') }
  }

  foreach ($pd in @(Get-PhysicalDisk)) {
    $t = if ([string]$pd.BusType -eq 'NVMe') { 'SSD NVMe' } elseif ([string]$pd.MediaType -eq 'SSD') { 'SSD' } elseif ([string]$pd.MediaType -eq 'HDD') { 'Disque dur' } else { [string]$pd.BusType }
    $h = switch ([string]$pd.HealthStatus) { 'Healthy' { 'en bonne santé' } 'Warning' { 'à surveiller' } 'Unhealthy' { 'en mauvais état' } default { '' } }
    Add-Inv 'Stockage' ([string]$pd.FriendlyName) ($t + ' · ' + (Go ($pd.Size / 1e9)) + $(if ($h) { ' · ' + $h } else { '' }))
  }
  foreach ($vol in @(Get-Volume | Where-Object { $_.DriveLetter -and $_.DriveType -eq 'Fixed' -and $_.Size -gt 0 } | Sort-Object DriveLetter)) {
    $pct = [math]::Round(100 * $vol.SizeRemaining / $vol.Size)
    Add-Inv 'Stockage' ('Lecteur ' + $vol.DriveLetter + ':') ((Go ($vol.SizeRemaining / 1e9)) + ' libres sur ' + (Go ($vol.Size / 1e9)) + ' (' + $pct + ' %)')
  }

  foreach ($n in @(Get-NetAdapter -Physical | Where-Object { $_.Status -eq 'Up' })) { Add-Inv 'Réseau' ([string]$n.InterfaceDescription) ([string]$n.LinkSpeed) }
  foreach ($s in @(Get-CimInstance Win32_SoundDevice | Where-Object { $_.Status -eq 'OK' } | Select-Object -First 4)) { Add-Inv 'Son' ([string]$s.Name) ([string]$s.Manufacturer) }

  foreach ($p in @(Get-CimInstance Win32_PnPEntity | Where-Object { $_.ConfigManagerErrorCode -and $_.ConfigManagerErrorCode -ne 0 -and $_.ConfigManagerErrorCode -ne 22 })) {
    $nm = if ($p.Name) { [string]$p.Name } else { [string]$p.DeviceID }
    [void]$bad.Add([pscustomobject]@{ n = $nm; c = [int]$p.ConfigManagerErrorCode; cl = [string]$p.PNPClass })
  }
} catch { [void]$err.Add('inv: ' + $_.Exception.Message) }

# ---------- 2. Windows Update (mises à jour et pilotes) ----------
Write-Host '@@STEP@@wu'
try {
  $ses = New-Object -ComObject Microsoft.Update.Session
  $ses.ClientApplicationID = 'Brawk Opti'
  $res = $ses.CreateUpdateSearcher().Search('IsInstalled=0 and IsHidden=0')
  foreach ($u in $res.Updates) {
    $o = [ordered]@{ id = [string]$u.Identity.UpdateID; t = [string]$u.Title; mb = [math]::Round([double]$u.MaxDownloadSize / 1MB, 1); kb = (@($u.KBArticleIDs) -join ','); sev = [string]$u.MsrcSeverity; rb = [bool]$u.RebootRequired }
    $cats = @($u.Categories | ForEach-Object { [string]$_.Name })
    $o.cat = ($cats -join ', ')
    if ([int]$u.Type -eq 2) {
      $o.m = [string]$u.DriverManufacturer; $o.c = [string]$u.DriverClass; $o.mo = [string]$u.DriverModel
      if ($u.DriverVerDate) { $o.d = ([datetime]$u.DriverVerDate).ToString('yyyy-MM-dd') }
      [void]$drv.Add([pscustomobject]$o)
    } else { [void]$win.Add([pscustomobject]$o) }
  }
} catch { [void]$err.Add('wu: ' + $_.Exception.Message) }
Write-Host ('@@COUNT@@wu|' + $win.Count + '|' + $drv.Count)

# ---------- 3. Logiciels (winget) ----------
Write-Host '@@STEP@@apps'
$wg = $false
try {
  if (Get-Command winget -ErrorAction SilentlyContinue) {
    $wg = $true
    $job = Start-Job -ScriptBlock { [Console]::OutputEncoding = [Text.Encoding]::UTF8; & winget upgrade --accept-source-agreements --disable-interactivity 2>$null }
    $raw = @()
    if (Wait-Job $job -Timeout 150) { $raw = @(Receive-Job $job) } else { Stop-Job $job; [void]$err.Add('apps: winget ne répond pas') }
    Remove-Job $job -Force
    $lines = @($raw | ForEach-Object { ([string]$_ -split '[\r\x08]')[-1] })
    $sep = -1
    for ($i = 0; $i -lt $lines.Count; $i++) { if ($lines[$i] -match '^\s*-{10,}\s*$') { $sep = $i; break } }
    if ($sep -ge 1) {
      $h = $lines[$sep - 1]
      $starts = @(0)
      for ($i = 1; $i -lt $h.Length; $i++) { if ($h[$i] -ne ' ' -and $h[$i - 1] -eq ' ') { $starts += $i } }
      if ($starts.Count -ge 4) {
        for ($i = $sep + 1; $i -lt $lines.Count; $i++) {
          $l = $lines[$i]
          if ($l.Trim() -eq '') { break }
          if ($l.Length -le $starts[3]) { continue }
          $cut = { param($a, $b) if ($a -ge $l.Length) { '' } elseif ($b -lt 0 -or $b -gt $l.Length) { $l.Substring($a).Trim() } else { $l.Substring($a, $b - $a).Trim() } }
          $nm = & $cut 0 $starts[1]
          $id = & $cut $starts[1] $starts[2]
          $cur = & $cut $starts[2] $starts[3]
          $new = & $cut $starts[3] $(if ($starts.Count -ge 5) { $starts[4] } else { -1 })
          if ($id -eq '' -or $id -match '\s' -or $new -eq '') { continue }
          # launchers de jeux et Edge : ils se mettent à jour tout seuls, winget les casse parfois (Epic -> erreur 1603)
          if ($id -match '^(EpicGames\.|Valve\.Steam|Blizzard\.|ElectronicArts\.|Ubisoft\.|RiotGames\.|Rockstar|GOG\.|Amazon\.Games|Microsoft\.Edge|Microsoft\.EdgeWebView2)') { continue }
          [void]$apps.Add([pscustomobject]@{ id = $id; t = $nm; cur = $cur; new = $new })
        }
      }
    }
  }
} catch { [void]$err.Add('apps: ' + $_.Exception.Message) }

$r = [ordered]@{ v = 1; wg = $wg; inv = @($inv); win = @($win); drv = @($drv); apps = @($apps); bad = @($bad); err = @($err) }
[Console]::Out.Write('@@JSON@@' + ($r | ConvertTo-Json -Depth 5 -Compress))
}
