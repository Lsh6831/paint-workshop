$ErrorActionPreference = 'Stop'
Push-Location (Split-Path -Parent $PSScriptRoot)
try {
    $data = 'C:/Program Files/Unity/Hub/Editor/6000.6.3f1/Editor/Data'
    $mono = "$data/MonoBleedingEdge/bin/mono.exe"
    $csc = "$data/MonoBleedingEdge/lib/mono/msbuild/Current/bin/Roslyn/csc.exe"
    $modules = Get-ChildItem "$data/Managed/UnityEngine" -Filter 'UnityEngine*.dll' |
        ForEach-Object { "-r:$($_.FullName)" }
    $netstandard = "-r:$data/NetStandard/ref/2.1.0/netstandard.dll"
    $ui = (Resolve-Path 'Library/ScriptAssemblies/UnityEngine.UI.dll').Path
    $runtime = Get-ChildItem Assets/Game/Scripts -Recurse -Filter *.cs | ForEach-Object FullName
    $editor = Get-ChildItem Assets/Game/Editor -Recurse -Filter *.cs | ForEach-Object FullName
    $output = Join-Path (Resolve-Path Temp) 'PaintCompile'
    New-Item -ItemType Directory -Force $output | Out-Null
    & $mono $csc -nologo -noconfig -nostdlib -target:library "-out:$output/PaintRuntime.dll" "-r:$ui" $netstandard @modules @runtime
    if ($LASTEXITCODE -ne 0) { throw 'Runtime compilation failed.' }
    & $mono $csc -nologo -noconfig -nostdlib -target:library "-out:$output/PaintEditor.dll" "-r:$output/PaintRuntime.dll" "-r:$data/Managed/UnityEditor.dll" "-r:$ui" $netstandard @modules @editor
    if ($LASTEXITCODE -ne 0) { throw 'Editor compilation failed.' }
    Write-Output 'Runtime and Editor compiled with 0 errors.'
}
finally { Pop-Location }
