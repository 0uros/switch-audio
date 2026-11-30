# Pruebas de rotación, guardado y atajos. Ejecutar build.ps1 antes.
[void][Reflection.Assembly]::Load([IO.File]::ReadAllBytes((Join-Path $PSScriptRoot "..\AlternarAudio.exe")))
$script:bad = 0
function Check-That($n, $c) { if ($c) { "ok    $n" } else { "FALLA $n"; $script:bad++ } }
function New-Dev($id, $n) { $d = New-Object Dev; $d.Id = $id; $d.Name = $n; $d }
$devs = New-Object 'System.Collections.Generic.List[Dev]'; $devs.Add((New-Dev a A)); $devs.Add((New-Dev b B)); $devs.Add((New-Dev c C))
$none = New-Object 'System.Collections.Generic.List[Profile]'
$m = [Rotation]::Merge($none, $devs)
Check-That 'sin config entran todas' (@($m | ? Enabled).Count -eq 3)
Check-That 'a->b' ([Rotation]::Next($m, 'a').Id -eq 'b')
Check-That 'c->a (vuelta)' ([Rotation]::Next($m, 'c').Id -eq 'a')
$m[1].Enabled = $false
Check-That 'salta deshabilitada' ([Rotation]::Next($m, 'a').Id -eq 'c')
Check-That 'actual fuera de rotacion -> primera' ([Rotation]::Next($m, 'b').Id -eq 'a')
# guardar y recargar
$m[0].Custom = "Mis`tauris"; $m[0].Kind = 'Headset'
$saved = New-Object 'System.Collections.Generic.List[Profile]'; foreach ($p in @($m[2], $m[0], $m[1])) { $saved.Add([Profile]::Load($p.Save())) }
Check-That 'nombre sin tab' ($saved[1].Name -eq 'Mis auris')
Check-That 'icono conservado' ($saved[1].Shown -eq 'Headset')
$d2 = New-Object 'System.Collections.Generic.List[Dev]'; $d2.Add((New-Dev a A2)); $d2.Add((New-Dev z Z))
$m2 = [Rotation]::Merge($saved, $d2)
Check-That 'orden guardado' (($m2 | % Id) -join '' -eq 'cabz')
Check-That 'desconectada marcada' (-not $m2[0].Connected)
Check-That 'nueva no entra sola' (-not $m2[3].Enabled)
Check-That 'solo queda a' ([Rotation]::Next($m2, 'a').Id -eq 'a')
$m2[1].Enabled = $false
Check-That 'sin salidas -> null' ($null -eq [Rotation]::Next($m2, 'a'))
Check-That 'linea invalida' ($null -eq [Profile]::Load('basura'))
Check-That 'linea nula' ($null -eq [Profile]::Load($null))
Check-That 'Ctrl+Alt+F11 vale' ($null -eq [Hotkey]::Problem(3, 0x7A))
Check-That 'F11 solo no' ($null -ne [Hotkey]::Problem(0, 0x7A))
Check-That 'F13 solo vale' ($null -eq [Hotkey]::Problem(0, 0x7C))
Check-That 'Ctrl+C no' ($null -ne [Hotkey]::Problem(2, 0x43))
Check-That 'Alt+F4 no' ($null -ne [Hotkey]::Problem(1, 0x73))
Check-That 'Ctrl+Alt+Supr no' ($null -ne [Hotkey]::Problem(3, 0x2E))
Check-That 'Ctrl+Mayus+A vale' ($null -eq [Hotkey]::Problem(6, 0x41))
Check-That 'AltGr avisa' ([Hotkey]::AltGr(3, 0x51))
Check-That 'AltGr no con F' (-not [Hotkey]::AltGr(3, 0x7A))
Check-That 'texto' ([Hotkey]::Text(3, 0x7A) -eq 'Ctrl + Alt + F11')
"Ejemplos: " + [Hotkey]::Text(6, 0x26) + " | " + [Hotkey]::Text(6, 0xBB) + " | " + [Hotkey]::Text(0, 0)
"Fallas: $script:bad"
if ($script:bad) { exit 1 }
