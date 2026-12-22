$doc = $null
try {
    $settings = Get-Content -LiteralPath (Join-Path $project 'ProjectSettings/ProjectVersion.txt') -Raw -ErrorAction Stop
    $version = [regex]::Matches($settings, '(?m)^[ \t]*m_EditorVersion:[ \t]*(\S+)[ \t]*\r?$')
    $raw = Get-Content -LiteralPath (Join-Path $project 'Library/UnityExpert/frames.json') -Raw -ErrorAction Stop
    $doc = [System.Text.Json.JsonDocument]::Parse($raw)
    $root = $doc.RootElement
    if ($root.GetProperty('schema_version').GetInt32() -ne 1) { throw 'Unbekanntes Schema' }
    if ($version.Count -ne 1 -or $root.GetProperty('editor_version').GetString() -cne $version[0].Groups[1].Value) {
        throw 'Editorversion fehlt oder stimmt nicht überein'
    }

    $frames = $root.GetProperty('frame_ms')
    $n = $frames.GetArrayLength()
    if (!$n) { throw 'Keine Framezeiten' }
    $ms = [double[]]::new($n)
    $i = $over = $worst = 0
    foreach ($frame in $frames.EnumerateArray()) {
        $t = $frame.GetDouble()
        if (![double]::IsFinite($t) -or $t -le 0) { throw 'Ungültige Framezeit' }
        $ms[$i] = $t
        if ($t -gt 20) { $over++ }
        if ($t -gt $ms[$worst]) { $worst = $i }
        $i++
    }

    $gc = $null
    if ($root.GetProperty('gc_available').GetBoolean()) {
        $bytes = $root.GetProperty('gc_alloc_bytes')
        if ($bytes.GetArrayLength() -ne $n) { throw 'GC-Samplezahl stimmt nicht' }
        $total = [decimal]0
        foreach ($sample in $bytes.EnumerateArray()) {
            $value = $sample.GetInt64()
            if ($value -lt 0) { throw 'Negativer GC-Wert' }
            $total += $value
        }
        $gc = @{ total_bytes = $total }
    }

    [array]::Sort($ms)
    [ordered]@{
        sample_count = $n
        over_budget = $over
        frame_ms = @{
            p95 = $ms[[math]::Ceiling(95.0 * $n / 100) - 1]
            p99 = $ms[[math]::Ceiling(99.0 * $n / 100) - 1]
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
