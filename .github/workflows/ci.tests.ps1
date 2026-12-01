# Tests of ci.ps1. Run them with: pwsh -NoProfile -File .github/workflows/ci.tests.ps1
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'ci.ps1')

$failures = 0

function New-TestRepository([string]$versionPrefix)
{
    $root = Join-Path ([System.IO.Path]::GetTempPath()) ([System.Guid]::NewGuid().ToString())
    New-Item -ItemType Directory -Path (Join-Path $root 'src/Lib') | Out-Null
    Set-Content (Join-Path $root 'Directory.Build.props') "<Project xmlns=`"http://schemas.microsoft.com/developer/msbuild/2003`"><PropertyGroup><VersionPrefix>$versionPrefix</VersionPrefix></PropertyGroup></Project>"
    Set-Content (Join-Path $root 'src/Lib/Lib.csproj') '<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><TargetFramework>net9.0</TargetFramework></PropertyGroup></Project>'
    return $root
}

function Get-VersionSuffix([string]$root)
{
    return ([xml](Get-Content (Join-Path $root 'src/Lib/Lib.csproj'))).Project.PropertyGroup.VersionSuffix
}

function Test-Case([string]$name, [scriptblock]$body)
{
    try
    {
        & $body
        Write-Host "PASS: $name"
    }
    catch
    {
        Write-Host "FAIL: $name. $_"
        $script:failures++
    }
}

Test-Case 'A tag with the VersionPrefix of Directory.Build.props sets the suffix of the tag' {
    $root = New-TestRepository '11.0.0'
    Set-VersionSuffixOnTag (Join-Path $root 'src') 'refs/tags/11.0.0-beta01'
    $suffix = Get-VersionSuffix $root
    if ($suffix -ne 'beta01') { throw "VersionSuffix is '$suffix'" }
}

Test-Case 'A tag without suffix with the VersionPrefix of Directory.Build.props sets no suffix' {
    $root = New-TestRepository '11.0.0'
    Set-VersionSuffixOnTag (Join-Path $root 'src') 'refs/tags/11.0.0'
    $suffix = Get-VersionSuffix $root
    if (-not [string]::IsNullOrEmpty($suffix)) { throw "VersionSuffix is '$suffix'" }
}

Test-Case 'A tag with another version than the VersionPrefix of Directory.Build.props fails' {
    $root = New-TestRepository '10.7.0'
    $failed = $false
    try { Set-VersionSuffixOnTag (Join-Path $root 'src') 'refs/tags/11.0.0-beta01' } catch { $failed = $true }
    if (-not $failed) { throw "no error for the tag 11.0.0-beta01 and the VersionPrefix 10.7.0" }
}

Test-Case 'A branch sets the suffix ci' {
    $root = New-TestRepository '11.0.0'
    Set-VersionSuffixOnTag (Join-Path $root 'src') 'refs/heads/master'
    $suffix = Get-VersionSuffix $root
    if ($suffix -ne 'ci') { throw "VersionSuffix is '$suffix'" }
}

if ($failures -gt 0)
{
    Write-Host "$failures test(s) failed"
    exit 1
}
