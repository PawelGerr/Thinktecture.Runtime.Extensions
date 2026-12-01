# set version suffix if it is tag and the tag name contains a suffix like "beta1"
function Set-VersionSuffixOnTag([string]$dir, [string]$branch)
{
    Write-Host "Set-VersionSuffixOnTag" $dir "on branch '$branch'"

    # Gets version prefix and suffix from tag name. Example: "refs/tags/1.3.3-beta1" => "1.3.3" + "beta1"
    $match = [regex]::Match($branch, "^(refs\/tags\/)(?<prefix>[^-]+)(-(?<suffix>\S+))?$")

    Write-Host "regex match:" $match

    if ($match.Success)
    {
        Write-Host "Set-VersionSuffixOnTag detected a tag"

        # The tag sets only the suffix. The version prefix comes from Directory.Build.props.
        # A tag with another version would build packages with a wrong version.
        $prefix = $match.Groups["prefix"].Value
        $propsFile = Join-Path $dir "../Directory.Build.props"
        $versionPrefix = @(([xml](Get-Content $propsFile)).Project.PropertyGroup.VersionPrefix) | Where-Object { $_ } | Select-Object -First 1

        if ($prefix -ne $versionPrefix)
        {
            throw "The tag '$branch' has the version '$prefix', but the VersionPrefix in Directory.Build.props is '$versionPrefix'."
        }

        $suffix = $match.Groups["suffix"].Value

        if (![string]::IsNullOrWhiteSpace($suffix))
        {
            Set-VersionSuffix $dir $suffix
        }

        return
    }

    Set-VersionSuffix $dir "ci"
}

# Add xml element "VersionSuffix" to *.csproj files in $dir.
function Set-VersionSuffix([string]$dir, [string]$suffix)
{
    Write-Host "Setting version suffix to '$suffix'"

    $projFiles = Get-ChildItem $dir -Recurse -Filter *.csproj

    $projFiles | Select "Name"

    foreach ($file in $projFiles)
    {
        $content = [xml](Get-Content $file.FullName)

        $versionSuffix = $content.CreateElement("VersionSuffix");
        $versionSuffix.set_InnerXML($suffix)
        [void] $content.Project.PropertyGroup.AppendChild($versionSuffix)
        $content.Save($file.FullName);
    }
}
