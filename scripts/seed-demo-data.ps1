<#
.SYNOPSIS
    Seeds a fresh LeaveTrack database with one HR, one Manager, and one
    Employee account, so you don't have to click through the UI every
    time you drop the MongoDB collections during testing.

.PARAMETER ApiUrl
    Base URL of the running API, e.g. https://localhost:65087/api
    (check the port Swagger opens on — it changes per run).

.EXAMPLE
    .\seed-demo-data.ps1 -ApiUrl https://localhost:65087/api
#>
param(
    [Parameter(Mandatory = $true)]
    [string]$ApiUrl
)

# Self-signed dev certs otherwise fail this script's HTTPS calls.
if ($PSVersionTable.PSVersion.Major -ge 6) {
    $skipCertCheck = @{ SkipCertificateCheck = $true }
} else {
    $skipCertCheck = @{}
    [System.Net.ServicePointManager]::ServerCertificateValidationCallback = { $true }
}

$password = "DemoPass123"

function Invoke-Json($Method, $Uri, $Body, $Token) {
    $headers = @{ "Content-Type" = "application/json" }
    if ($Token) { $headers["Authorization"] = "Bearer $Token" }
    $json = $Body | ConvertTo-Json
    return Invoke-RestMethod -Method $Method -Uri $Uri -Headers $headers -Body $json @skipCertCheck
}

Write-Host "Registering HR (bootstrap account)..." -ForegroundColor Cyan
$hr = Invoke-Json POST "$ApiUrl/employees" @{
    fullName        = "Demo HR"
    email           = "hr@demo.local"
    password        = $password
    department      = "Engineering"
    managerId       = $null
    annualLeaveDays = 20
    role            = 2 # Hr
}
$hrLogin = Invoke-Json POST "$ApiUrl/auth/login" @{ email = "hr@demo.local"; password = $password }
Write-Host "  HR id: $($hr.id)" -ForegroundColor DarkGray

Write-Host "Registering Manager (via HR token)..." -ForegroundColor Cyan
$manager = Invoke-Json POST "$ApiUrl/employees" @{
    fullName        = "Demo Manager"
    email           = "manager@demo.local"
    password        = $password
    department      = "Engineering"
    managerId       = $null
    annualLeaveDays = 20
    role            = 1 # Manager
} $hrLogin.token
Write-Host "  Manager id: $($manager.id)" -ForegroundColor DarkGray

Write-Host "Registering Employee (reports to Manager)..." -ForegroundColor Cyan
$employee = Invoke-Json POST "$ApiUrl/employees" @{
    fullName        = "Demo Employee"
    email           = "employee@demo.local"
    password        = $password
    department      = "Engineering"
    managerId       = $manager.id
    annualLeaveDays = 20
    role            = 0 # Employee
}
Write-Host "  Employee id: $($employee.id)" -ForegroundColor DarkGray

Write-Host ""
Write-Host "Done. All three accounts use the password: $password" -ForegroundColor Green
Write-Host "  hr@demo.local"
Write-Host "  manager@demo.local"
Write-Host "  employee@demo.local"
