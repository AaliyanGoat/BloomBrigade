# Converts the HTML drafts into .docx and .pdf with Word (COM), embedding the pictures.
$src = "C:\Users\Aaliyan\BloomBrigade\Docs\Final\src"
$out = "C:\Users\Aaliyan\BloomBrigade\Docs\Final"
$jobs = @(@("gdd.html","A_243420_PROJECT_GDD"), @("report.html","A_243420_PROJECT_REPORT"))
$w = New-Object -ComObject Word.Application
$w.Visible = $false
foreach ($j in $jobs) {
  $d = $w.Documents.Open("$src\$($j[0])", $false, $true)
  $d.PageSetup.TopMargin = 54; $d.PageSetup.BottomMargin = 54; $d.PageSetup.LeftMargin = 60; $d.PageSetup.RightMargin = 60
  $usable = $d.PageSetup.PageWidth - $d.PageSetup.LeftMargin - $d.PageSetup.RightMargin
  $n = $d.InlineShapes.Count
  for ($i = 1; $i -le $n; $i++) {
    $s = $d.InlineShapes.Item($i); $wd = $s.Width; $ht = $s.Height
    if ($s.LinkFormat -ne $null) { $s.LinkFormat.SavePictureWithDocument = $true; $s.LinkFormat.BreakLink() }
    $s = $d.InlineShapes.Item($i); $s.LockAspectRatio = -1
    if ($wd -gt $usable) { $ht = $ht * $usable / $wd; $wd = $usable }
    $s.Width = $wd; $s.Height = $ht
  }
  # footer with name and page number
  $f = $d.Sections(1).Footers(1).Range
  $f.Text = "Bloom Brigade  |  Muhammad Aaliyan  |  243420  |  Section A  |  page "
  $f.Font.Size = 8
  $f.Collapse(0); $d.Sections(1).Footers(1).Range.Fields.Add($f, 33) | Out-Null
  $d.SaveAs2("$out\$($j[1]).docx", 16)
  $d.SaveAs2("$out\$($j[1]).pdf", 17)
  "$($j[1]): $($d.ComputeStatistics(2)) pages"
  $d.Close($false)
}
$w.Quit()
