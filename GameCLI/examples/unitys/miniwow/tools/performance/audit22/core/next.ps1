param([int]$After)
if($After -and (Get-Process -Id $After -ErrorAction Ignore)){Wait-Process -Id $After}
if(!(Test-Path 'C:/MWPerf22/history41/verified.json')){throw 'Prior phase incomplete'}
$env:PYTHONPATH='D:/mwperf22/py'
python -B "$PSScriptRoot/run.py" early,extra,chapter-1,quick mid,extra,chapter-10,quick test41,extra,late,quick advanced,extra,chapter-113,quick advanced,extra,restart,quick income113,extra,chapter-113,income dispatch15,extra,dispatch,routes event41,extra,accepted-event,event opening,extra,blank,opening editor113,editor,chapter-113,focus
