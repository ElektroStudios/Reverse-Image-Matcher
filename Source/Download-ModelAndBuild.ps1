# Reverse Image Matcher - download and verify the DINOv2 ONNX model, then build the application.
#
# Downloads DINOv2 Small ONNX (approximately 89 MB) to models/ using curl.exe.
# Verifies its SHA-256 checksum and reuses an existing model if it is valid.
# By default, builds the solution in Release configuration using the .NET SDK.
#
# Options:
#   -SkipBuild  Download or verify the model without building the solution.
#   -RunTests   Run Core and WinForms regression tests after a successful build.
#               This option is ignored when -SkipBuild is specified.
#   -Launch     Launch the Release executable if it exists.
#   -NoPause    Do not wait for a keypress at the end (for CI).
#
# Requires Windows PowerShell 5.1+ or PowerShell 7+, curl.exe for downloading,
# and .NET SDK 10 or later with Windows desktop support for building/testing.
[CmdletBinding()]
param([switch]$SkipBuild, [switch]$RunTests, [switch]$Launch, [switch]$NoPause)
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$modelDir = Join-Path $root 'models'
$model = Join-Path $modelDir 'dinov2-small.onnx'
$expected = '6266C3CD72DB6953CECDCBFEAB9422A9F783D96F1A4E296BA70FFBAC43B54A18'
$url = 'https://huggingface.co/onnx-community/dinov2-small-ONNX/resolve/main/onnx/model.onnx'
if (-not $SkipBuild -and -not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    throw 'Install the .NET 10 SDK (or later) and the Windows Desktop workload in Visual Studio.'
}
New-Item -ItemType Directory -Force -Path $modelDir | Out-Null
if (Test-Path -LiteralPath $model) {
    if ((Get-FileHash -LiteralPath $model -Algorithm SHA256).Hash -ne $expected) {
        throw "Existing model hash differs. Move the file aside and rerun: $model"
    }
    Write-Host 'Model already downloaded and verified.' -ForegroundColor Green
} else {
    $temp = "$model.part"
    try {
        Write-Host 'Downloading DINOv2 Small ONNX (approximately 89 MB)...'
        $curl = Get-Command curl.exe -CommandType Application -ErrorAction SilentlyContinue |
            Select-Object -First 1
        if (-not $curl) {
            throw 'curl.exe was not found in PATH. Install curl and rerun Download-ModelAndBuild.ps1.'
        }
        # Windows PowerShell CI hosts can treat native stderr as a terminating error.
        # The response body goes directly to $temp, so stdout can carry curl diagnostics.
        $curlArguments = @('--fail', '--location', '--retry', '3', '--connect-timeout', '30', '--stderr', '-')
        if ($NoPause) {
            $curlArguments += @('--silent', '--show-error')
        }
        $curlArguments += @('--output', $temp, $url)
        & $curl.Source @curlArguments
        $curlExitCode = $LASTEXITCODE
        if ($curlExitCode -ne 0) {
            throw "Model download failed (curl exit code $curlExitCode)."
        }
        if ((Get-FileHash -LiteralPath $temp -Algorithm SHA256).Hash -ne $expected) { throw 'Model SHA-256 mismatch.' }
        Move-Item -LiteralPath $temp -Destination $model
    } finally {
        if (Test-Path -LiteralPath $temp) { Remove-Item -LiteralPath $temp -Force }
    }
}
if (-not $SkipBuild) {
    & dotnet build (Join-Path $root 'ReverseImageMatcher.slnx') -c Release
    if ($LASTEXITCODE -ne 0) { throw 'Build failed. See the diagnostics above.' }
    if ($RunTests) {
        $previous = $env:REVERSE_IMAGE_MATCHER_TEST_MODEL
        try {
            $env:REVERSE_IMAGE_MATCHER_TEST_MODEL = $model
            & dotnet test (Join-Path $root 'ReverseImageMatcher.Tests\ReverseImageMatcher.Tests.vbproj') -c Release --no-build
            if ($LASTEXITCODE -ne 0) { throw 'Core tests failed.' }
            & dotnet test (Join-Path $root 'ReverseImageMatcher.WinForms.Tests\ReverseImageMatcher.WinForms.Tests.vbproj') -c Release --no-build
            if ($LASTEXITCODE -ne 0) { throw 'WinForms regression tests failed.' }
        } finally { $env:REVERSE_IMAGE_MATCHER_TEST_MODEL = $previous }
    }
}
if ($Launch) {
    $app = Join-Path $root 'ReverseImageMatcher.WinForms\bin\Release\net10.0-windows\ReverseImageMatcher.exe'
    if (-not (Test-Path -LiteralPath $app)) { throw "Build the application first: $app" }
    Start-Process -FilePath $app
}
if (-not $NoPause) { pause }
