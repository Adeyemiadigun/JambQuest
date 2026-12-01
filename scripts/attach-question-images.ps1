<#
.SYNOPSIS
    Uploads question images to JamQuest and attaches each one to its question.

.DESCRIPTION
    Reads a CSV with two columns, QuestionId and ImagePath, then calls
    POST /api/v1/admin/questions/{questionId}/image for each row.
    Automatically respects HTTP 429 Retry-After headers and paces uploads.
    Requires PowerShell 7+ because it uses Invoke-RestMethod -Form.
#>
[CmdletBinding()]
param(
    [string]$BaseUrl = "http://localhost:5173",

    [Parameter(Mandatory)]
    [string]$AccessToken,

    [Parameter(Mandatory)]
    [string]$MappingFile,

    [int]$DelayMsBetweenRequests = 2200,

    [int]$MaxRetriesOnRateLimit = 5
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
    $attached = $false

    for ($attempt = 1; $attempt -le $MaxRetriesOnRateLimit; $attempt++) {
        try {
            $response = Invoke-RestMethod `
                -Uri "$baseUrl/api/v1/admin/questions/$questionId/image" `
                -Method Post `
                -Headers $headers `
                -Form @{ file = $file }

            Write-Host "Question $questionId -> $($response.imageUrl)"
            $succeeded++
            $attached = $true
            break
        }
        catch {
            $statusCode = $null
            if ($_.Exception.Response -and $_.Exception.Response.StatusCode) {
                $statusCode = [int]$_.Exception.Response.StatusCode
            }

            if ($statusCode -eq 429 -and $attempt -lt $MaxRetriesOnRateLimit) {
                $retrySeconds = 10 * $attempt
                $retryHeader = $_.Exception.Response.Headers["Retry-After"]
                if ($retryHeader -and [int]::TryParse([string]$retryHeader, [ref]$retrySeconds)) {
                    $retrySeconds = [Math]::Max(1, $retrySeconds)
                }

                Write-Warning "Question $questionId hit rate limit (429). Waiting ${retrySeconds}s before retry $attempt/$MaxRetriesOnRateLimit..."
                Start-Sleep -Seconds $retrySeconds
                continue
            }

            Write-Warning "Question $questionId failed: $($_.Exception.Message)"
            break
        }
    }

    if (-not $attached) {
        $failed++
    }
    elseif ($DelayMsBetweenRequests -gt 0) {
        Start-Sleep -Milliseconds $DelayMsBetweenRequests
    }
}

Write-Host ""
Write-Host "Attached: $succeeded  Failed: $failed"

if ($failed -gt 0) {
    exit 1
}
