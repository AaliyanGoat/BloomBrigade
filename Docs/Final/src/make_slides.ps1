# Builds A_243420_PROJECT_PRESENTATION.pptx with PowerPoint (COM).
param([string]$Out = "C:\Users\Aaliyan\BloomBrigade\Docs\Final\A_243420_PROJECT_PRESENTATION.pptx")
$img = "C:\Users\Aaliyan\BloomBrigade\Docs\Final\img"
$pp = New-Object -ComObject PowerPoint.Application
$pres = $pp.Presentations.Add(0)   # no window
$pres.PageSetup.SlideWidth = 960; $pres.PageSetup.SlideHeight = 540

function RGB($r,$g,$b) { return $r + 256*$g + 65536*$b }
$dark = RGB 60 34 8; $amber = RGB 242 178 51; $cream = RGB 255 246 221; $orange = RGB 184 110 0

function New-Slide($title) {
  $s = $pres.Slides.Add($pres.Slides.Count + 1, 12)   # blank
  $s.FollowMasterBackground = 0
  $s.Background.Fill.ForeColor.RGB = $cream
  $bar = $s.Shapes.AddShape(1, 0, 0, 960, 78); $bar.Fill.ForeColor.RGB = $amber; $bar.Line.Visible = 0
  $t = $s.Shapes.AddTextbox(1, 36, 12, 880, 56)
  $t.TextFrame.TextRange.Text = $title
  $t.TextFrame.TextRange.Font.Size = 32; $t.TextFrame.TextRange.Font.Bold = 1
  $t.TextFrame.TextRange.Font.Name = "Arial Black"; $t.TextFrame.TextRange.Font.Color.RGB = $dark
  $n = $s.Shapes.AddTextbox(1, 820, 505, 120, 24)
  $n.TextFrame.TextRange.Text = "Bloom Brigade  |  " + $pres.Slides.Count
  $n.TextFrame.TextRange.Font.Size = 11; $n.TextFrame.TextRange.Font.Color.RGB = $orange
  return $s
}
function Add-Bullets($s, $lines, $x, $y, $w, $h, $size) {
  $b = $s.Shapes.AddTextbox(1, $x, $y, $w, $h)
  $tr = $b.TextFrame.TextRange
  $tr.Text = ($lines -join "`r")
  $tr.Font.Size = $size; $tr.Font.Name = "Calibri"; $tr.Font.Color.RGB = $dark
  $tr.ParagraphFormat.Bullet.Visible = 1; $tr.ParagraphFormat.Bullet.Character = 8226
  $tr.ParagraphFormat.SpaceAfter = 6
  $b.TextFrame.WordWrap = -1
  return $b
}
function Add-Pic($s, $file, $x, $y, $w) {
  $p = "$img\$file"
  if (Test-Path $p) { $pic = $s.Shapes.AddPicture($p, 0, -1, $x, $y); $r = $pic.Height / $pic.Width; $pic.Width = $w; $pic.Height = $w * $r; $pic.Line.Visible = -1; $pic.Line.ForeColor.RGB = $orange; return $pic }
}
function Add-Note($s, $text) { $s.NotesPage.Shapes.Placeholders(2).TextFrame.TextRange.Text = $text }

# 1 Title
$s = $pres.Slides.Add(1, 12); $s.FollowMasterBackground = 0
$s.Background.Fill.ForeColor.RGB = RGB 247 162 27
Add-Pic $s "cover.png" 250 20 460 | Out-Null
$t = $s.Shapes.AddTextbox(1, 80, 400, 800, 120)
$t.TextFrame.TextRange.Text = "Semester Project  |  CG223 Game Programming`rMuhammad Aaliyan  |  243420  |  Section A  |  Instructor: Muhammad Saqib Raza"
$t.TextFrame.TextRange.ParagraphFormat.Alignment = 2
$t.TextFrame.TextRange.Font.Size = 20; $t.TextFrame.TextRange.Font.Bold = 1; $t.TextFrame.TextRange.Font.Color.RGB = RGB 255 255 255
Add-Note $s "Minute 0-2: pitch. Bloom Brigade is my take on Mob Control: bees instead of runners, flowers instead of gates, and the twist is that flowers wilt."

# 2 Original + twist
$s = New-Slide "Inspired by Mob Control - with a twist"
Add-Bullets $s @("Original: Mob Control (VOODOO), 100M+ downloads - hold to fire runners, gates multiply them","Bloom Brigade: a hive fires bees, flowers multiply them (x2, x3, +5)","Twist - WILTING FLOWERS: each bonus bee uses a petal; at 0 the flower closes for 6 s","So the player must keep moving between flowers instead of parking under the best gate","Own name, own characters and story: the bees vs the Wasp Empress") 36 100 520 380 20 | Out-Null
Add-Pic $s "shot_play.png" 610 95 175 | Out-Null
Add-Note $s "Explain the twist: one petal per bonus bee, ring drains, flower greys out and reopens. It changes how the game plays: you aim, then move."

# 3 Audience & loop
$s = New-Slide "Audience and core loop"
Add-Bullets $s @("Audience: casual mobile players 8+, 1-3 minute levels, one thumb","Loop: aim > hold to fire > bees multiply > fight wasps > hit the nest > flower wilts > move","Meta: honey > 5 upgrades (cost x1.5) > hive evolves at Fire rate 3, 6, 9","Stars, reward cards, 11 skins, 10 missions, daily gift, Hard Mode","Online Daily Challenge: +150 honey for today's level") 36 100 880 380 22 | Out-Null

# 4 Trailer
$s = New-Slide "Trailer (real gameplay)"
Add-Pic $s "trailer_still.png" 380 92 200 | Out-Null
$t = $s.Shapes.AddTextbox(1, 36, 470, 880, 30); $t.TextFrame.TextRange.Text = "Play: A_243420_PROJECT_TRAILER (link in the submission folder)"; $t.TextFrame.TextRange.Font.Size = 18; $t.TextFrame.TextRange.ParagraphFormat.Alignment = 2
Add-Note $s "Play the trailer video here (about 50 seconds)."

# 5 Content
$s = New-Slide "Content (brief minimum for one student)"
$tb = $s.Shapes.AddTable(7, 3, 60, 100, 840, 330).Table
$rows = @(@("Requirement","Minimum","Bloom Brigade"),@("Levels","10","15 (2 bosses, 3 marches, night level)"),@("Shop upgrades (ScriptableObjects)","4","5"),@("Evolutions / unlockables","3","3 hive stages, 2 special bees, 11 skins"),@("Enemy / obstacle types","4","7 wasps + thorns, rocks, logs, wind, mushrooms"),@("Play time to finish","15 min","8-15 min (3 testers; 15 min on a budget phone)"),@("Online feature","1","Daily Challenge (UnityWebRequest)"))
for ($r=0; $r -lt 7; $r++) { for ($c=0; $c -lt 3; $c++) { $cell = $tb.Cell($r+1,$c+1).Shape.TextFrame.TextRange; $cell.Text = $rows[$r][$c]; $cell.Font.Size = 16; if ($r -eq 0) { $cell.Font.Bold = 1 } } }

# 6 Live demo
$s = New-Slide "Live demo (the Android build, not the Editor)"
Add-Bullets $s @("Main menu: Daily Challenge card (online) and daily gift","World map: pick a level, intro hint, tap to start","Play: aim, flowers multiply, flowers wilt, Queen Bee launch","Win: stars, reward cards, mock ad for 2x honey","Shop: buy an upgrade, honey drops, cost grows x1.5","Close and reopen the app: progress is still there (save)","Airplane mode: the challenge card says offline, the game still plays") 36 100 560 400 20 | Out-Null
Add-Pic $s "shot_menu.png" 640 95 165 | Out-Null
Add-Note $s "Minutes 2-6. Demo on the phone (or the Windows build)."

# 7 Systems
$s = New-Slide "How it is built"
Add-Pic $s "systems_diagram.png" 60 90 840 | Out-Null
Add-Note $s "GameManager is a finite state machine. Every other system listens to its events. All numbers are ScriptableObjects."

# 8 Course topics
$s = New-Slide "Course topics in the game"
$tb = $s.Shapes.AddTable(9, 2, 40, 92, 880, 400).Table
$rows = @(@("Topic","Where"),@("Physics","Wasps and Queen Bee Rigidbodies, triggers, nest shatters into physics chunks"),@("Controllers & camera","Drag / keys; fixed camera with Cinemachine Impulse shake"),@("UI & saving","Full screen flow, saved settings and progress"),@("AI / FSM","GameManager states; camp wasps; Empress boss phases"),@("Animation","Hive Animator: Idle, Firing, Hit, Celebrate"),@("ScriptableObjects","15 levels, 7 wasps, 5 upgrades, missions, skins"),@("Optimization","Object pools; Profiler-guided fixes (next slide)"),@("APIs","Daily Challenge with UnityWebRequest, works offline"))
for ($r=0; $r -lt 9; $r++) { for ($c=0; $c -lt 2; $c++) { $cell = $tb.Cell($r+1,$c+1).Shape.TextFrame.TextRange; $cell.Text = $rows[$r][$c]; $cell.Font.Size = 15; if ($r -eq 0) { $cell.Font.Bold = 1 } } }
$tb.Columns(1).Width = 220; $tb.Columns(2).Width = 660

# 9 Deep dive
$s = New-Slide "Hardest system: hundreds of bees on a budget phone"
Add-Bullets $s @("Problem: OPPO (Snapdragon 680) - 150 bees = 1,200 objects = 14 FPS","Profiler: too many objects and draw calls; GPU bound on the Adreno 610","Fix 1: crowd loop - bees have no Rigidbody/collider/Update; one loop moves and tests all","Fix 2: picture copies - each bee look rendered once, whole swarm = 1 mesh, 1 draw","Fix 3: 60 Hz mode, 2/3-size screen with dynamic resolution on Lowest","Tried and rejected after measuring: GPU instancing (slower), static batching","Result (Lowest): Level 1 26.7 > 58.8 FPS, Level 14 16.7 > 56.7 FPS") 36 100 880 400 20 | Out-Null
Add-Note $s "Minutes 6-8: technical deep dive. Show BeeSpawner crowd loop and BeeImpostors if asked."

# 10 Testing
$s = New-Slide "Testing and bugs fixed"
Add-Bullets $s @("Playtests: Huriya (OPPO) 15 min, Sofan (Poco X3) 10 min, Azaan (S24 Ultra) 8-9 min for all 15 levels","Bugs fixed: tap-to-start blocked by HUD text, font X looked like H, magenta wasp shader","Garbage every physics step (Profiler) > reused arrays > 0 bytes per frame","Web: saves lost on reload > PlayerPrefs; short sounds failed AAC > padded","Tested on a phone that is not my development PC; no crash in testing") 36 100 880 400 20 | Out-Null

# 11 Thanks
$s = New-Slide "Thank you - questions?"
Add-Bullets $s @("GitHub: github.com/AaliyanGoat/BloomBrigade (59+ commits, 18 Nov - 18 Dec)","Builds: Android .apk, Windows .exe, WebGL","Credits: Kenney, Quaternius, Poly Haven (CC0); Kevin MacLeod music (CC BY 4.0); Sketchfab models; Flaticon icons","AI use: Claude Code, declared in the AI-use log") 36 110 600 360 20 | Out-Null
Add-Pic $s "icon.png" 700 120 200 | Out-Null
Add-Note $s "Minutes 8-10: viva."

$pres.SaveAs($Out)
$pres.SaveAs($Out.Replace(".pptx",".pdf"), 32)
$pres.Close(); $pp.Quit()
"saved"
