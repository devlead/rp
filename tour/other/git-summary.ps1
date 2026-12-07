# Summarizes the current Git repository.
$branch = git branch --show-current
$commits = git rev-list --count HEAD
$changes = @(git status --porcelain).Count

Write-Host "Branch : $branch"
Write-Host "Commits: $commits"
Write-Host "Changes: $changes file(s)"

if ($changes -gt 0) {
    Write-Host ''
    git status --short
}
