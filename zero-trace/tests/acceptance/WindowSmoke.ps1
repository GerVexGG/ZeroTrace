#requires -Version 5.1
# Проверяет опубликованное приложение через UI Automation. Названия программ не сохраняются.
param([string]$Release = "$PSScriptRoot/../../artifacts/ZeroTrace")
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName UIAutomationClient,UIAutomationTypes
$ui = [System.Windows.Automation.AutomationElement]
$tree = [System.Windows.Automation.TreeScope]::Descendants
$path = (Resolve-Path -LiteralPath (Join-Path $Release 'ZeroTrace.exe')).Path
$proc = [Diagnostics.Process]::new()
$proc.StartInfo.FileName = $path
$proc.StartInfo.WorkingDirectory = $Release
$proc.StartInfo.UseShellExecute = $false
$watch = [Diagnostics.Stopwatch]::StartNew()
try {
    if (!$proc.Start()) {throw 'Could not start'}
    $seen = @{}
    $ready = $false
    $expected = @('Программы','Найти программу','Обновить','ТОЛЬКО ЧТЕНИЕ')
    while ($watch.Elapsed.TotalSeconds -lt 25) {
        Start-Sleep -Milliseconds 300
        $proc.Refresh()
        if ($proc.HasExited) { throw "Window exited early, code $($proc.ExitCode)" }
        if ($proc.MainWindowHandle -eq [IntPtr]::Zero) { continue }
        $window = $ui::FromHandle($proc.MainWindowHandle)
        $controls = $window.FindAll($tree, [System.Windows.Automation.Condition]::TrueCondition)
        $labels = [System.Collections.Generic.List[string]]::new()
        foreach ($item in $controls) {
            try { $label = $item.Current.Name } catch {continue}
            if ($label -match '(Не удалось прочитать|Нет ответа от процесса|Несовместимая версия|Нет сохранённого списка|Регистраций не найдено)') {throw "Read failed: $($Matches[0])"}
            if ($label -match '^\s*(Показано\s*)?([0-9/ ]+)?$') { $labels.Add($label) }
            foreach ($key in $expected) {
                if ($label -like "*$key*") { $seen[$key] = 1 }
            }
        }
        # Chromium может разделять текст и динамические числа между узлами.
        if (($labels -join ' ') -match 'Показано\s*(\d+)\s*/\s*(\d+)' -and [int]$Matches[1] -gt 0) {
            $total = [int]$Matches[2]
            $ready = $true
        }
        if ($ready -and $seen.Count -eq $expected.Count) {break}
    }
    Write-Output "UIA: $($seen.Count)/$($expected.Count), rows=$total, elapsed=$($watch.ElapsedMilliseconds)ms, workingSet=$($proc.WorkingSet64)"
    if (!$ready -or $seen.Count -ne $expected.Count) {throw "Incomplete UI: $($seen.Keys -join ', ')"}
} finally {
    if (!$proc.HasExited) {
        $proc.Refresh()
        [void]$proc.CloseMainWindow()
        if (!$proc.WaitForExit(4000)) {Write-Warning 'Test window still open'}
    }
    $proc.Dispose()
}
