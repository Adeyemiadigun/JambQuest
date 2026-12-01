<#
.SYNOPSIS
    Uploads question images to JamQuest and attaches each one to its question.

.DESCRIPTION
    Reads a CSV with two columns, QuestionId and ImagePath, then calls
    POST /api/v1/admin/questions/{questionId}/image for each row.
    Requires PowerShell 7+ because it uses Invoke-RestMethod -Form.

.EXAMPLE
    ./scripts/attach-question-images.ps1 `
        -AccessToken $env:JAMQUEST_ADMIN_TOKEN `
        -MappingFile ./question-images.csv

    question-images.csv:
        QuestionId,ImagePath
        412,C:\images\1979-q36.png
        418,C:\images\1981-q12.jpg
#>
[CmdletBinding()]
param(
    [string]$BaseUrl = "http://localhost:5173",

    [Parameter(Mandatory)]
    [string]$AccessToken,

    [Parameter(Mandatory)]
    [string]$MappingFile
)

$ErrorActionPreference = "Stop"

if (-not (Test-Path -LiteralPath $MappingFile)) {
    throw "Mapping file not found: $MappingFile"
}

$rows = Import-Csv -LiteralPath $MappingFile
if ($rows.Count -eq 0) {
    throw "Mapping file contains no rows: $MappingFile"
}

$requiredColumns = @("QuestionId", "ImagePath")
$columns = $rows[0].PSObject.Properties.Name
foreach ($column in $requiredColumns) {
    if ($columns -notcontains $column) {
        throw "Mapping file must contain a '$column' column. Found: $($columns -join ', ')"
    }
}

$baseUrl = $BaseUrl.TrimEnd("/")
$headers = @{ Authorization = "Bearer $AccessToken" }
$succeeded = 0
$failed = 0

foreach ($row in $rows) {
    $questionId = 0
    if (-not [int]::TryParse([string]$row.QuestionId, [ref]$questionId) -or $questionId -le 0) {
        Write-Warning "Skipping row with invalid QuestionId '$($row.QuestionId)'."
        $failed++
        continue
    }

    if (-not (Test-Path -LiteralPath $row.ImagePath)) {
        Write-Warning "Question $questionId : image not found at '$($row.ImagePath)'."
        $failed++
        continue
    }

    $file = Get-Item -LiteralPath $row.ImagePath

    try {
        $response = Invoke-RestMethod `
            -Uri "$baseUrl/api/v1/admin/questions/$questionId/image" `
            -Method Post `
            -Headers $headers `
            -Form @{ file = $file }

        Write-Host "Question $questionId -> $($response.imageUrl)"
        $succeeded++
    }
    catch {
        Write-Warning "Question $questionId failed: $($_.Exception.Message)"
        $failed++
    }
}

Write-Host ""
Write-Host "Attached: $succeeded  Failed: $failed"

if ($failed -gt 0) {
    exit 1
}
