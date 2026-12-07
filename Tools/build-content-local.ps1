param(
    [ValidateSet('Debug', 'DebugOpt', 'Release', 'Tools')]
    [string] $Configuration = 'Tools',

    [ValidateSet('All', 'Client', 'Server')]
    [string] $Target = 'All'
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$mutex = [System.Threading.Mutex]::new($false, 'Local\CMU14-Content-Build')
$locked = $false

try {
    Write-Host 'Waiting for any other local content build to finish...'
    try {
        $locked = $mutex.WaitOne()
    }
    catch [System.Threading.AbandonedMutexException] {
        $locked = $true
    }

    # Both outputs share intermediate projects and must contain the same shared assembly.
    foreach ($project in @('Content.Server', 'Content.Client')) {
        Write-Host "Building $project ($Configuration)..."
        & dotnet build (Join-Path $root "$project/$project.csproj") --configuration $Configuration --nologo -m:1 -nodeReuse:false -p:UseSharedCompilation=false -p:GenerateFullPaths=true
        if ($LASTEXITCODE -ne 0) {
            exit $LASTEXITCODE
        }
    }
}
finally {
    if ($locked) { $mutex.ReleaseMutex() }
    $mutex.Dispose()
}
