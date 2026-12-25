# Checks that a release zip has the folder and the files PowerToys Run needs.
param(
    [Parameter(Mandatory)] [string] $Zip,
    [Parameter(Mandatory)] [string] $Version
)
$ErrorActionPreference = 'Stop'

Add-Type -AssemblyName System.IO.Compression.FileSystem
$archive = [IO.Compression.ZipFile]::OpenRead((Resolve-Path $Zip))
try {
    $files = @($archive.Entries | Where-Object Name | ForEach-Object { $_.FullName.Replace('\', '/') } | Sort-Object)
    $expected = @(
        'Winget/Community.PowerToys.Run.Plugin.Winget.deps.json'
        'Winget/Community.PowerToys.Run.Plugin.Winget.dll'
        'Winget/Images/Winget.dark.png'
        'Winget/Images/Winget.light.png'
        'Winget/LICENSE'
        'Winget/Microsoft.Management.Deployment.CsWinRTProjection.dll'
        'Winget/Microsoft.Management.Deployment.InProc.dll'
        'Winget/NOTICE.txt'
        'Winget/WindowsPackageManager.dll'
        'Winget/plugin.json'
    )

    # Also catches DLLs of PowerToys: a second copy of them stops the plugin from loading.
    $difference = Compare-Object $expected $files
    if ($difference) {
        throw "Wrong files in ${Zip}:`n$($difference | ForEach-Object { "$($_.SideIndicator) $($_.InputObject)" } | Out-String)"
    }

    $entry = $archive.Entries | Where-Object { $_.FullName.Replace('\', '/') -eq 'Winget/plugin.json' }
    $reader = [IO.StreamReader]::new($entry.Open())
    $plugin = $reader.ReadToEnd() | ConvertFrom-Json
    $reader.Dispose()
    if ($plugin.Version -ne $Version) { throw "plugin.json has version $($plugin.Version), expected $Version." }
    if ($files -notcontains "Winget/$($plugin.ExecuteFileName)") { throw "$($plugin.ExecuteFileName) is missing." }
}
finally {
    $archive.Dispose()
}
Write-Output "$(Split-Path $Zip -Leaf) is complete."
