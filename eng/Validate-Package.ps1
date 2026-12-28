[CmdletBinding()]
param(
    [string]$PackageDirectory = (Join-Path $PSScriptRoot '..\artifacts'),
    [switch]$KeepConsumer,
    [switch]$RunConsumer,
    [switch]$IncludeNet11
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

Add-Type -AssemblyName System.IO.Compression.FileSystem

$repositoryRoot = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$packageDirectoryPath = [System.IO.Path]::GetFullPath($PackageDirectory)

function Assert-Condition {
    param(
        [bool]$Condition,
        [string]$Message
    )

    if (-not $Condition) {
        throw $Message
    }
}

function Get-ZipEntryNames {
    param([string]$Path)

    $archive = [System.IO.Compression.ZipFile]::OpenRead($Path)
    try {
        return @($archive.Entries | ForEach-Object { $_.FullName })
    }
    finally {
        $archive.Dispose()
    }
}

function Read-ZipTextEntry {
    param(
        [string]$Path,
        [string]$EntryName
    )

    $archive = [System.IO.Compression.ZipFile]::OpenRead($Path)
    try {
        $entry = $archive.GetEntry($EntryName)
        Assert-Condition ($null -ne $entry) "Package '$Path' is missing '$EntryName'."
        $reader = New-Object System.IO.StreamReader($entry.Open())
        try {
            return $reader.ReadToEnd()
        }
        finally {
            $reader.Dispose()
        }
    }
    finally {
        $archive.Dispose()
    }
}

function Assert-ArchiveLayout {
    param(
        [string]$Path,
        [string[]]$RequiredEntries
    )

    $entryNames = @(Get-ZipEntryNames $Path)
    $missingEntries = @($RequiredEntries | Where-Object { $entryNames -notcontains $_ })
    Assert-Condition ($missingEntries.Count -eq 0) "Package '$Path' is missing: $($missingEntries -join ', ')."

    $duplicateEntries = @($entryNames | Group-Object | Where-Object Count -gt 1 | ForEach-Object Name)
    Assert-Condition ($duplicateEntries.Count -eq 0) "Package '$Path' has duplicate entries: $($duplicateEntries -join ', ')."

    $allowedInfrastructureEntries = @('_rels/.rels', '[Content_Types].xml')
    $unexpectedEntries = @($entryNames | Where-Object {
        $RequiredEntries -notcontains $_ -and
        $allowedInfrastructureEntries -notcontains $_ -and
        # NuGet may name its generated core-properties part with a hash or "nuget".
        $_ -notmatch '^package/services/metadata/core-properties/(?:[0-9a-f]+|nuget)\.psmdcp$'
    })
    Assert-Condition ($unexpectedEntries.Count -eq 0) "Package '$Path' has unexpected entries: $($unexpectedEntries -join ', ')."
}

function Write-Utf8File {
    param(
        [string]$Path,
        [string]$Content
    )

    $utf8WithoutBom = New-Object System.Text.UTF8Encoding($false)
    [System.IO.File]::WriteAllText($Path, $Content, $utf8WithoutBom)
}

function Invoke-DotNet {
    param([string[]]$Arguments)

    & dotnet @Arguments
    if ($LASTEXITCODE -ne 0) {
        throw "dotnet $($Arguments -join ' ') failed with exit code $LASTEXITCODE."
    }
}

Assert-Condition (Test-Path -LiteralPath $packageDirectoryPath -PathType Container) "Package directory '$packageDirectoryPath' does not exist."

$mainPackages = @(Get-ChildItem -LiteralPath $packageDirectoryPath -Filter 'RibbonKit.*.nupkg' -File |
    Where-Object Name -Match '^RibbonKit\.\d')
$symbolPackages = @(Get-ChildItem -LiteralPath $packageDirectoryPath -Filter 'RibbonKit.*.snupkg' -File |
    Where-Object Name -Match '^RibbonKit\.\d')

Assert-Condition ($mainPackages.Count -eq 1) "Expected exactly one RibbonKit .nupkg in '$packageDirectoryPath'; found $($mainPackages.Count)."
Assert-Condition ($symbolPackages.Count -eq 1) "Expected exactly one RibbonKit .snupkg in '$packageDirectoryPath'; found $($symbolPackages.Count)."

$mainPackage = $mainPackages[0]
$symbolPackage = $symbolPackages[0]

$consumerTfms = @('net8.0-windows', 'net9.0-windows')
if ($IncludeNet11) { $consumerTfms += 'net11.0-windows' }
$runtimeTfms = @($consumerTfms | ForEach-Object { $_ + '7.0' })
$mainRequiredEntries = @(
    'RibbonKit.nuspec',
    'README.md',
    'RibbonKit.png',
    'tools/VisualStudioToolsManifest.xml'
)
$symbolRequiredEntries = @('RibbonKit.nuspec')

foreach ($tfm in $runtimeTfms) {
    $mainRequiredEntries += @(
        "lib/$tfm/RibbonKit.dll",
        "lib/$tfm/RibbonKit.xml",
        "lib/$tfm/Design/RibbonKit.DesignTools.dll"
    )
    $symbolRequiredEntries += "lib/$tfm/RibbonKit.pdb"
}

Assert-ArchiveLayout $mainPackage.FullName $mainRequiredEntries
Assert-ArchiveLayout $symbolPackage.FullName $symbolRequiredEntries

$mainEntries = @(Get-ZipEntryNames $mainPackage.FullName)
Assert-Condition (-not ($mainEntries | Where-Object { $_ -like '*.pdb' })) 'The main package must not duplicate symbol PDBs.'
Assert-Condition (-not ($mainEntries | Where-Object { $_ -like '*.cs' })) 'The main package unexpectedly contains source files.'

[xml]$nuspec = Read-ZipTextEntry $mainPackage.FullName 'RibbonKit.nuspec'
$metadata = $nuspec.package.metadata
$packageVersion = [string]$metadata.version

Assert-Condition ([string]$metadata.id -eq 'RibbonKit') 'NuSpec package ID must be RibbonKit.'
Assert-Condition (-not [string]::IsNullOrWhiteSpace($packageVersion)) 'NuSpec package version is missing.'
Assert-Condition ([string]$metadata.authors -eq 'RibbonKit contributors') 'NuSpec authors must use the neutral RibbonKit contributors attribution.'
Assert-Condition ([string]$metadata.license.InnerText -eq 'MIT') 'NuSpec license must be MIT.'
Assert-Condition ([string]$metadata.license.type -eq 'expression') 'NuSpec license must use an SPDX expression.'
Assert-Condition ([string]$metadata.readme -eq 'README.md') 'NuSpec readme path is incorrect.'
Assert-Condition ([string]$metadata.icon -eq 'RibbonKit.png') 'NuSpec icon path is incorrect.'
Assert-Condition ([string]$metadata.repository.type -eq 'git') 'NuSpec repository type must be git.'
Assert-Condition ([string]$metadata.repository.url -eq 'https://github.com/Wraith1080/RibbonKit') 'NuSpec repository URL is incorrect.'
Assert-Condition ([string]$metadata.repository.commit -match '^[0-9a-f]{40}$') 'NuSpec repository commit must be a full Git SHA.'
Assert-Condition (-not [string]::IsNullOrWhiteSpace([string]$metadata.releaseNotes)) 'NuSpec release notes are missing.'

$dependencyGroups = @($metadata.dependencies.group)
$dependencyTfms = @($dependencyGroups | ForEach-Object { [string]$_.targetFramework })
Assert-Condition ($dependencyGroups.Count -eq $runtimeTfms.Count) 'NuSpec dependency groups must match the expected target frameworks.'
foreach ($tfm in $runtimeTfms) {
    Assert-Condition ($dependencyTfms -contains $tfm) "NuSpec is missing the '$tfm' dependency group."
}
$declaredDependencies = @($dependencyGroups | ForEach-Object {
    $_.ChildNodes | Where-Object LocalName -eq 'dependency'
})
Assert-Condition ($declaredDependencies.Count -eq 0) 'RibbonKit unexpectedly exposes package dependencies to consumers.'

[xml]$symbolNuspec = Read-ZipTextEntry $symbolPackage.FullName 'RibbonKit.nuspec'
Assert-Condition ([string]$symbolNuspec.package.metadata.version -eq $packageVersion) 'Main and symbol package versions do not match.'
Assert-Condition ($mainPackage.BaseName -eq "RibbonKit.$packageVersion") 'Main package filename does not match its NuSpec version.'
Assert-Condition ($symbolPackage.BaseName -eq "RibbonKit.$packageVersion") 'Symbol package filename does not match its NuSpec version.'

[xml]$toolboxManifest = Read-ZipTextEntry $mainPackage.FullName 'tools/VisualStudioToolsManifest.xml'
$toolboxItems = @($toolboxManifest.FileList.File.ToolboxItems.Item)
Assert-Condition ($toolboxItems.Count -gt 0) 'The packaged Visual Studio toolbox manifest contains no controls.'
Assert-Condition (@($toolboxItems | Where-Object Type -eq 'RibbonKit.Controls.Ribbon').Count -eq 1) 'The toolbox manifest must expose RibbonKit.Controls.Ribbon.'
$toolboxTypes = @($toolboxItems | ForEach-Object { [string]$_.Type })
Assert-Condition (@($toolboxTypes | Group-Object | Where-Object Count -gt 1).Count -eq 0) 'The toolbox manifest contains duplicate types.'
Assert-Condition (@($toolboxTypes | Where-Object { $_ -notmatch '^RibbonKit\.Controls\.[A-Za-z_][A-Za-z0-9_]*$' }).Count -eq 0) 'The toolbox manifest contains an invalid authoring type name.'

$consumerRoot = Join-Path $repositoryRoot 'TestResults\package-consumer'
$consumerProject = Join-Path $consumerRoot 'PackageConsumer.csproj'
$consumerPackages = Join-Path $consumerRoot '.packages'
$consumerSucceeded = $false

if (Test-Path -LiteralPath $consumerRoot) {
    Remove-Item -LiteralPath $consumerRoot -Recurse -Force
}
New-Item -ItemType Directory -Path $consumerRoot -Force | Out-Null

$escapedPackageDirectory = [System.Security.SecurityElement]::Escape($packageDirectoryPath)
$escapedPackageVersion = [System.Security.SecurityElement]::Escape($packageVersion)

Write-Utf8File (Join-Path $consumerRoot 'NuGet.Config') @"
<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <config>
    <add key="globalPackagesFolder" value=".packages" />
  </config>
  <packageSources>
    <clear />
    <add key="RibbonKit local package" value="$escapedPackageDirectory" />
  </packageSources>
</configuration>
"@

Write-Utf8File $consumerProject @"
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>WinExe</OutputType>
    <TargetFrameworks>$($consumerTfms -join ';')</TargetFrameworks>
    <UseWPF>true</UseWPF>
    <Nullable>enable</Nullable>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="RibbonKit" Version="$escapedPackageVersion" />
  </ItemGroup>
</Project>
"@

Write-Utf8File (Join-Path $consumerRoot 'App.xaml') @'
<Application x:Class="PackageConsumer.App"
             xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             StartupUri="ConsumerWindow.xaml">
  <Application.Resources>
    <ResourceDictionary>
      <ResourceDictionary.MergedDictionaries>
        <ResourceDictionary Source="/RibbonKit;component/Themes/Tokens.Office2024.xaml" />
        <ResourceDictionary Source="/RibbonKit;component/Themes/Office2024.xaml" />
        <ResourceDictionary Source="/RibbonKit;component/Themes/Mdi.xaml" />
      </ResourceDictionary.MergedDictionaries>
    </ResourceDictionary>
  </Application.Resources>
</Application>
'@

Write-Utf8File (Join-Path $consumerRoot 'App.xaml.cs') @'
using System.Diagnostics;
using System.Windows;

namespace PackageConsumer;

public partial class App : Application
{
    internal static Stopwatch StartupStopwatch { get; } = Stopwatch.StartNew();

    public App()
    {
        _ = StartupStopwatch;
    }
}
'@

$toolboxLiterals = ($toolboxTypes | ForEach-Object { '        "' + $_ + '",' }) -join "`n"
Write-Utf8File (Join-Path $consumerRoot 'ToolboxCatalog.cs') @"
using System;
using System.Windows;
using RibbonKit.Controls;

namespace PackageConsumer;

internal static class ToolboxCatalog
{
    internal static int Verify()
    {
        string[] names =
        {
$toolboxLiterals
        };
        foreach (string name in names)
        {
            var type = typeof(Ribbon).Assembly.GetType(name, throwOnError: true)!;
            if (!type.IsPublic || type.IsAbstract || !typeof(FrameworkElement).IsAssignableFrom(type)
                || typeof(Window).IsAssignableFrom(type) || type.GetConstructor(Type.EmptyTypes) is null)
                throw new InvalidOperationException("Invalid Toolbox authoring type: " + name);
            _ = (FrameworkElement)Activator.CreateInstance(type)!;
        }
        return names.Length;
    }
}
"@

Write-Utf8File (Join-Path $consumerRoot 'ConsumerWindow.xaml') @'
<rk:RibbonWindow x:Class="PackageConsumer.ConsumerWindow"
                 xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                 xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                 xmlns:rk="urn:ribbonkit"
                 Title="RibbonKit package consumer"
                 Width="960"
                 Height="560"
                 UseLayoutRounding="True">
  <DockPanel>
    <rk:Ribbon x:Name="MainRibbon" DockPanel.Dock="Top">
      <rk:Ribbon.Backstage>
        <rk:Backstage Design="Modern">
          <rk:BackstageTabItem Header="Info">
            <TextBlock Text="Package runtime smoke test" />
          </rk:BackstageTabItem>
        </rk:Backstage>
      </rk:Ribbon.Backstage>
      <rk:RibbonTab Header="Home">
        <rk:RibbonGroup Header="Clipboard">
          <rk:RibbonButton Header="Paste" Size="Large" />
          <rk:RibbonButton Header="Cut" Size="Small" />
          <rk:RibbonButton Header="Copy" Size="Small" />
        </rk:RibbonGroup>
      </rk:RibbonTab>
    </rk:Ribbon>
    <TextBlock Text="Installed entirely from the local RibbonKit package."
               Margin="24"
               FontSize="18" />
  </DockPanel>
</rk:RibbonWindow>
'@

Write-Utf8File (Join-Path $consumerRoot 'ConsumerWindow.xaml.cs') @'
using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Threading;
using RibbonKit.Controls;
using RibbonKit.Theming;

namespace PackageConsumer;

public partial class ConsumerWindow : RibbonWindow
{
    public ConsumerWindow()
    {
        InitializeComponent();
    }

    protected override void OnContentRendered(EventArgs e)
    {
        base.OnContentRendered(e);

        if (!string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("RIBBONKIT_PACKAGE_SMOKE_RESULT")))
        {
            Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(RunSmokeTest));
        }
    }

    private void RunSmokeTest()
    {
        string resultPath = Environment.GetEnvironmentVariable("RIBBONKIT_PACKAGE_SMOKE_RESULT")!;
        try
        {
            double contentRenderedMilliseconds = App.StartupStopwatch.Elapsed.TotalMilliseconds;
            int toolboxTypesChecked = ToolboxCatalog.Verify();
            ForceFullCollection();
            long managedBefore = GC.GetTotalMemory(forceFullCollection: true);

            MainRibbon.IsBackstageOpen = true;
            UpdateLayout();
            MainRibbon.IsBackstageOpen = false;

            for (int index = 0; index < 120; index++)
            {
                Width = index % 2 == 0 ? 620 : 1040;
                UpdateLayout();
            }

            Width = 960;
            UpdateLayout();
            ForceFullCollection();
            long managedAfter = GC.GetTotalMemory(forceFullCollection: true);

            using Process process = Process.GetCurrentProcess();
            long workingSet = process.WorkingSet64;
            long privateMemory = process.PrivateMemorySize64;

            // Load the compiled palette from the package after the resize measurement.
            // The default Office startup path cannot detect a missing Luna dictionary.
            var luna = ThemeManager.CreatePalette(RibbonTheme.WindowsXpLunaBlue, dark: true);
            if (luna["RibbonKit.Behaviors.LunaChrome"] is not true
                || luna["RibbonKit.Brushes.ApplicationButton.Background"] is not System.Windows.Media.LinearGradientBrush)
                throw new InvalidOperationException("The packaged Luna palette did not supply its File button resources.");

            File.WriteAllText(resultPath, JsonSerializer.Serialize(new
            {
                succeeded = true,
                lunaPaletteLoaded = true,
                toolboxTypesChecked,
                contentRenderedMilliseconds,
                managedBeforeBytes = managedBefore,
                managedAfterBytes = managedAfter,
                managedChangeBytes = managedAfter - managedBefore,
                workingSetBytes = workingSet,
                privateMemoryBytes = privateMemory
            }, new JsonSerializerOptions { WriteIndented = true }));
            Application.Current.Shutdown(0);
        }
        catch (Exception exception)
        {
            File.WriteAllText(resultPath, JsonSerializer.Serialize(new
            {
                succeeded = false,
                error = exception.ToString()
            }, new JsonSerializerOptions { WriteIndented = true }));
            Application.Current.Shutdown(1);
        }
    }

    private static void ForceFullCollection()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
    }
}
'@

try {
    Invoke-DotNet @(
        'restore', $consumerProject,
        '--configfile', (Join-Path $consumerRoot 'NuGet.Config'),
        '--packages', $consumerPackages,
        '--force',
        '--no-cache'
    )
    Invoke-DotNet @(
        'build', $consumerProject,
        '--configuration', 'Release',
        '--no-restore',
        '-m:1',
        "-p:RestorePackagesPath=$consumerPackages"
    )

    foreach ($tfm in $consumerTfms) {
        $consumerAssembly = Join-Path $consumerRoot "bin\Release\$tfm\PackageConsumer.dll"
        Assert-Condition (Test-Path -LiteralPath $consumerAssembly -PathType Leaf) "Clean consumer did not produce '$consumerAssembly'."
    }

    if ($RunConsumer) {
        $consumerExecutable = Join-Path $consumerRoot 'bin\Release\net8.0-windows\PackageConsumer.exe'
        $runtimeResultPath = Join-Path $consumerRoot 'runtime-smoke.json'
        Assert-Condition (Test-Path -LiteralPath $consumerExecutable -PathType Leaf) "Clean consumer did not produce '$consumerExecutable'."

        $previousResultPath = [Environment]::GetEnvironmentVariable('RIBBONKIT_PACKAGE_SMOKE_RESULT', 'Process')
        [Environment]::SetEnvironmentVariable('RIBBONKIT_PACKAGE_SMOKE_RESULT', $runtimeResultPath, 'Process')
        try {
            $runtimeProcess = Start-Process -FilePath $consumerExecutable -PassThru -WindowStyle Hidden
            try {
                if (-not $runtimeProcess.WaitForExit(30000)) {
                    $runtimeProcess.Kill()
                    $null = $runtimeProcess.WaitForExit(5000)
                    throw 'Packaged consumer runtime smoke test timed out after 30 seconds.'
                }
                Assert-Condition ($runtimeProcess.ExitCode -eq 0) "Packaged consumer exited with code $($runtimeProcess.ExitCode)."
            }
            finally {
                $runtimeProcess.Dispose()
            }
        }
        finally {
            [Environment]::SetEnvironmentVariable('RIBBONKIT_PACKAGE_SMOKE_RESULT', $previousResultPath, 'Process')
        }

        Assert-Condition (Test-Path -LiteralPath $runtimeResultPath -PathType Leaf) 'Packaged consumer did not write its runtime result.'
        $runtimeResult = Get-Content -LiteralPath $runtimeResultPath -Raw | ConvertFrom-Json
        if (-not [bool]$runtimeResult.succeeded) {
            $runtimeError = $runtimeResult.PSObject.Properties['error']
            throw "Packaged consumer runtime failed: $($runtimeError.Value)"
        }
        Write-Host (Get-Content -LiteralPath $runtimeResultPath -Raw)
    }

    $consumerSucceeded = $true
}
finally {
    if ($consumerSucceeded -and -not $KeepConsumer -and (Test-Path -LiteralPath $consumerRoot)) {
        Remove-Item -LiteralPath $consumerRoot -Recurse -Force
    }
}

Write-Host "Validated RibbonKit $packageVersion package contents and clean WPF consumption for $($consumerTfms -join ', ')."
