powercfg -import "%windir%\pows\RyanOS-Intel.pow" c06825f9-80a0-4beb-9c81-de332809e623
powercfg /s c06825f9-80a0-4beb-9c81-de332809e623

::Disabling powersaving features（单遍遍历 Enum 树，一次性处理全部关键字）
powershell -NoProfile -ExecutionPolicy Bypass -Command "$names='EnhancedPowerManagementEnabled','AllowIdleIrpInD3','EnableSelectiveSuspend','DeviceSelectiveSuspended','SelectiveSuspendEnabled','SelectiveSuspendOn','WaitWakeEnabled','D3ColdSupported','WdfDirectedPowerTransitionEnable','EnableIdlePowerManagement','IdleInWorkingState'; foreach($k in (Get-ChildItem 'Registry::HKLM\SYSTEM\CurrentControlSet\Enum' -Recurse -ErrorAction SilentlyContinue)){ try { $m=$k.GetValueNames() | Where-Object { $names -contains $_ }; foreach($n in $m){ Set-ItemProperty -Path $k.PSPath -Name $n -Value 0 -Type DWord -ErrorAction SilentlyContinue } } catch {} }"
