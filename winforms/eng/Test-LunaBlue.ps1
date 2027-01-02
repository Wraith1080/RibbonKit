param(
    [ValidateSet('Debug','Release')][string]$Configuration = 'Debug',
    [string]$Destination
)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$statePath = Join-Path $root 'samples/RibbonKit.WinForms.DesignerSample/.local/last-refresh.json'
if (!(Test-Path -LiteralPath $statePath)) { throw 'Run eng/Update-DesignerSample.ps1 first.' }
$state = Get-Content -LiteralPath $statePath -Raw | ConvertFrom-Json
$version = $state.PackageVersion
$package = Join-Path $state.PackageFeed "RibbonKit.WinForms.$version.nupkg"
$runtime = Join-Path $root "src/RibbonKit.WinForms/bin/$($state.Configuration)/net10.0-windows/RibbonKit.WinForms.dll"
$expected = (Get-FileHash -LiteralPath $runtime).Hash

# Reject an earlier package or an incomplete designer payload before launching any checks.
Add-Type -AssemblyName System.IO.Compression.FileSystem
$archive = [IO.Compression.ZipFile]::OpenRead($package)
try {
    $reader = [IO.StreamReader]::new($archive.GetEntry('RibbonKit.WinForms.nuspec').Open())
    try { $manifest = [xml]$reader.ReadToEnd() } finally { $reader.Dispose() }
    if ($manifest.package.metadata.id -cne 'RibbonKit.WinForms' -or $manifest.package.metadata.version -cne $version) {
        throw 'The NuGet manifest does not match the Designer Sample refresh.'
    }
    $lib = 'lib/net10.0-windows7.0'
    $files = @{
        'RibbonKit.WinForms.dll' = "src/RibbonKit.WinForms/bin/$($state.Configuration)/net10.0-windows/RibbonKit.WinForms.dll"
        'Design/WinForms/RibbonKit.WinForms.Design.Client.dll' = "src/RibbonKit.WinForms.Design.Client/bin/$($state.Configuration)/net472/RibbonKit.WinForms.Design.Client.dll"
        'Design/WinForms/RibbonKit.WinForms.Design.Protocol.dll' = "src/RibbonKit.WinForms.Design.Protocol/bin/$($state.Configuration)/net472/RibbonKit.WinForms.Design.Protocol.dll"
        'Design/WinForms/Server/RibbonKit.WinForms.Design.dll' = "src/RibbonKit.WinForms.Design/bin/$($state.Configuration)/net10.0-windows/RibbonKit.WinForms.Design.dll"
        'Design/WinForms/Server/RibbonKit.WinForms.Design.Protocol.dll' = "src/RibbonKit.WinForms.Design.Protocol/bin/$($state.Configuration)/net10.0-windows/RibbonKit.WinForms.Design.Protocol.dll"
    }
    foreach ($name in $files.Keys) {
        $entry = $archive.GetEntry("$lib/$name")
        if (!$entry) { throw "Missing package file $name" }
        $stream = $entry.Open()
        try { $hash = (Get-FileHash -InputStream $stream).Hash } finally { $stream.Dispose() }
        $source = Join-Path $root $files[$name]
        if ($hash -ne (Get-FileHash -LiteralPath $source).Hash) { throw "Run eng/Update-DesignerSample.ps1 again. Stale $name" }
    }
}
finally { $archive.Dispose() }

if (!$Destination) { $Destination = Join-Path $root ('artifacts/luna-l7/public-' + (Get-Date -Format 'yyyyMMdd-HHmmss-fff')) }
$Destination = [IO.Path]::GetFullPath($Destination)
if (Test-Path -LiteralPath $Destination) { throw "Choose a new evidence directory. Already exists at $Destination" }
$app = Join-Path $Destination 'App'
New-Item -ItemType Directory -Path $app -Force | Out-Null
$consumer = Join-Path $root 'tests/RibbonKit.WinForms.Consumer'
foreach ($name in 'app.manifest','LunaBlueChecks.cs') { Copy-Item -LiteralPath (Join-Path $consumer $name) -Destination $app }
foreach ($name in 'Directory.Build.props','Directory.Build.targets') { Set-Content -LiteralPath (Join-Path $app $name) -Value '<Project />' }
Set-Content -LiteralPath (Join-Path $app 'Program.cs') -Value 'internal static class Program { [STAThread] static int Main(string[] args) => IndependentConsumer.LunaBlueChecks.Run(args[0]); }'
$project = [xml](Get-Content -LiteralPath (Join-Path $consumer 'RibbonKit.WinForms.Consumer.csproj') -Raw)
$project.Project.ItemGroup.PackageReference.Version = "[$version]"
$projectPath = Join-Path $app 'LunaConsumer.csproj'
$project.Save($projectPath)
# The refresh already populated the isolated dependency cache. Only the local feed is needed.
dotnet restore $projectPath --source $state.PackageFeed --packages $state.PackageCache -p:NuGetAudit=false
if ($LASTEXITCODE) { throw 'Local package restore failed.' }
dotnet build $projectPath -c $Configuration --no-restore
if ($LASTEXITCODE) { throw 'Independent Luna consumer build failed.' }
$bin = Join-Path $app "bin/$Configuration/net10.0-windows"
$deps = Get-Content -LiteralPath (Join-Path $bin 'LunaConsumer.deps.json') -Raw | ConvertFrom-Json
if ($deps.libraries."RibbonKit.WinForms/$version".type -ne 'package' -or
    (Get-FileHash -LiteralPath (Join-Path $bin 'RibbonKit.WinForms.dll')).Hash -ne $expected) {
    throw 'Consumer did not resolve the exact packaged runtime.'
}
$output = Join-Path $Destination 'evidence'
@{ Package = $package; Version = $version; RuntimeHash = $expected; PackageConfiguration = $state.Configuration; Configuration = $Configuration } |
    ConvertTo-Json | Set-Content -LiteralPath (Join-Path $Destination 'package.json')
$process = Start-Process -FilePath (Join-Path $bin 'LunaConsumer.exe') -ArgumentList ('"' + $output + '"') -WindowStyle Hidden -PassThru
if (!$process.WaitForExit(45000)) { Stop-Process -Id $process.Id; throw 'Luna consumer timed out.' }
$failure = Join-Path $output 'failure.log'
if (Test-Path -LiteralPath $failure) { throw (Get-Content -LiteralPath $failure -Raw) }
if ($process.ExitCode) { throw "Luna consumer failed ($($process.ExitCode))." }
Get-Content -LiteralPath (Join-Path $output 'result.log')
Write-Output "Verified RibbonKit.WinForms $version. Evidence in $Destination"
