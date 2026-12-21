$ErrorActionPreference = 'Stop'
$project = Join-Path (Split-Path -Parent $PSScriptRoot) 'AnchorFeeds\AnchorFeeds.csproj'
. (Join-Path (Split-Path -Parent $PSScriptRoot) 'scripts\Get-NextReleaseVersion.ps1')

$date = [datetime]::new(2026, 1, 2)
if ((Get-NextReleaseVersion -Date $date -ExistingVersions @('1.0.7', 'v2026.01.01.8')) -ne '2026.01.02.0') {
    throw 'The first release of the day must start at iteration 0.'
}
if ((Get-NextReleaseVersion -Date $date -ExistingVersions @('2026.01.02.1', 'v2026.01.02.8', 'v2026.01.02.2^{}')) -ne '2026.01.02.9') {
    throw 'The next release must follow the highest existing iteration.'
}
try {
    Get-NextReleaseVersion -Date $date -ExistingVersions @('v2026.01.02.999')
    throw 'Iteration overflow was accepted.'
}
catch {
    if ($_.Exception.Message -notlike 'No release iterations remain*') { throw }
}

$validCases = @(
    @('2002.01.01.0', '2.1.1000'),
    @('2024.02.29.0', '24.2.29000'),
    @('2026.01.02.0', '26.1.2000'),
    @('2026.01.02.1', '26.1.2001'),
    @('2026.01.02.3', '26.1.2003'),
    @('2026.12.20.999', '26.12.20999'),
    @('2255.12.31.999', '255.12.31999')
)
foreach ($case in $validCases) {
    $result = & dotnet msbuild $project -nologo -t:ValidateCalVer -getProperty:InstallerProductVersion "-p:Version=$($case[0])"
    if ($LASTEXITCODE -ne 0 -or "$result".Trim() -ne $case[1]) {
        throw "Unexpected installer version for $($case[0]): $result"
    }
}

$invalidCases = @('1.0.7', '2026.1.02.0', '2026.01.02.00', '2026.01.02.1000', '2026.02.29.0', '2026.00.01.0', '2001.12.31.0', '2256.01.01.0')
foreach ($version in $invalidCases) {
    $result = & dotnet msbuild $project -nologo -t:ValidateCalVer "-p:Version=$version"
    if ($LASTEXITCODE -eq 0) {
        throw "Invalid version $version was accepted."
    }
}

Write-Host 'Calendar version validation tests passed.'
