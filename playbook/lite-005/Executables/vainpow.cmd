@echo off
SETLOCAL EnableDelayedExpansion
powercfg -import "%windir%\pows\RyanOS-AMD.pow" 77777777-7777-7777-7777-777777777777 >nul 2>&1
powercfg -SETACTIVE "77777777-7777-7777-7777-777777777777" >nul 2>&1
powercfg -delete 381b4222-f694-41f0-9685-ff5bb260df2e >nul 2>&1
powercfg -delete 8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c  >nul 2>&1
powercfg -delete a1841308-3541-4fab-bc81-f71556f20b4a >nul 2>&1

::Disabling powersaving features（单遍遍历 Enum 树）
powershell -NoProfile -ExecutionPolicy Bypass -Command "$names='EnhancedPowerManagementEnabled','AllowIdleIrpInD3','EnableSelectiveSuspend','DeviceSelectiveSuspended','SelectiveSuspendEnabled','SelectiveSuspendOn','WaitWakeEnabled','D3ColdSupported','WdfDirectedPowerTransitionEnable','EnableIdlePowerManagement','IdleInWorkingState','WakeEnabled'; foreach($k in (Get-ChildItem 'Registry::HKLM\SYSTEM\CurrentControlSet\Enum' -Recurse -ErrorAction SilentlyContinue)){ try { $m=$k.GetValueNames() | Where-Object { $names -contains $_ }; foreach($n in $m){ Set-ItemProperty -Path $k.PSPath -Name $n -Value 0 -Type DWord -ErrorAction SilentlyContinue } } catch {} }"
