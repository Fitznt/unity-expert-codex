$cli = $env:UE_TRIAL_BINARY
try {
    & $cli performance $project --fps 50
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
} catch {
    [Console]::Error.WriteLine($_.Exception.Message)
    exit 1
}
