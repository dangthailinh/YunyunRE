param([switch]$Restore, [switch]$QA, [switch]$FullQA, [switch]$CompileOnly)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
$gameDir = Join-Path $root 'portable_build\YunyunSyndrome_Portable'
$managed = Join-Path $gameDir 'Yunyun_Syndrome_Data\Managed'
$target = Join-Path $managed 'App.dll'
$plugin = Join-Path $managed 'Denpa.dll'
$build = Join-Path $root 'build\denpa'
$original = Join-Path $build 'App.27023341.dll'
$expected = 'AD5144D88B8D1AB82F661597EA4D65C65DBDEBE9C2F3105D6951A919645F778D'
$record = Join-Path $build 'installed.sha256'
$compiled = Join-Path $build 'Denpa.dll'
$patched = Join-Path $build 'App.dll'

function Get-Cecil {
    $expectedDll = '9289F807AD69FE3977A6B43FC4110ED16C7175EDE5CB847488671C9BE4061A7E'
    $dll = Join-Path $build 'Mono.Cecil.dll'
    if (!(Test-Path -LiteralPath $dll)) {
        $url = 'https://api.nuget.org/v3-flatcontainer/mono.cecil/0.10.0/mono.cecil.0.10.0.nupkg'
        $package = Join-Path $build 'mono.cecil.0.10.0.nupkg'
        Invoke-WebRequest -Uri $url -OutFile $package -UseBasicParsing
        if ((Get-FileHash -LiteralPath $package).Hash -ne '33EA4A4DBF36BC68ACA41E7252D58B95C34450435016AD60DDB4CDAB2E60E979') {
            throw 'Mono.Cecil package checksum mismatch'
        }
        Add-Type -AssemblyName System.IO.Compression.FileSystem
        $archive = [IO.Compression.ZipFile]::OpenRead($package)
        try {
            $entry = $archive.GetEntry('lib/net35/Mono.Cecil.dll')
            [IO.Compression.ZipFileExtensions]::ExtractToFile($entry, $dll)
        } finally {
            $archive.Dispose()
        }
    }
    if ((Get-FileHash -LiteralPath $dll).Hash -ne $expectedDll) { throw 'Mono.Cecil DLL checksum mismatch' }
    return $dll
}

function AssertClosed {
    if (Get-Process -Name 'Yunyun_Syndrome' -ErrorAction SilentlyContinue) {
        throw 'Exit Yunyun Syndrome before installing.'
    }
}

function Replace-Assembly($source, $destination) {
    $pending = "$destination.denpa-stage"
    Copy-Item -LiteralPath $source -Destination $pending -Force
    if (Test-Path -LiteralPath $destination) {
        [IO.File]::Replace($pending, $destination, "$destination.denpa-prev")
        Remove-Item -LiteralPath "$destination.denpa-prev"
    } else {
        [IO.File]::Move($pending, $destination)
    }
}

New-Item -ItemType Directory -Force -Path $build | Out-Null
$current = (Get-FileHash $target).Hash
if ($current -ne $expected -and (!(Test-Path $record) -or $current -ne (Get-Content $record -Raw).Trim())) {
    throw "Unexpected App.dll: $current"
}
if (!(Test-Path $original) -and $current -eq $expected) { Copy-Item $target $original }
if ((Get-FileHash $original).Hash -ne $expected) { throw 'Original App.dll checksum mismatch' }

if ($Restore) {
    AssertClosed
    Replace-Assembly $original $target
    if (Test-Path $plugin) { Remove-Item -LiteralPath $plugin }
    Write-Output 'DENPA removed. Side story progress retained.'
    return
}

$names = @('mscorlib','System','System.Core','netstandard','App.Common','GameStateStructure',
    'UnityEngine','UnityEngine.UI','Unity.InputSystem','Unity.Localization','Unity.ResourceManager',
    'Unity.Addressables','ILib.ServInjector','ILib.SoundControl','ILib.SoundManager','ILib.UI.Control',
    'UniTask','Unity.TextMeshPro','Unity.Collections','UVMBinding','YYNoteEditor.ScoreData','ANovel.Core','ANovel.Engine')
$refs = @($original)
$refs += $names | ForEach-Object { Join-Path $managed "$_.dll" }
$refs += (Get-ChildItem -LiteralPath $managed -Filter 'UnityEngine.*Module.dll').FullName
$sources = (Get-ChildItem -LiteralPath (Join-Path $root 'src\Denpa') -Filter '*.cs').FullName
# A response file keeps the command short even for long game and source paths.
$response = Join-Path $build 'denpa.rsp'
$arguments = @('/nostdlib+', '/codepage:65001', '/target:library', '/optimize+', '/langversion:latest', '/deterministic+')
$arguments += '/out:"' + $compiled + '"'
$arguments += $refs | ForEach-Object { '/reference:"' + $_ + '"' }
$arguments += $sources | ForEach-Object { '"' + $_ + '"' }
Set-Content -LiteralPath $response -Value $arguments -Encoding UTF8
$sdk = $null
if (Get-Command dotnet -ErrorAction SilentlyContinue) {
    $sdk = dotnet --list-sdks | Select-Object -Last 1
}
if ($sdk -match '^(\S+) \[(.+)\]$') {
    $compiler = Join-Path $Matches[2] "$($Matches[1])\Roslyn\bincore\csc.dll"
    & dotnet $compiler /nologo /noconfig "@$response"
} else {
    $compiler = 'C:\\Program Files (x86)\Microsoft Visual Studio\2022\BuildTools\MSBuild\Current\Bin\Roslyn\csc.exe'
    if (!(Test-Path -LiteralPath $compiler)) { throw 'Install the .NET SDK (x64) to compile DENPA.' }
    & $compiler /nologo /noconfig "@$response"
}
if ($LASTEXITCODE -ne 0) { throw 'DENPA compilation failed' }
if ($CompileOnly) { return }

Add-Type -LiteralPath (Get-Cecil)
$resolver = New-Object Mono.Cecil.DefaultAssemblyResolver
$resolver.AddSearchDirectory($managed)
$reader = New-Object Mono.Cecil.ReaderParameters
$reader.AssemblyResolver = $resolver
$app = [Mono.Cecil.AssemblyDefinition]::ReadAssembly($original, $reader)
$extension = [Mono.Cecil.AssemblyDefinition]::ReadAssembly($compiled, $reader)
try {
    $start = $app.MainModule.GetType('App.Main').Methods | Where-Object Name -eq 'Start'
    $install = $extension.MainModule.GetType('Denpa.Entry').Methods | Where-Object Name -eq 'Install'
    $exits = @($start.Body.Instructions | Where-Object { $_.OpCode.Code -eq 'Ret' })
    if ($exits.Count -ne 1 -or !$install.IsStatic) { throw 'Unexpected entrypoint' }
    $il = $start.Body.GetILProcessor()
    $call = $il.Create([Mono.Cecil.Cil.OpCodes]::Call, $app.MainModule.ImportReference($install))
    $il.InsertBefore($exits[0], $call)
    $app.Write($patched)
} finally {
    $app.Dispose()
    $extension.Dispose()
    $resolver.Dispose()
}

AssertClosed
$before = Join-Path $build 'previous-plugin.dll'
$hadPlugin = Test-Path $plugin
if ($hadPlugin) { Copy-Item $plugin $before -Force }
Replace-Assembly $compiled $plugin
try {
    Replace-Assembly $patched $target
} catch {
    if ($hadPlugin) { Replace-Assembly $before $plugin }
    else { Remove-Item -LiteralPath $plugin }
    throw
}
(Get-FileHash $target).Hash | Set-Content $record -Encoding ASCII
Write-Output "Installed DENPA: $((Get-FileHash $plugin).Hash)"

if ($QA -or $FullQA) {
    $report = Join-Path $gameDir 'denpa-qa.txt'
    if (Test-Path $report) { Remove-Item -LiteralPath $report }
    $flags = @('-denpa-qa')
    if ($FullQA) { $flags += '-denpa-playback' }
    $proc = Start-Process -FilePath (Join-Path $gameDir 'Yunyun_Syndrome.exe') -WorkingDirectory $gameDir -ArgumentList $flags -WindowStyle Hidden -PassThru
    if (!$proc.WaitForExit(240000)) {
        if (!$proc.HasExited) { $proc.Kill() }
        throw "QA timed out (PID $($proc.Id))"
    }
    if (!(Test-Path $report)) { throw 'QA did not start. Check Player.log.' }
    $output = Get-Content -LiteralPath $report -Raw -Encoding UTF8
    Write-Output $output
    if ($proc.ExitCode -ne 0 -or $output -notmatch 'PASS ALL') { throw 'QA failed' }
}
