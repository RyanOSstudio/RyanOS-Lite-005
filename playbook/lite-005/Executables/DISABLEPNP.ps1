param (
	[switch]$Opt,
	[switch]$Deepopt,
	[switch]$Acpiopt
)

if ($Opt) {
$devices = @(
	"Microsoft GS Wavetable Synth",
	"NDIS Virtual Network Adapter Enumerator",
	"Microsoft Virtual Drive Enumerator",
	"UMBus Root Bus Enumerator"
)
Get-PnpDevice -FriendlyName $devices -ErrorAction Ignore | Disable-PnpDevice -Confirm:$false -ErrorAction Ignore
}

if ($Deepopt) {
$devices = @(
	"Intel(R) Platform Monitoring Technology Device",
	"Composite Bus Enumerator"
)
Get-PnpDevice -FriendlyName $devices -ErrorAction Ignore | Disable-PnpDevice -Confirm:$false -ErrorAction Ignore
}

if ($Acpiopt) {
$devices = @(
	"ACPI Processor Aggregator",
	"ACPI Wake Alarm",
	"ACPI Thermal Zone",
	"Microsoft Windows Management Interface for ACPI"
)
Get-PnpDevice -FriendlyName $devices -ErrorAction Ignore | Disable-PnpDevice -Confirm:$false -ErrorAction Ignore
}