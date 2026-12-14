# kiem-tra-requests.ps1 – chạy lần lượt các ca của requests.http bằng curl.exe của Windows, in mã trạng thái THẬT
# Cần: Grading.GrpcService (5101) và Submission.GrpcApi (5000) đang chạy
#   .\kiem-tra-requests.ps1              ca 1 đến 9
#   .\kiem-tra-requests.ps1 -TatCham     ca 10, sau khi đã tắt Grading.GrpcService
param([string]$Api = "http://localhost:5000", [switch]$TatCham)

$curl = Join-Path $env:SystemRoot "System32\curl.exe"
$tmp = [IO.Path]::GetTempFileName(); $bodyFile = [IO.Path]::GetTempFileName()
$script:dat = 0; $script:tong = 0

function Test-Case([string]$name, [int]$expect, [string]$mustContain, [string]$method, [string]$path, [string]$json, [switch]$NoContentType) {
    $a = @("-s", "-o", $tmp, "-w", "%{http_code}", "-X", $method, "$Api$path")
    if ($json) {
        [IO.File]::WriteAllText($bodyFile, $json)
        # curl tự thêm Content-Type khi có thân, "Content-Type:" rỗng để bỏ hẳn
        $a += @("-H", $(if ($NoContentType) { "Content-Type:" } else { "Content-Type: application/json" }), "--data-binary", "@$bodyFile")
    }
    $code = [int](& $curl @a)
    $body = ("" + (Get-Content $tmp -Raw -Encoding UTF8)).Trim() -replace '\s+', ' '
    $ok = ($code -eq $expect) -and $body.Contains($mustContain)
    $script:tong++; if ($ok) { $script:dat++ }
    Write-Host $(if ($ok) { "[DAT] " } else { "[SAI] " }) -ForegroundColor $(if ($ok) { "Green" } else { "Red" }) -NoNewline
    Write-Host ("{0,-36} mong doi {1}  thuc te {2}" -f $name, $expect, $code)
    if ($body) { Write-Host ("      " + $(if ($body.Length -gt 95) { $body.Substring(0, 95) + "..." } else { $body })) -ForegroundColor DarkGray }
}

$dung = '{ "assignmentId": 1, "studentId": "SV001", "answerText": "gRPC dung hop dong .proto de tao client stub va server stub." }'
if ($TatCham) {
    Test-Case "10. Nop bai khi dich vu cham tat" 503 "Dich vu cham bai khong phan hoi" POST "/api/submissions" $dung
} else {
    Test-Case " 1. GET /" 200 "Submission.GrpcApi dang chay" GET "/"
    Test-Case " 2. Nop bai dung (60 ky tu)" 200 '"score":8' POST "/api/submissions" $dung
    Test-Case " 3. Cau tra loi ngan" 200 '"score":3' POST "/api/submissions" '{ "assignmentId": 1, "studentId": "SV001", "answerText": "ok" }'
    Test-Case " 4. Cau tra loi tu 80 ky tu" 200 '"score":10' POST "/api/submissions" '{ "assignmentId": 2, "studentId": "SV002", "answerText": "REST dung o cua truoc cho nguoi dung, gRPC lo loi goi noi bo giua cac dich vu trong he thong." }'
    Test-Case " 5. Thieu answerText" 400 "Thieu answerText." POST "/api/submissions" '{ "assignmentId": 1, "studentId": "SV001" }'
    Test-Case " 6. Thieu studentId" 400 "Thieu studentId." POST "/api/submissions" '{ "assignmentId": 1, "answerText": "ok" }'
    Test-Case " 7. JSON hong" 400 "" POST "/api/submissions" '{ "assignmentId": 1, "studentId": '
    Test-Case " 8. Thieu Content-Type" 415 "" POST "/api/submissions" '{ "assignmentId": 1, "studentId": "SV001", "answerText": "ok" }' -NoContentType
    Test-Case " 9. GET /api/submissions" 405 "" GET "/api/submissions"
}
Write-Host ""
Write-Host "Ket qua: dat $($script:dat)/$($script:tong) ca" -ForegroundColor $(if ($script:dat -eq $script:tong) { "Green" } else { "Yellow" })
Remove-Item $tmp, $bodyFile -ErrorAction SilentlyContinue
