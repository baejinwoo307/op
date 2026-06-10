function Simulate-Policy {
    param([string]$s, [int]$frames, [string]$policy)
    $fw = [System.Collections.Generic.List[char]]::new()
    $ref = [System.Collections.Generic.List[bool]]::new()
    $hc = [System.Collections.Generic.List[int]]::new()
    $clock = 0; $hit = 0; $fault = 0
    foreach ($ch in $s.ToCharArray()) {
        $hitIndex = $fw.IndexOf($ch)
        if ($hitIndex -ge 0) {
            $hit++
            if ($policy -eq 'SC') { $ref[$hitIndex] = $true }
            elseif ($policy -eq 'C') { $hc[$hitIndex]++ }
        } else {
            $fault++
            if ($fw.Count -ge $frames) {
                if ($policy -eq 'FIFO') {
                    $fw.RemoveAt(0); $ref.RemoveAt(0); $hc.RemoveAt(0)
                    $fw.Add($ch); $ref.Add($true); $hc.Add(0)
                } elseif ($policy -eq 'SC') {
                    while ($true) {
                        if (-not $ref[$clock]) { $victim = $clock; $clock = ($clock + 1) % $frames; break }
                        $ref[$clock] = $false; $clock = ($clock + 1) % $frames
                    }
                    $fw[$victim] = $ch; $ref[$victim] = $true; $hc[$victim] = 0
                } else {
                    while ($hc[0] -ge 2) {
                        $d = $fw[0]; $fw.RemoveAt(0); $ref.RemoveAt(0); $hc.RemoveAt(0)
                        $fw.Add($d); $ref.Add($true); $hc.Add(0)
                    }
                    $fw[0] = $ch; $ref[0] = $true; $hc[0] = 0
                }
            } else { $fw.Add($ch); $ref.Add($true); $hc.Add(0) }
        }
    }
    $t = $hit + $fault
    return [math]::Round(100.0 * $fault / $t, 1)
}

function Get-Rates($s, $f) {
    return @{
        FIFO = Simulate-Policy $s $f 'FIFO'
        SC   = Simulate-Policy $s $f 'SC'
        C    = Simulate-Policy $s $f 'C'
    }
}

Write-Host "=== Designed strings (frame 3) ==="
$designed = @('ABCAADA','ABABACA','ABABAC','ABCABC','ABCB','ABABABAB','ABCABABC','ABACABAC','AABBAABBA','ABCABCAB')
foreach ($s in $designed) {
    $r = Get-Rates $s 3
    $gap = [math]::Max($r.FIFO, [math]::Max($r.SC, $r.C)) - [math]::Min($r.FIFO, [math]::Min($r.SC, $r.C))
    Write-Host "$s  FIFO=$($r.FIFO) SC=$($r.SC) C=$($r.C)  gap=$gap"
}

Write-Host "`n=== Designed strings (frame 5) ==="
foreach ($s in $designed) {
    $r = Get-Rates $s 5
    $gap = [math]::Max($r.FIFO, [math]::Max($r.SC, $r.C)) - [math]::Min($r.FIFO, [math]::Min($r.SC, $r.C))
    Write-Host "$s  FIFO=$($r.FIFO) SC=$($r.SC) C=$($r.C)  gap=$gap"
}

Write-Host "`n=== Locality-heavy random-like (repeat blocks, frame 3) ==="
$local = @(
    ('ABCDE' * 4),
    ('ABC' * 8),
    ('ABABABABCDCD'),
    ('AABBCCDDEE' * 2),
    ('XYXYXYXYABAB'),
    ([string]::new('A',20) + 'BCDEF')
)
foreach ($s in $local) {
    $r = Get-Rates $s 3
    $gap = [math]::Max($r.FIFO, [math]::Max($r.SC, $r.C)) - [math]::Min($r.FIFO, [math]::Min($r.SC, $r.C))
    Write-Host "len=$($s.Length) FIFO=$($r.FIFO) SC=$($r.SC) C=$($r.C) gap=$gap"
}

Write-Host "`n=== Search random patterns with locality (frame 3, 500 samples) ==="
$rng = [System.Random]::new(123)
$best = @()
for ($i = 0; $i -lt 500; $i++) {
    $len = $rng.Next(15, 40)
    # 70% repeat from small pool, 30% random
    $pool = @('A','B','C','D','E')
    $sb = [System.Text.StringBuilder]::new()
    for ($j = 0; $j -lt $len; $j++) {
        if ($rng.NextDouble() -lt 0.7) { [void]$sb.Append($pool[$rng.Next(5)]) }
        else { [void]$sb.Append([char]$rng.Next(65, 90)) }
    }
    $s = $sb.ToString()
    $r = Get-Rates $s 3
    $gap = [math]::Max($r.FIFO, [math]::Max($r.SC, $r.C)) - [math]::Min($r.FIFO, [math]::Min($r.SC, $r.C))
    if ($gap -ge 8) { $best += [pscustomobject]@{S=$s; F=$r.FIFO; SC=$r.SC; C=$r.C; Gap=$gap} }
}
$best | Sort-Object Gap -Descending | Select-Object -First 10 | ForEach-Object {
    Write-Host "gap=$($_.Gap) FIFO=$($_.F) SC=$($_.SC) C=$($_.C)  $($_.S.Substring(0,[math]::Min(30,$_.S.Length)))..."
}
