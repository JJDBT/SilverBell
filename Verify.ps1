[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [ValidateNotNullOrEmpty()]
    [string]$Root,
    [string]$ExpectedVersion
)

Set-StrictMode -Version 2.0
$ErrorActionPreference = 'Stop'

if (!$ExpectedVersion) {
    $ExpectedVersion=[regex]::Match((Get-Content (Join-Path $PSScriptRoot 'source/Release.cs') -Raw),'Version="(\d+\.\d+\.\d+)"').Groups[1].Value
    if(!$ExpectedVersion){throw 'Missing release version'}
}
$script:Failures = New-Object System.Collections.Generic.List[string]

function Add-Failure {
    param([Parameter(Mandatory = $true)][string]$Message)
    [void]$script:Failures.Add($Message)
}

function Get-PropertyValue {
    param(
        [Parameter(Mandatory = $true)][AllowNull()]$Object,
        [Parameter(Mandatory = $true)][string]$Name
    )

    if ($null -eq $Object) {
        return $null
    }

    $property = $Object.PSObject.Properties[$Name]
    if ($null -eq $property) {
        return $null
    }

    return $property.Value
}

function Test-PropertyExists {
    param(
        [Parameter(Mandatory = $true)][AllowNull()]$Object,
        [Parameter(Mandatory = $true)][string]$Name
    )

    if ($null -eq $Object) {
        return $false
    }

    return ($null -ne $Object.PSObject.Properties[$Name])
}

function Read-JsonFile {
    param(
        [Parameter(Mandatory = $true)][string]$Path,
        [Parameter(Mandatory = $true)][string]$Label
    )

    if (-not (Test-Path -LiteralPath $Path -PathType Leaf)) {
        Add-Failure "$Label not found: $Path"
        return $null
    }

    try {
        $raw = Get-Content -LiteralPath $Path -Encoding UTF8 -Raw -ErrorAction Stop
        if ([string]::IsNullOrWhiteSpace($raw)) {
            Add-Failure "$Label is empty: $Path"
            return $null
        }

        return ($raw | ConvertFrom-Json -ErrorAction Stop)
    }
    catch {
        Add-Failure "$Label is not valid JSON: $($_.Exception.Message)"
        return $null
    }
}

if (-not (Test-Path -LiteralPath $Root -PathType Container)) {
    Write-Output "FAIL: Root directory not found: $Root"
    exit 1
}

$basePath = (Resolve-Path -LiteralPath $Root -ErrorAction Stop).ProviderPath

$marketplacePath = Join-Path -Path $basePath -ChildPath '.agents\plugins\marketplace.json'
$marketplace = Read-JsonFile -Path $marketplacePath -Label 'Marketplace manifest'

if ($null -ne $marketplace) {
    $marketplaceName = Get-PropertyValue -Object $marketplace -Name 'name'
    if (-not (Test-PropertyExists -Object $marketplace -Name 'name') -or $marketplaceName -ne 'silverbell-local') {
        Add-Failure "Marketplace name must be 'silverbell-local'."
    }

    if (-not (Test-PropertyExists -Object $marketplace -Name 'plugins')) {
        Add-Failure "Marketplace manifest is missing 'plugins'."
    }
    else {
        $pluginsValue = Get-PropertyValue -Object $marketplace -Name 'plugins'
        $matchedPlugin = $false

        if ($null -ne $pluginsValue) {
            foreach ($plugin in @($pluginsValue)) {
                if ($null -eq $plugin) {
                    continue
                }

                $pluginName = Get-PropertyValue -Object $plugin -Name 'name'
                if ($pluginName -ne 'silverbell') {
                    continue
                }

                $source = Get-PropertyValue -Object $plugin -Name 'source'
                $sourcePath = Get-PropertyValue -Object $source -Name 'path'
                if ((Test-PropertyExists -Object $source -Name 'path') -and $sourcePath -eq './plugins/silverbell') {
                    $matchedPlugin = $true
                    break
                }
            }
        }

        if (-not $matchedPlugin) {
            Add-Failure "Marketplace must contain a 'silverbell' plugin with source.path './plugins/silverbell'."
        }
    }
}

$pluginJsonPath = Join-Path -Path $basePath -ChildPath 'plugins\silverbell\.codex-plugin\plugin.json'
$pluginJson = Read-JsonFile -Path $pluginJsonPath -Label 'Plugin manifest'

if ($null -ne $pluginJson) {
    $pluginJsonName = Get-PropertyValue -Object $pluginJson -Name 'name'
    if (-not (Test-PropertyExists -Object $pluginJson -Name 'name') -or $pluginJsonName -ne 'silverbell') {
        Add-Failure "Plugin manifest name must be 'silverbell'."
    }
}

$exePath = Join-Path -Path $basePath -ChildPath 'plugins\silverbell\bin\DragonDock.exe'
if (-not (Test-Path -LiteralPath $exePath -PathType Leaf)) {
    Add-Failure "Required file not found: $exePath"
}

$skillPath = Join-Path -Path $basePath -ChildPath 'plugins\silverbell\skills\silverbell\SKILL.md'
if (-not (Test-Path -LiteralPath $skillPath -PathType Leaf)) {
    Add-Failure "Required file not found: $skillPath"
}

if ($ExpectedVersion) {
    if ($pluginJson.version -ne $ExpectedVersion) { Add-Failure 'Plugin version mismatch' }
    if (Test-Path -LiteralPath (Join-Path $basePath 'plugins\silverbell\bin\SilverBellWindow.exe')) { Add-Failure 'Login watcher forbidden' }
    $bridge = (Read-JsonFile -Path (Join-Path $basePath 'plugins\silverbell\.mcp.json') -Label 'MCP').mcpServers.silverbell
    if ($bridge.command -cne './bin/DragonDock.exe' -or $bridge.cwd -ne '.' -or $bridge.args.Count -ne 1 -or $bridge.args[0] -ne '--mcp') { Add-Failure 'Unexpected local server entry' }
    foreach($name in 'DragonDock.exe'){
        $path = Join-Path $basePath "plugins\silverbell\bin\$name"
        if (!(Test-Path -LiteralPath $path) -or [Reflection.AssemblyName]::GetAssemblyName($path).Version.ToString(3) -ne $ExpectedVersion) {
            Add-Failure "Missing or stale binary $name"
        }
    }
}
if ($script:Failures.Count -eq 0) {
    Write-Output "PASS: silverbell package verification succeeded."
    exit 0
}

foreach ($failure in $script:Failures) {
    Write-Output "FAIL: $failure"
}
Write-Output "RESULT: $($script:Failures.Count) check(s) failed."
exit 1

