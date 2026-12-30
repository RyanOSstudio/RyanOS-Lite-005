# 还原 Windows 更新 + 陪玩查挂（DusmSvc / dusmtask）相关的系统状态
# 旧版 lite 005 曾关闭 更新相关服务/策略/计划任务 → 这里把已经被改过的机器恢复回 Windows 默认。
# 挂在 services.yml 的「配置驱动&服务」还原块里，每次部署都会执行（幂等）。
$ErrorActionPreference = 'SilentlyContinue'
$log = Join-Path $env:SystemRoot 'RyanOS\winupdate-restore.log'
try { Add-Content -Path $log -Value '' -ErrorAction Stop } catch { $log = Join-Path $env:TEMP 'winupdate-restore.log' }
function L($m) { try { Add-Content -Path $log -Value ("{0}  {1}" -f (Get-Date -Format 'yyyy-MM-dd HH:mm:ss'), $m) -Encoding UTF8 } catch {} }
function DelProp($path, $name) {
    try {
        if (Test-Path $path) {
            $it = Get-ItemProperty -Path $path -Name $name -ErrorAction SilentlyContinue
            if ($null -ne $it) { Remove-ItemProperty -Path $path -Name $name -Force -ErrorAction SilentlyContinue }
        }
    } catch {}
}
try { $ld = Split-Path -Parent $log; if (-not (Test-Path $ld)) { New-Item -ItemType Directory -Force -Path $ld | Out-Null } } catch {}
L '--- restore start ---'

try {
    # ---------- 1) 删掉旧版加的 Windows 更新策略键（回到 Windows 默认：自动更新） ----------
    if (Test-Path 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate') {
        Remove-Item 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate' -Recurse -Force -ErrorAction SilentlyContinue
        L 'removed WindowsUpdate policy key'
    }
    if (Test-Path 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\PreviewBuilds') {
        Remove-Item 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\PreviewBuilds' -Recurse -Force -ErrorAction SilentlyContinue
        L 'removed PreviewBuilds policy key'
    }
    # 驱动搜索 / UX / PolicyManager 中旧版加的排除项
    DelProp 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\DriverSearching' 'DontSearchWindowsUpdate'
    DelProp 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\DriverSearching' 'SearchOrderConfig'
    foreach ($p in @('HKLM:\SOFTWARE\Microsoft\WindowsUpdate\UX\Settings',
                     'HKLM:\SOFTWARE\Microsoft\PolicyManager\default\Update',
                     'HKLM:\SOFTWARE\Microsoft\PolicyManager\current\device\Update')) {
        DelProp $p 'ExcludeWUDriversInQualityUpdate'
        DelProp $p 'HideMCTLink'
    }
    DelProp 'HKLM:\SYSTEM\Setup\UpgradeNotification' 'UpgradeAvailable'
    DelProp 'HKLM:\SOFTWARE\Microsoft\WindowsSelfHost\UI\Visibility' 'HideInsiderPage'
    L 'cleaned WU policy/UX/driver-searching values'
} catch { L ('policy cleanup error: ' + $_.Exception.Message) }

# ---------- 1b) 还原 5 个被旧版禁用的服务启动类型（引擎内 svc 动作对这些受保护键 Access denied，这里用当前管理员改） ----------
try {
    $svcStarts = @{ 'UsoSvc' = 2; 'DoSvc' = 2; 'SysMain' = 2; 'WaaSMedicSvc' = 3; 'DusmSvc' = 2 }
    foreach ($k in $svcStarts.Keys) {
        $reg = "HKLM:\SYSTEM\CurrentControlSet\Services\$k"
        try { Set-ItemProperty -Path $reg -Name Start -Value $svcStarts[$k] -Force -ErrorAction Stop } catch {}
        $now = (Get-ItemProperty -Path $reg -Name Start -ErrorAction SilentlyContinue).Start
        L ("service start " + $k + " -> " + $svcStarts[$k] + " (now " + $now + ")")
    }
} catch { L ('service start error: ' + $_.Exception.Message) }

# ---------- 2) 还原 Windows 更新 / 更新协调 / DUSM 计划任务（重新启用） ----------
# 这些任务文件默认只有 SYSTEM 可写（Administrators 只读）→ 直接 Enable-ScheduledTask 会 Access denied。
# 先 takeown + icacls 拿到写权限，再逐个按名字启用（不做全量枚举，避免某些机器 Get-ScheduledTask 卡死）。
try {
    $taskRoots = @("$env:SystemRoot\System32\Tasks\Microsoft\Windows\UpdateOrchestrator",
                   "$env:SystemRoot\System32\Tasks\Microsoft\Windows\WaaSMedic",
                   "$env:SystemRoot\System32\Tasks\Microsoft\Windows\WindowsUpdate",
                   "$env:SystemRoot\System32\Tasks\Microsoft\Windows\DUSM")
    foreach ($d in $taskRoots) {
        if (Test-Path $d) {
            & takeown.exe /f $d /r /d y 2>$null | Out-Null
            & icacls.exe $d /grant 'Administrators:F' /t /c /q 2>$null | Out-Null
        }
    }
    L 'task folders: takeown + icacls Administrators:F done'

    $groups = @(
        @{ Path = '\Microsoft\Windows\WaaSMedic\'; Names = @('PerformRemediation') },
        @{ Path = '\Microsoft\Windows\UpdateOrchestrator\'; Names = @('Schedule Work','Schedule Scan Static Task','Schedule Scan','Schedule Wake To Work','Start Oobe Expedite Work','Report Policies','UUS Failover Task','StartOobeAppsScanAfterUpdate','StartOobeAppsScan_LicenseAccepted') },
        @{ Path = '\Microsoft\Windows\WindowsUpdate\'; Names = @('Scheduled Start','Refresh Group Policy Cache') },
        @{ Path = '\Microsoft\Windows\DUSM\'; Names = @('dusmtask') }
    )
    $enabled = 0; $failed = 0; $already = 0; $missing = 0
    foreach ($g in $groups) {
        foreach ($n in $g.Names) {
            try {
                $t = Get-ScheduledTask -TaskName $n -TaskPath $g.Path -ErrorAction SilentlyContinue
                if ($null -eq $t) { $missing++; continue }
                if ($t.State -eq 'Disabled') {
                    Enable-ScheduledTask -TaskName $n -TaskPath $g.Path -ErrorAction Stop | Out-Null
                    $enabled++
                } else { $already++ }
            } catch { $failed++ }
        }
    }
    L ("scheduled tasks: enabled=" + $enabled + " already=" + $already + " failed=" + $failed + " missing=" + $missing)
} catch { L ('task enable error: ' + $_.Exception.Message) }

L 'done'
