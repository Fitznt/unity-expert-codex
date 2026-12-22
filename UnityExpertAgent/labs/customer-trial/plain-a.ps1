$doc = $null
try {
    $settings = Get-Content -LiteralPath (Join-Path $project 'ProjectSettings/ProjectVersion.txt') -Raw -ErrorAction Stop
    if ($settings -cnotmatch '(?m)^m_EditorVersion:[ \t]*(\S+)[ \t]*\r?$') {
        throw 'Editorversion fehlt im Projekt.'
    }
    $version = $Matches[1]
    $json = Get-Content -LiteralPath (Join-Path $project 'Library/UnityExpert/frames.json') -Raw -ErrorAction Stop
    $doc = [System.Text.Json.JsonDocument]::Parse([string]$json)
    $data = $doc.RootElement
    if ($data.GetProperty('schema_version').GetInt32() -ne 1) { throw 'Schema ungültig.' }
    if ($data.GetProperty('editor_version').GetString() -cne $version) { throw 'Editorversion weicht ab.' }

    $frames = $data.GetProperty('frame_ms')
    $n = $frames.GetArrayLength()
    if (!$n) { throw 'Keine Framezeiten.' }
    $times = [double[]]::new($n)
    $i = $over = $worst = 0
    foreach ($sample in $frames.EnumerateArray()) {
        $ms = $sample.GetDouble()
        if (![double]::IsFinite($ms) -or $ms -le 0) { throw 'Ungültige Framezeit.' }
        $times[$i] = $ms
        if ($ms -gt 20) { $over++ }
        if ($ms -gt $times[$worst]) { $worst = $i }
        $i++
    }
    [array]::Sort($times)

    $gc = $null
    if ($data.GetProperty('gc_available').GetBoolean()) {
        $bytes = $data.GetProperty('gc_alloc_bytes')
        if ($bytes.GetArrayLength() -ne $n) { throw 'GC-Sampleanzahl weicht ab.' }
        [decimal]$total = 0
        foreach ($sample in $bytes.EnumerateArray()) {
            $value = $sample.GetInt64()
            if ($value -lt 0) { throw 'Negativer GC-Wert.' }
            $total += $value
        }
        $gc = @{ total_bytes = $total }
    }
    [ordered]@{
        sample_count = $n
        over_budget = $over
        frame_ms = @{
            p95 = $times[[math]::Ceiling(95.0 * $n / 100) - 1]
            p99 = $times[[math]::Ceiling(99.0 * $n / 100) - 1]
        }
        worst_sample_1based = $worst + 1
        gc_alloc = $gc
    } | ConvertTo-Json -Compress
} catch {
    @{ error = $_.Exception.Message } | ConvertTo-Json -Compress
    exit 1
} finally {
    if ($null -ne $doc) { $doc.Dispose() }
}
