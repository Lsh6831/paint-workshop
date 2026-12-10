$ErrorActionPreference = 'Stop'
Push-Location (Split-Path -Parent (Split-Path -Parent $PSScriptRoot))
try {
    $monoRoot = 'C:/Program Files/Unity/Hub/Editor/6000.6.3f1/Editor/Data/MonoBleedingEdge'
    $mono = "$monoRoot/bin/mono.exe"
    $csc = "$monoRoot/lib/mono/msbuild/Current/bin/Roslyn/csc.exe"
    & $mono $csc -nologo -out:Temp/PaintSim.exe Assets/Game/Scripts/PaintBalance.cs tools/sim/PaintSim.cs
    if ($LASTEXITCODE -ne 0) { throw 'Simulation compilation failed.' }
    & $mono Temp/PaintSim.exe
    if ($LASTEXITCODE -ne 0) { throw 'Simulation failed.' }
}
finally { Pop-Location }
