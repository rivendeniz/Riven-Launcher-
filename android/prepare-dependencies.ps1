$ErrorActionPreference = "Stop"
$androidRoot = $PSScriptRoot
$dependencies = @(
    @{ Url = "https://github.com/alexytomi/androidnsbypass.git"; Path = "androidnsbypass"; Commit = "39026fd27bb3b3dd6560114101eaa4f00be3a0cb" },
    @{ Url = "https://github.com/AngelAuraMC/MioLibPatcher.git"; Path = "MioLibPatcher"; Commit = "9a1f807f2b8e7abfd921a3ed5a69e23ed6540b0c" },
    @{ Url = "https://github.com/libsdl-org/SDL.git"; Path = "app_pojavlauncher/src/main/jni/SDL"; Commit = "6d9f2a2879bd904d8ee682aba446c7e04747b363" },
    @{ Url = "https://github.com/libsdl-org/sdl2-compat.git"; Path = "app_pojavlauncher/src/main/jni/sdl2-compat"; Commit = "d59a51f30a2f4000f0f4947b51248bb30dc30d25" }
)
foreach ($dependency in $dependencies) {
    $path = Join-Path $androidRoot $dependency.Path
    if (-not (Test-Path (Join-Path $path ".git"))) {
        if (Test-Path $path) {
            $existing = Get-ChildItem -LiteralPath $path -Force -ErrorAction SilentlyContinue
            if ($existing) { throw "Dependency path is not empty and is not a Git checkout: $path" }
        }
        git clone --no-checkout $dependency.Url $path
        if ($LASTEXITCODE -ne 0) { throw "Could not clone $($dependency.Url)" }
    }
    git -C $path fetch --depth 1 origin $dependency.Commit
    if ($LASTEXITCODE -ne 0) { throw "Could not fetch pinned source $($dependency.Commit)" }
    git -C $path checkout --detach $dependency.Commit
    if ($LASTEXITCODE -ne 0) { throw "Could not check out pinned source $($dependency.Commit)" }
}
Write-Host "Android native dependencies are ready."