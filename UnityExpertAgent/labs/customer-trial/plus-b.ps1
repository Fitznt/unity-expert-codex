$expert = $env:UE_TRIAL_BINARY
try {
    if (-not (Test-Path -LiteralPath $expert -PathType Leaf)) { throw "Unity Expert fehlt." }
    & $expert performance "$project" --fps 50
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
} catch {
    [Console]::Error.WriteLine($_.Exception.Message)
    exit 1
}
