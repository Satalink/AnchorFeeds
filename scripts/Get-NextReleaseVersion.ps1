function Get-NextReleaseVersion {
    param(
        [datetime]$Date,
        [string[]]$ExistingVersions
    )

    $datePart = $Date.ToString('yyyy.MM.dd', [System.Globalization.CultureInfo]::InvariantCulture)
    $pattern = '^v?' + [regex]::Escape($datePart) + '\.(0|[1-9][0-9]*)$'
    $highest = -1
    foreach ($existing in $ExistingVersions) {
        if ($existing -match $pattern) {
            $iteration = 0
            if (-not [int]::TryParse($Matches[1], [ref]$iteration) -or $iteration -gt 999) {
                throw "No release iterations remain for $datePart."
            }
            $highest = [Math]::Max($highest, $iteration)
        }
    }

    if ($highest -ge 999) { throw "No release iterations remain for $datePart." }
    return "$datePart.$($highest + 1)"
}
