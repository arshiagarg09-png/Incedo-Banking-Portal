param(
    [Parameter(Mandatory = $true)][string]$Bucket,
    [Parameter(Mandatory = $true)][string]$Region,
    [string]$Profile = 'incedo-demo',
    [string]$DotnetPath = 'dotnet'
)
$ErrorActionPreference = 'Stop'
$planJson = aws freetier get-account-plan-state --profile $Profile --region us-east-1 --output json
if ($LASTEXITCODE -ne 0) { throw 'AWS sign-in could not be verified. Run aws login --profile first.' }
$plan = $planJson | ConvertFrom-Json
if ($plan.accountPlanType -ne 'FREE' -or $plan.accountPlanStatus -ne 'ACTIVE' -or
    $plan.accountPlanRemainingCredits.amount -le 0) {
    throw 'AWS demo requires an active Free plan with credits remaining.'
}
Write-Host "AWS Free plan verified. Credits remaining: USD $($plan.accountPlanRemainingCredits.amount)."

$blockJson = aws s3api get-public-access-block --bucket $Bucket --region $Region --profile $Profile --output json
if ($LASTEXITCODE -ne 0) { throw 'Could not verify the bucket or its public access settings.' }
$block = ($blockJson | ConvertFrom-Json).PublicAccessBlockConfiguration
if (!$block.BlockPublicAcls -or !$block.IgnorePublicAcls -or
    !$block.BlockPublicPolicy -or !$block.RestrictPublicBuckets) {
    throw 'All S3 Block Public Access settings must be enabled for this demo.'
}
$env:AWS_PROFILE = $Profile
$env:Kyc__Provider = 'S3'
$env:Kyc__Bucket = $Bucket
$env:Kyc__Region = $Region
$env:Assistant__Provider = 'Rag'
$env:ASPNETCORE_ENVIRONMENT = 'Development'

Push-Location (Split-Path $PSScriptRoot -Parent)
try {
    & $DotnetPath run --no-launch-profile --urls http://localhost:5080
    if ($LASTEXITCODE -ne 0) {throw 'The application stopped with an error.'}
} finally {
    Pop-Location
}
