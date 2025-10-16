# PowerShell script to make repositories private using GitHub API
# You need to set your GitHub token first

$repos = @(
    "SRO.PK2Viewer-Standalone",
    "silkroad-alchemy-app", 
    "Level-1-Beginner-Personal-Blog",
    "spacetimedb-dashboard-fixed",
    "Chat",
    "fitness-app-api"
)

$token = Read-Host "Enter your GitHub Personal Access Token (get it from https://github.com/settings/tokens)"
$headers = @{
    "Authorization" = "token $token"
    "Accept" = "application/vnd.github.v3+json"
}

foreach ($repo in $repos) {
    try {
        $body = @{
            name = $repo
            private = $true
        } | ConvertTo-Json
        
        $response = Invoke-RestMethod -Uri "https://api.github.com/repos/vasilealfredbrad/$repo" -Method PATCH -Headers $headers -Body $body -ContentType "application/json"
        
        if ($response.private -eq $true) {
            Write-Host "✅ $repo is now private" -ForegroundColor Green
        } else {
            Write-Host "❌ Failed to make $repo private" -ForegroundColor Red
        }
    }
    catch {
        Write-Host "❌ Error with $repo : $($_.Exception.Message)" -ForegroundColor Red
    }
}

Write-Host "`n🎉 Script completed!" -ForegroundColor Cyan
