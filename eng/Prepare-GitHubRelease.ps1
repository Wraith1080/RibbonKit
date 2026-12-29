[CmdletBinding()]
param(
    [ValidatePattern('^\d+\.\d+\.\d+(?:-[0-9A-Za-z.-]+)?$')]
    [string]$Version = '1.2.0',
    [string]$DependencySource = 'https://api.nuget.org/v3/index.json',
    [switch]$RunConsumer,
    [switch]$SkipTests
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$repositoryRoot = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$releaseDirectory = Join-Path $repositoryRoot "artifacts\github-release-v$Version"
$releaseNotes = Join-Path $repositoryRoot 'RELEASE_NOTES.md'
$packageProject = Join-Path $repositoryRoot 'src\RibbonKit\RibbonKit.csproj'
$nativeProject = Join-Path $repositoryRoot 'winforms/src/RibbonKit.WinForms/RibbonKit.WinForms.csproj'
$nativeVersion = ([xml](Get-Content (Join-Path $repositoryRoot 'winforms/Directory.Build.props') -Raw)).Project.PropertyGroup.VersionPrefix
$packageValidator = Join-Path $PSScriptRoot 'Validate-Package.ps1'

function Invoke-DotNet {
    param([string[]]$Arguments)

    & dotnet @Arguments
    if ($LASTEXITCODE -ne 0) {
        throw "dotnet $($Arguments -join ' ') failed with exit code $LASTEXITCODE."
    }
}

if (-not (Test-Path -LiteralPath $releaseNotes -PathType Leaf)) {
    throw "Release notes were not found at '$releaseNotes'."
}

if (Test-Path -LiteralPath $releaseDirectory) {
    $resolvedArtifacts = [System.IO.Path]::GetFullPath((Join-Path $repositoryRoot 'artifacts'))
    $resolvedRelease = [System.IO.Path]::GetFullPath($releaseDirectory)
    if (-not $resolvedRelease.StartsWith($resolvedArtifacts + [System.IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase)) {
        throw "Refusing to clean release directory outside '$resolvedArtifacts'."
    }

    Remove-Item -LiteralPath $resolvedRelease -Recurse -Force
}

New-Item -ItemType Directory -Path $releaseDirectory -Force | Out-Null

Push-Location $repositoryRoot
try {
    Invoke-DotNet @('restore', 'RibbonKit.sln', '-m:1')
    Invoke-DotNet @('build', 'RibbonKit.sln', '-m:1', '--no-restore', '--configuration', 'Release', "-p:Version=$Version")

    Invoke-DotNet @('build', 'winforms/RibbonKit.WinForms.sln', '-m:1', '-c', 'Release')
    if (-not $SkipTests) {
        Invoke-DotNet @('test', 'winforms/tests/RibbonKit.WinForms.Tests', '--no-build', '-c', 'Release', '-m:1')
        Invoke-DotNet @('test', 'RibbonKit.sln', '-m:1', '--no-build', '--configuration', 'Release', '--verbosity', 'normal', "-p:Version=$Version")
    }

    Invoke-DotNet @(
        'pack', '-m:1',
        $packageProject,
        '--no-build',
        '--configuration', 'Release',
        '--output', $releaseDirectory,
        "-p:Version=$Version"
    )

    & $packageValidator -PackageDirectory $releaseDirectory -RunConsumer:$RunConsumer
    if ($LASTEXITCODE -ne 0) {
        throw "Package validation failed with exit code $LASTEXITCODE."
    }

    Invoke-DotNet @('pack', $nativeProject, '--no-build', '-c', 'Release', '-o', $releaseDirectory, '-m:1')
    $nativePackage = Join-Path $releaseDirectory "RibbonKit.WinForms.$nativeVersion.nupkg"
    $revision = git rev-parse HEAD
    if ($LASTEXITCODE) { throw 'Cannot identify the release revision.' }
    foreach ($id in @("RibbonKit.$Version", "RibbonKit.WinForms.$nativeVersion")) {
        foreach ($extension in 'nupkg', 'snupkg') {
            $archive = [IO.Compression.ZipFile]::OpenRead((Join-Path $releaseDirectory "$id.$extension"))
            try {
                $spec = $archive.Entries | Where-Object Name -like '*.nuspec'
                $reader = [IO.StreamReader]::new($spec.Open())
                try { $metadata = ([xml]$reader.ReadToEnd()).package.metadata } finally { $reader.Dispose() }
                if ("$($metadata.id).$($metadata.version)" -ne $id -or $metadata.repository.commit -ne $revision) {
                    throw "Incorrect identity or revision in $id.$extension"
                }
                if ($metadata.id -eq 'RibbonKit.WinForms') {
                    $required = if ($extension -eq 'snupkg') { 'RibbonKit.WinForms.pdb' } else {
                        'RibbonKit.WinForms.dll', 'RibbonKit.WinForms.xml',
                        'Design/WinForms/RibbonKit.WinForms.Design.Client.dll',
                        'Design/WinForms/RibbonKit.WinForms.Design.Protocol.dll',
                        'Design/WinForms/Server/RibbonKit.WinForms.Design.dll',
                        'Design/WinForms/Server/RibbonKit.WinForms.Design.Protocol.dll'
                    }
                    foreach ($entry in $required) {
                        if (!$archive.GetEntry("lib/net10.0-windows7.0/$entry")) { throw "Missing $entry in $id.$extension" }
                    }
                }
            } finally { $archive.Dispose() }
        }
    }

    # Build the independent WinForms designer fixture without any repository props or cached runtime.
    $temp = Join-Path ([IO.Path]::GetTempPath()) ('RibbonKit-' + [guid]::NewGuid().ToString('N'))
    $cache = Join-Path $temp 'packages'
    $fixture = Join-Path $repositoryRoot 'winforms/tests/RibbonKit.WinForms.DesignerConsumer'
    New-Item -ItemType Directory -Path $temp | Out-Null
    try {
        Get-ChildItem -LiteralPath $fixture -File | Where-Object Extension -In '.cs', '.csproj', '.resx', '.manifest' |
            Copy-Item -Destination $temp
        Copy-Item -LiteralPath (Join-Path $fixture 'Assets') -Destination $temp -Recurse
        $project = Join-Path $temp 'RibbonKit.WinForms.DesignerConsumer.csproj'
        # Mixed --source arguments can turn the HTTPS feed into a Windows path.
        # Keep this consumer independent of the user's configured feeds and cache.
        $configPath = Join-Path $temp 'NuGet.Config'
        $config = [xml]@'
<configuration>
  <packageSources>
    <clear />
    <add key="release" value="" />
    <add key="dependencies" value="" />
  </packageSources>
  <packageSourceMapping>
    <packageSource key="release"><package pattern="RibbonKit.WinForms" /></packageSource>
    <packageSource key="dependencies"><package pattern="*" /></packageSource>
  </packageSourceMapping>
</configuration>
'@
        # Windows PowerShell 5.1's XML property setter rejects the wrapped Join-Path result.
        $config.configuration.packageSources.add[0].SetAttribute('value', [string]$releaseDirectory)
        $config.configuration.packageSources.add[1].SetAttribute('value', [string]$DependencySource)
        $config.Save($configPath)
        Invoke-DotNet @('restore', $project, '--configfile', $configPath, '--packages', $cache, '-m:1')
        $restored = Join-Path $cache "ribbonkit.winforms/$nativeVersion/ribbonkit.winforms.$nativeVersion.nupkg"
        if ((Get-FileHash $restored).Hash -ne (Get-FileHash $nativePackage).Hash) { throw 'Wrong WinForms package restored.' }
        Invoke-DotNet @('build', $project, '--no-restore', '-c', 'Release', '-m:1')
        if ($RunConsumer) {
            $app = Join-Path $temp 'bin/Release/net10.0-windows/RibbonKit.WinForms.DesignerConsumer.dll'
            foreach ($probe in 'roundtrip', 'page-content') {
                $result = Join-Path $temp $probe
                Invoke-DotNet @($app, "--verify-$probe", $result)
                $report = Get-Content -LiteralPath (Join-Path $result 'result.log') -Raw
                if ($report -notlike 'PASS:*') { throw $report }
                Write-Host $report
            }
        }
    } finally {
        if ([IO.Path]::GetDirectoryName([IO.Path]::GetFullPath($temp)) -eq [IO.Path]::GetTempPath().TrimEnd('\', '/')) {
            Remove-Item -LiteralPath $temp -Recurse -Force
        }
    }

    Copy-Item -LiteralPath $releaseNotes -Destination (Join-Path $releaseDirectory 'RELEASE_NOTES.md')

    $releaseAssets = @(Get-ChildItem -LiteralPath $releaseDirectory -File |
        Where-Object Extension -in @('.nupkg', '.snupkg') |
        Sort-Object Name)
    if ($releaseAssets.Count -ne 4) {
        throw "Expected WPF and WinForms packages and their symbols; found $($releaseAssets.Count) assets."
    }

    $checksumLines = @($releaseAssets | ForEach-Object {
        $hash = (Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
        "$hash  $($_.Name)"
    })
    [System.IO.File]::WriteAllLines(
        (Join-Path $releaseDirectory 'SHA256SUMS.txt'),
        $checksumLines,
        (New-Object System.Text.UTF8Encoding($false)))

    Write-Host "Prepared local GitHub Release candidate in '$releaseDirectory'."
    Get-ChildItem -LiteralPath $releaseDirectory -File |
        Sort-Object Name |
        Select-Object Name, Length, LastWriteTime
    Write-Warning 'Nothing was uploaded. After committing the release changes, rerun this script so Source Link and repository metadata point to that exact release commit.'
}
finally {
    Pop-Location
}
