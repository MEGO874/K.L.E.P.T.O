param(
    [string]$GameDirectory = 'C:\Program Files (x86)\Steam\steamapps\common\REPO',
    [switch]$Test
)

$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath $PSScriptRoot

$compiler = Join-Path $env:windir 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$managed = Join-Path $GameDirectory 'REPO_Data\Managed'
$build = Join-Path $PSScriptRoot 'build'
New-Item -ItemType Directory -Force -Path $build | Out-Null

function Get-SourceFiles([string]$Folder) {
    Get-ChildItem -LiteralPath $Folder -Recurse -Filter '*.cs' -File |
        Sort-Object FullName | Select-Object -ExpandProperty FullName
}

function Invoke-Compiler([string[]]$Options, [string[]]$Sources) {
    & $compiler /nologo /warnaserror+ /optimize+ /codepage:65001 $Options $Sources
    if ($LASTEXITCODE) { throw 'Compilation failed.' }
}

function Get-MetadataReader {
    $package = Join-Path $build 'mono.cecil.0.11.6.nupkg'
    $digest = 'D2A23832AAA948BA9A01ACC42B5726E34C5F995958F1B30D45C0E7C70B3A72D5'
    $url = 'https://api.nuget.org/v3-flatcontainer/mono.cecil/0.11.6/mono.cecil.0.11.6.nupkg'
    if (!(Test-Path -LiteralPath $package)) {
        Invoke-WebRequest -UseBasicParsing -Uri $url -OutFile $package
    }
    if ((Get-FileHash -LiteralPath $package -Algorithm SHA256).Hash -ne $digest) {
        throw "Mono.Cecil package hash mismatch. Remove $package and retry."
    }

    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $archive = [IO.Compression.ZipFile]::OpenRead($package)
    $target = Join-Path $build 'Mono.Cecil.dll'
    try {
        $entry = $archive.GetEntry('lib/net40/Mono.Cecil.dll')
        [IO.Compression.ZipFileExtensions]::ExtractToFile($entry, $target, $true)
    }
    finally { $archive.Dispose() }
    return $target
}

$shared = @(Get-SourceFiles 'Shared')
$runtime = @(Get-SourceFiles 'Runtime')
$desktop = @(Get-SourceFiles 'Desktop')
$libraries = @(
    'mscorlib', 'System', 'System.Core', 'netstandard', 'Assembly-CSharp',
    'UnityEngine', 'UnityEngine.CoreModule', 'UnityEngine.IMGUIModule',
    'UnityEngine.ImageConversionModule', 'UnityEngine.TextRenderingModule',
    'Unity.InputSystem', 'Unity.Localization', 'Unity.ResourceManager', 'UnityEngine.UIElementsModule',
    'PhotonUnityNetworking', 'PhotonRealtime', 'Photon3Unity3D'
)
$references = foreach ($name in $libraries) {
    $path = Join-Path $managed "$name.dll"
    if (!(Test-Path -LiteralPath $path)) { throw "Missing game assembly: $path" }
    "/r:$path"
}

$library = Join-Path $build 'KleptoRuntime.dll'
$libraryOptions = @('/noconfig','/nostdlib','/target:library',"/out:$library") + $references
Invoke-Compiler $libraryOptions ($shared + $runtime)

$cecil = Get-MetadataReader
$windows = @(
    '/platform:x64', '/r:System.Drawing.dll', '/r:System.Windows.Forms.dll',
    '/r:System.Runtime.Serialization.dll', '/r:System.Xml.Linq.dll', "/r:$cecil",
    "/resource:$library,runtime", "/resource:$cecil,cecil",
    '/resource:LICENSE,license', '/resource:THIRD-PARTY-NOTICES.txt,notices'
)
$executable = Join-Path $build 'K.L.E.P.T.O.exe'
Invoke-Compiler ($windows + @('/target:winexe',"/out:$executable")) ($shared + $desktop)

if ($Test) {
    $fixture = Join-Path $build 'fixture'
    New-Item -ItemType Directory -Force -Path $fixture | Out-Null
    $stub = Join-Path $fixture 'Assembly-CSharp.dll'
    Invoke-Compiler @('/target:library', "/out:$stub") @('Tests\ChangedGame.fixture')
    $runner = Join-Path $build 'Tests.exe'
    $sources = $shared + $desktop + @(Get-SourceFiles 'Tests') + @(
        'Runtime\World\Label.cs', 'Runtime\Geometry\LayerAssignment.cs', 'Runtime\StatusPublisher.cs'
    )
    Invoke-Compiler ($windows + @('/main:Klepto.Tests',"/out:$runner")) $sources
    & $runner $GameDirectory $build
    if ($LASTEXITCODE) { throw 'Tests failed.' }
}

Copy-Item -LiteralPath $executable -Destination (Join-Path $PSScriptRoot 'K.L.E.P.T.O.exe') -Force
Write-Output 'Built K.L.E.P.T.O.exe'
