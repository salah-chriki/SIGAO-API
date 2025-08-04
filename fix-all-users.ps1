# PowerShell script to fix all users' password hashes
# This script uses the API endpoints to generate proper BCrypt hashes

$baseUrl = "http://localhost:5010/api/Auth"

Write-Host "=== SIGAO API - Fix All Users Password Hashes ===" -ForegroundColor Green
Write-Host ""

# Step 1: Check current admin user status
Write-Host "1. Checking current admin user status..." -ForegroundColor Yellow
try {
    $debugResponse = Invoke-RestMethod -Uri "$baseUrl/debug/admin@onssa.gov.ma" -Method GET
    Write-Host "Admin user found:" -ForegroundColor Green
    Write-Host "  Email: $($debugResponse.email)"
    Write-Host "  Password Hash Valid: $($debugResponse.testPasswordValid)"
    Write-Host "  Hash Length: $($debugResponse.passwordHashLength)"
    Write-Host ""
} catch {
    Write-Host "Error checking admin user: $($_.Exception.Message)" -ForegroundColor Red
    exit 1
}

# Step 2: Generate hashes for common passwords
Write-Host "2. Generating password hashes..." -ForegroundColor Yellow
$passwords = @("TempPass123!", "DefaultPass123!", "AdminPass123!")

try {
    $hashResponse = Invoke-RestMethod -Uri "$baseUrl/generate-hashes" -Method POST -ContentType "application/json" -Body ($passwords | ConvertTo-Json)
    
    Write-Host "Generated hashes:" -ForegroundColor Green
    foreach ($result in $hashResponse.results) {
        Write-Host "  Password: $($result.password)"
        Write-Host "  Hash: $($result.hash)"
        Write-Host "  Verified: $($result.verified)"
        Write-Host ""
    }
} catch {
    Write-Host "Error generating hashes: $($_.Exception.Message)" -ForegroundColor Red
}

# Step 3: Fix all users automatically
Write-Host "3. Fixing all users with corrupted password hashes..." -ForegroundColor Yellow
try {
    $fixResponse = Invoke-RestMethod -Uri "$baseUrl/fix-all-users" -Method POST
    
    Write-Host "Fix completed:" -ForegroundColor Green
    Write-Host "  Total Users: $($fixResponse.totalUsers)"
    Write-Host "  Users processed:" -ForegroundColor Cyan
    
    foreach ($user in $fixResponse.fixedUsers) {
        $color = if ($user.status -eq "Fixed") { "Yellow" } else { "Green" }
        Write-Host "    $($user.email): $($user.status) (Password: $($user.password))" -ForegroundColor $color
    }
    
    if ($fixResponse.errors.Count -gt 0) {
        Write-Host "  Errors:" -ForegroundColor Red
        foreach ($error in $fixResponse.errors) {
            Write-Host "    $($error.email): $($error.error)" -ForegroundColor Red
        }
    }
    
} catch {
    Write-Host "Error fixing users: $($_.Exception.Message)" -ForegroundColor Red
    Write-Host "Response: $($_.Exception.Response)" -ForegroundColor Red
}

# Step 4: Verify admin login works
Write-Host ""
Write-Host "4. Testing admin login..." -ForegroundColor Yellow
try {
    $loginData = @{
        email = "admin@onssa.gov.ma"
        password = "TempPass123!"
    } | ConvertTo-Json

    $loginResponse = Invoke-RestMethod -Uri "$baseUrl/login" -Method POST -ContentType "application/json" -Body $loginData
    
    Write-Host "Login successful!" -ForegroundColor Green
    Write-Host "  User: $($loginResponse.user.fullName)"
    Write-Host "  Role: $($loginResponse.user.role)"
    Write-Host "  Token expires: $($loginResponse.expiresAt)"
    
} catch {
    Write-Host "Login failed: $($_.Exception.Message)" -ForegroundColor Red
    if ($_.Exception.Response) {
        $reader = New-Object System.IO.StreamReader($_.Exception.Response.GetResponseStream())
        $responseBody = $reader.ReadToEnd()
        Write-Host "Response: $responseBody" -ForegroundColor Red
    }
}

Write-Host ""
Write-Host "=== Password Fix Process Complete ===" -ForegroundColor Green
Write-Host ""
Write-Host "Default passwords assigned:" -ForegroundColor Cyan
Write-Host "  admin@onssa.gov.ma: TempPass123!"
Write-Host "  Other users: DefaultPass123!"
Write-Host ""
Write-Host "Remember to change these default passwords in production!" -ForegroundColor Yellow