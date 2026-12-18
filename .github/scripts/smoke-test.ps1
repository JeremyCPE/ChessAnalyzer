# Opens the sample game in the real app, clicks its buttons and checks what it shows.
param([Parameter(Mandatory)] [string] $Screenshot)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes, System.Drawing, System.Windows.Forms

$exe = Get-ChildItem ChessAnalyzer\bin\Release -Recurse -Filter ChessAnalyzer.exe | Select-Object -First 1
$app = Start-Process $exe.FullName -ArgumentList (Resolve-Path samples\opera-game.pgn) -PassThru

function Find([string] $id) {
    $condition = [Windows.Automation.AndCondition]::new(
        [Windows.Automation.PropertyCondition]::new([Windows.Automation.AutomationElement]::ProcessIdProperty, $app.Id),
        [Windows.Automation.PropertyCondition]::new([Windows.Automation.AutomationElement]::AutomationIdProperty, $id))
    [Windows.Automation.AutomationElement]::RootElement.FindFirst([Windows.Automation.TreeScope]::Descendants, $condition)
}

function Wait-Text([string] $id, [string] $pattern, [int] $seconds) {
    $text = $null
    $end = (Get-Date).AddSeconds($seconds)
    while ((Get-Date) -lt $end) {
        if ($app.HasExited) { throw "The app stopped with code $($app.ExitCode)." }
        $text = (Find $id)?.Current.Name
        if ($text -match $pattern) { return Write-Host "$id : $text" }
        Start-Sleep -Milliseconds 300
    }
    throw "'$id' shows '$text' instead of '$pattern'."
}

function Click([string] $id) {
    (Find $id).GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke()
}

try {
    Wait-Text 'Move' '^Start of the game \(33 half-moves\)$' 60
    Click 'Analyse'
    Wait-Text 'Analysis' '^Accuracy: White' 120

    for ($ply = 1; $ply -le 18; $ply++) {
        Click 'Next'
        Wait-Text 'Move' "\($ply/33\)$" 10
    }
    Wait-Text 'Move' '^9\.\.\. b5' 10
    Wait-Text 'Analysis' '^(Inaccuracy|Mistake|Blunder), ' 10

    Click 'Previous'
    Wait-Text 'Move' '^9\. Bg5' 10
    Click 'Next'
    Wait-Text 'Move' '^9\.\.\. b5' 10
}
finally {
    $area = [Windows.Forms.Screen]::PrimaryScreen.Bounds
    $window = [Windows.Automation.AutomationElement]::RootElement.FindFirst(
        [Windows.Automation.TreeScope]::Children,
        [Windows.Automation.PropertyCondition]::new([Windows.Automation.AutomationElement]::ProcessIdProperty, $app.Id))
    if ($window) {
        # Windows adds an invisible border of about 8 pixels on the left, on the right and at the bottom.
        $r = $window.Current.BoundingRectangle
        $area.Intersect([Drawing.Rectangle]::new($r.X + 8, $r.Y, $r.Width - 16, $r.Height - 8))
    }
    $bitmap = [Drawing.Bitmap]::new($area.Width, $area.Height)
    [Drawing.Graphics]::FromImage($bitmap).CopyFromScreen($area.Location, [Drawing.Point]::Empty, $area.Size)
    $bitmap.Save($Screenshot)
    if (-not $app.HasExited) { $app.Kill() }
}
