param(
    [ValidateSet('Debug','Release')][string]$Configuration = 'Debug',
    [string]$Destination,
    [switch]$Composed,
    [switch]$Aero
)
$ErrorActionPreference = 'Stop'
$nativeRoot = Split-Path $PSScriptRoot -Parent
$state = Get-Content -LiteralPath (Join-Path $nativeRoot 'samples/RibbonKit.WinForms.DesignerSample/.local/last-refresh.json') -Raw | ConvertFrom-Json
if (-not $Destination) {
    $slice = if ($Aero) { 'office2007-g8' } elseif ($Composed) { 'office2007-g7' } else { 'office2007-g4' }
    $Destination = Join-Path $nativeRoot ("artifacts/$slice/public-" + [DateTime]::UtcNow.ToString("yyyyMMdd'T'HHmmssfff'Z'"))
}
$Destination = [IO.Path]::GetFullPath($Destination)
if (Test-Path -LiteralPath $Destination) { throw "Preserve existing evidence: $Destination" }
$app = Join-Path $Destination 'App'; New-Item -ItemType Directory -Path $app -Force | Out-Null
$checks = [ordered]@{ shell = 'Office2007ShellChecks.Run(args[0])' }
if ($Aero) {
    $checks = [ordered]@{ aero = 'Office2007ShellChecks.Run(args[0], aero: true)' }
}
if ($Composed) {
    $checks.menu = 'Office2007ApplicationMenuChecks.Run(args[0], true)'
    $checks.companions = 'Office2007CompanionChecks.Run(args[0], true)'
    $checks.backstage = 'Office2007BackstageChecks.Run(args[0], true)'
}
$checksRoot = Join-Path $nativeRoot 'tests/RibbonKit.WinForms.Consumer'
$checkFiles = @($checks.Values | ForEach-Object { Join-Path $checksRoot ($_.Split('.')[0] + '.cs') })
$checkFiles += Join-Path $checksRoot 'app.manifest'
Copy-Item -LiteralPath $checkFiles -Destination $app
Set-Content -LiteralPath (Join-Path $app 'Directory.Build.props') -Value '<Project />'
Set-Content -LiteralPath (Join-Path $app 'Directory.Build.targets') -Value '<Project />'
$routes = $checks.GetEnumerator() | ForEach-Object { '    "' + $_.Key + '" => IndependentConsumer.' + $_.Value + ',' }
$program = @(
    'internal static class Program {'
    ('    [System.STAThread] private static int Main(string[] args) => (args.Length > 1 ? args[1] : "' + @($checks.Keys)[0] + '") switch {')
    $routes
    '    _ => throw new System.ArgumentException("Unknown Office 2007 check.")'
    '}; }'
)
Set-Content -LiteralPath (Join-Path $app 'Program.cs') -Value $program
$project = [xml]'<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>WinExe</OutputType><TargetFramework>net10.0-windows</TargetFramework><UseWindowsForms>true</UseWindowsForms><Nullable>enable</Nullable><ImplicitUsings>enable</ImplicitUsings><ApplicationManifest>app.manifest</ApplicationManifest></PropertyGroup><ItemGroup><PackageReference Include="RibbonKit.WinForms" Version="" /></ItemGroup></Project>'
$project.Project.ItemGroup.PackageReference.Version = $state.PackageVersion
$projectPath = Join-Path $app 'Office2007ShellConsumer.csproj'; $project.Save($projectPath)
$config = [xml]'<configuration><packageSources><clear/><add key="local" value=""/><add key="nuget.org" value="https://api.nuget.org/v3/index.json"/></packageSources><config><add key="globalPackagesFolder" value="../packages"/></config></configuration>'
$config.configuration.packageSources.add[0].value = $state.PackageFeed
$config.configuration.config.add.value = $state.PackageCache
$configPath = Join-Path $app 'NuGet.Config'; $config.Save($configPath)
@{ PackageVersion = $state.PackageVersion; Configuration = $Configuration; Project = $projectPath; CheckClass = 'Office2007ShellChecks'; Checks = @($checks.Keys) } | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $Destination 'preparation.json')
dotnet restore $projectPath --configfile $configPath -p:NuGetAudit=false -m:1
if ($LASTEXITCODE) { throw 'Office 2007 package restore failed.' }
dotnet build $projectPath -c $Configuration --no-restore -m:1
if ($LASTEXITCODE) { throw 'Office 2007 public consumer build failed.' }
foreach ($check in $checks.Keys) {
    $output = Join-Path $Destination 'evidence'
    if ($Composed) { $output = Join-Path $output $check }
    $process = Start-Process -FilePath (Join-Path $app "bin/$Configuration/net10.0-windows/Office2007ShellConsumer.exe") -ArgumentList ('"' + $output + '" ' + $check) -WindowStyle Hidden -PassThru
    if (-not $process.WaitForExit(45000)) { Stop-Process -Id $process.Id; throw "Office 2007 public consumer $check timed out." }
    foreach ($name in @('result.log','failure.log')) { $log = Join-Path $output $name; if (Test-Path -LiteralPath $log) { Get-Content -LiteralPath $log } }
    if ($process.ExitCode -or (Test-Path -LiteralPath (Join-Path $output 'failure.log')) -or
        -not (Test-Path -LiteralPath (Join-Path $output 'result.log'))) { throw "Office 2007 public consumer $check failed." }
}

