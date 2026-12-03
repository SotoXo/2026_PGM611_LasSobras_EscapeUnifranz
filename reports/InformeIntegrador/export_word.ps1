param([string]$InputDoc,[string]$OutputPdf,[switch]$Update)
$InputDoc = $InputDoc.Replace('/','\')
$OutputPdf = $OutputPdf.Replace('/','\')
$wordApp = New-Object -ComObject Word.Application
$wordApp.Visible = $false
$wordApp.DisplayAlerts = 0
try {
    $wordDocument = $wordApp.Documents.Open($InputDoc, $false, (-not $Update.IsPresent))
    if ($Update) {
        $wordDocument.Fields.Update() | Out-Null
        foreach ($toc in $wordDocument.TablesOfContents) { $toc.Update() }
        foreach ($tof in $wordDocument.TablesOfFigures) { $tof.Update() }
        $wordDocument.Repaginate()
        $wordDocument.Fields.Update() | Out-Null
        foreach ($toc in $wordDocument.TablesOfContents) { $toc.UpdatePageNumbers() }
        foreach ($tof in $wordDocument.TablesOfFigures) { $tof.UpdatePageNumbers() }
        $wordDocument.Save()
    }
    $wordDocument.ExportAsFixedFormat($OutputPdf,17)
    Write-Output 'PDF exportado.'
    try { $wordDocument.Close(0) } catch {}
} finally { try { $wordApp.Quit() } catch {} }
