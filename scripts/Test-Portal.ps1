#requires -Version 7.0
param([string]$BaseUrl = 'http://localhost:5080')
$ErrorActionPreference = 'Stop'
$root = $BaseUrl.TrimEnd('/')
$uri = [uri]$root
if (!$uri.IsLoopback) { throw 'Use a local demo server.' }

function Assert-That($Condition, [string]$Message) {
    if (!$Condition) { throw $Message }
}

function Request($Session, [string]$Path, [string]$Method = 'Get', $Body = $null) {
    $parameters = @{ Uri = "$root/$Path"; WebSession = $Session; Method = $Method; SkipHttpErrorCheck = $true }
    if ($null -ne $Body) { $parameters.Body = $Body }
    Invoke-WebRequest @parameters
}

function FormToken($Page) {
    $match = [regex]::Match($Page.Content, 'name="__RequestVerificationToken"[^>]*value="([^"]+)"')
    Assert-That $match.Success 'Anti-forgery form token missing.'
    $match.Groups[1].Value
}

function Post($Session, [string]$Path, [string]$TokenPage, [hashtable]$Fields) {
    $Fields['__RequestVerificationToken'] = FormToken (Request $Session $TokenPage)
    Request $Session $Path 'Post' $Fields
}

function RegisterCustomer {
    $session = [Microsoft.PowerShell.Commands.WebRequestSession]::new()
    $email = "smoke-$([guid]::NewGuid().ToString('N'))@example.test"
    $password = "Smoke!Aa9$([guid]::NewGuid().ToString('N'))"
    $confirmation = Post $session 'Identity/Account/Register' 'Identity/Account/Register' @{
        'Input.Email' = $email
        'Input.Password' = $password
        'Input.ConfirmPassword' = $password
    }
    $match = [regex]::Match($confirmation.Content, 'href="([^"]+)"[^>]*>\s*Click here to confirm your account')
    Assert-That $match.Success 'Development account confirmation link missing.'
    $url = [System.Net.WebUtility]::HtmlDecode($match.Groups[1].Value)
    if ($url.StartsWith('/')) { $url = $root + $url }
    $confirmed = Invoke-WebRequest -Uri $url -WebSession $session -SkipHttpErrorCheck
    Assert-That ($confirmed.StatusCode -eq 200) 'Account confirmation failed.'
    $login = Post $session 'Identity/Account/Login' 'Identity/Account/Login' @{
        'Input.Email' = $email
        'Input.Password' = $password
    }
    Assert-That ($login.Content -match 'Your banking dashboard') 'Customer did not receive the Customer role.'
    $session
}

Write-Host 'Running synthetic smoke tests against the local demo. This creates test accounts and records.'
$first = RegisterCustomer
$second = RegisterCustomer
$profile = Post $first 'Profile/Save' 'Profile' @{ displayName = 'Smoke Customer'; city = 'Pune' }
Assert-That ($profile.Content -match 'Profile saved' -and $profile.Content -match 'Smoke Customer') 'Profile save failed.'

foreach ($product in @('Savings account','Credit card')) {
    $application = Post $first 'Applications/Apply' 'Applications' @{ product = $product }
    Assert-That ($application.Content -match 'Submitted') 'Application submission failed.'
}
$ticket = Post $first 'Support/Create' 'Support' @{ subject = 'Smoke support ticket'; message = 'Synthetic test message.' }
Assert-That ($ticket.Content -match 'Smoke support ticket') 'Ticket creation failed.'

$issued = Post $first 'api/auth/token' '' @{}
Assert-That ($issued.StatusCode -eq 200) 'Token issue failed.'
$jwt = ($issued.Content | ConvertFrom-Json).accessToken
Assert-That (![string]::IsNullOrWhiteSpace($jwt)) 'JWT missing.'
$headers = @{ Authorization = "Bearer $jwt" }
$own = Invoke-WebRequest "$root/api/applications" -Headers $headers -SkipHttpErrorCheck
Assert-That ($own.StatusCode -eq 200) 'Authenticated API request rejected.'
$records = @($own.Content | ConvertFrom-Json)
Assert-That ($records.Count -eq 2) 'Customer application count incorrect.'
$other = Request $second "Applications/Details/$($records[0].id)"
Assert-That ($other.StatusCode -eq 404) 'Customer accessed another customer application.'

$unauthenticated = Invoke-WebRequest "$root/api/applications" -SkipHttpErrorCheck
Assert-That ($unauthenticated.StatusCode -eq 401) 'Missing JWT was accepted.'
$forbidden = Invoke-WebRequest "$root/api/support/tickets" -Headers $headers -SkipHttpErrorCheck
Assert-That ($forbidden.StatusCode -eq 403) 'Customer accessed the staff API.'
$invalid = Invoke-WebRequest "$root/api/applications" -Headers @{Authorization='Bearer invalid-token'} -SkipHttpErrorCheck
Assert-That ($invalid.StatusCode -eq 401) 'Invalid JWT was accepted.'
$csrf = Request $first 'Applications/Apply' 'Post' @{ product = 'Savings account' }
Assert-That ($csrf.StatusCode -eq 400) 'Missing anti-forgery token was accepted.'
Write-Host 'PASS: registration, customer roles, profile, applications, support, ownership, JWT 200/401/403, CSRF.'
