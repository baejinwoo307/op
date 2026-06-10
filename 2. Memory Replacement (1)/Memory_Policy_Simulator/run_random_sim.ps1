# Matches Core.cs + Form1 Random (length 5-49, chars A-Y)

function Simulate-Policy {
    param([string]$s, [int]$frames, [string]$policy)

    $fw = [System.Collections.Generic.List[char]]::new()
    $ref = [System.Collections.Generic.List[bool]]::new()
    $hc = [System.Collections.Generic.List[int]]::new()
    $clock = 0
    $hit = 0
    $fault = 0

    foreach ($ch in $s.ToCharArray()) {
        $hitIndex = $fw.IndexOf($ch)
        if ($hitIndex -ge 0) {
            $hit++
            if ($policy -eq 'SC') { $ref[$hitIndex] = $true }
            elseif ($policy -eq 'C') { $hc[$hitIndex]++ }
        }
        else {
            $fault++
            if ($fw.Count -ge $frames) {
                if ($policy -eq 'FIFO') {
                    $fw.RemoveAt(0); $ref.RemoveAt(0); $hc.RemoveAt(0)
                    $fw.Add($ch); $ref.Add($true); $hc.Add(0)
                }
                elseif ($policy -eq 'SC') {
                    while ($true) {
                        if (-not $ref[$clock]) {
                            $victim = $clock
                            $clock = ($clock + 1) % $frames
                            break
                        }
                        $ref[$clock] = $false
                        $clock = ($clock + 1) % $frames
                    }
                    $fw[$victim] = $ch
                    $ref[$victim] = $true
                    $hc[$victim] = 0
                }
                else {
                    while ($hc[0] -ge 2) {
                        $deferred = $fw[0]
                        $fw.RemoveAt(0); $ref.RemoveAt(0); $hc.RemoveAt(0)
                        $fw.Add($deferred); $ref.Add($true); $hc.Add(0)
                    }
                    $fw[0] = $ch
                    $ref[0] = $true
                    $hc[0] = 0
                }
            }
            else {
                $fw.Add($ch); $ref.Add($true); $hc.Add(0)
            }
        }
    }

    $total = $hit + $fault
    $rate = if ($total -gt 0) { [math]::Round(100.0 * $fault / $total, 1) } else { 0 }
    return @{ Hit = $hit; Fault = $fault; Rate = $rate }
}

$trials = 20
$frameSize = 5
$rng = [System.Random]::new(42)

$results = @{
    FIFO = [System.Collections.Generic.List[double]]::new()
    SC   = [System.Collections.Generic.List[double]]::new()
    C    = [System.Collections.Generic.List[double]]::new()
}

Write-Host "=== Random Simulation (20 trials, Frame=$frameSize, seed=42) ==="
Write-Host "Matches simulator: length 5-49, chars A-Y (ASCII 65-89)"
Write-Host ""
Write-Host ("{0,-4} {1,-6} {2,-12} {3,-18} {4,-10}" -f "Run", "Len", "FIFO(%)", "SecondChance(%)", "Custom(%)")
Write-Host ("-" * 55)

for ($t = 1; $t -le $trials; $t++) {
    $len = $rng.Next(5, 50)
    $sb = [System.Text.StringBuilder]::new()
    for ($i = 0; $i -lt $len; $i++) {
        [void]$sb.Append([char]$rng.Next(65, 90))
    }
    $s = $sb.ToString()

    $f = Simulate-Policy $s $frameSize 'FIFO'
    $sc = Simulate-Policy $s $frameSize 'SC'
    $c = Simulate-Policy $s $frameSize 'C'

    $results.FIFO.Add($f.Rate)
    $results.SC.Add($sc.Rate)
    $results.C.Add($c.Rate)

    Write-Host ("{0,-4} {1,-6} {2,-12} {3,-18} {4,-10}" -f $t, $len, $f.Rate, $sc.Rate, $c.Rate)
}

function Get-Stats($list) {
    $avg = ($list | Measure-Object -Average).Average
    $min = ($list | Measure-Object -Minimum).Minimum
    $max = ($list | Measure-Object -Maximum).Maximum
    $variance = 0.0
    foreach ($x in $list) { $variance += [math]::Pow($x - $avg, 2) }
    $stdev = [math]::Sqrt($variance / ($list.Count - 1))
    return @{ Avg = [math]::Round($avg, 1); Stdev = [math]::Round($stdev, 1); Min = $min; Max = $max }
}

Write-Host ""
Write-Host "=== Summary ==="
foreach ($p in @(@{Name='FIFO'; Key='FIFO'}, @{Name='Second Chance'; Key='SC'}, @{Name='Custom'; Key='C'})) {
    $st = Get-Stats $results[$p.Key]
    Write-Host ("{0}: Avg={1}%  Stdev={2}%  Min={3}%  Max={4}%" -f $p.Name, $st.Avg, $st.Stdev, $st.Min, $st.Max)
}
