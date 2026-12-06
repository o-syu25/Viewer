# Viewer - generate the function / variable lists (Markdown) from the /// comments.
#
# Usage (from the repository root):
#   powershell -ExecutionPolicy Bypass -File tools\generate-api-docs.ps1
#   powershell -ExecutionPolicy Bypass -File tools\generate-api-docs.ps1 -SkipBuild
#
# What it does:
#   1. Builds the project (unless -SkipBuild). The build writes Viewer.xml
#      (GenerateDocumentationFile in Viewer.csproj). Private members are included.
#   2. Reads Viewer.xml and writes Markdown to docs\api:
#        docs\api\README.md          index (namespace -> type)
#        docs\api\<Type full name>.md  one page per type (variables / functions)
# Output: docs\api (ignored by git; regenerate when needed).
#
# Limits: the XML documentation file has no access modifiers, no field / property
# types and no static flag, so the lists show names, parameter types and comments.
# Constants and fields are both listed as fields.
#
# NOTE: This file is intentionally ASCII-only. Windows PowerShell 5.1 reads
# BOM-less files as ANSI, so the Japanese labels are written as \u escapes.

param(
    [switch]$SkipBuild
)

$ErrorActionPreference = 'Stop'

$repoRoot = Split-Path -Parent $PSScriptRoot
$project  = Join-Path $repoRoot 'Viewer\Viewer.csproj'
$binDir   = Join-Path $repoRoot 'Viewer\bin'
$outDir   = Join-Path $repoRoot 'docs\api'

# --- Japanese labels (\u escapes, see the NOTE above) ---
function U([string]$text) { [regex]::Unescape($text) }
$L = @{
    Title       = U 'API \u4e00\u89a7'                                  # API list
    Functions   = U '\u95a2\u6570\u4e00\u89a7'                          # function list
    Variables   = U '\u5909\u6570\u4e00\u89a7'                          # variable list
    Kind        = U '\u7a2e\u985e'                                      # kind
    Name        = U '\u540d\u524d'                                      # name
    Description = U '\u8aac\u660e'                                      # description
    Parameters  = U '\u5f15\u6570'                                      # parameters
    Returns     = U '\u623b\u308a\u5024'                                # returns
    Field       = U '\u30d5\u30a3\u30fc\u30eb\u30c9\u30fb\u5b9a\u6570'  # field / constant
    Property    = U '\u30d7\u30ed\u30d1\u30c6\u30a3'                    # property
    Event       = U '\u30a4\u30d9\u30f3\u30c8'                          # event
    Constructor = U '\u30b3\u30f3\u30b9\u30c8\u30e9\u30af\u30bf\u30fc'  # constructor
    Method      = U '\u30e1\u30bd\u30c3\u30c9'                          # method
    Namespace   = U '\u540d\u524d\u7a7a\u9593'                          # namespace
    Type        = U '\u578b'                                            # type
}

# --- 1. Build (writes Viewer.xml) ---
if (-not $SkipBuild) {
    Write-Host 'Building the project...'
    dotnet build $project -c Debug /p:Platform=x64 -nologo
    if ($LASTEXITCODE -ne 0) {
        throw "dotnet build failed (exit code: $LASTEXITCODE)."
    }
}

$xmlFile = Get-ChildItem $binDir -Recurse -Filter 'Viewer.xml' -ErrorAction SilentlyContinue |
    Sort-Object LastWriteTime -Descending |
    Select-Object -First 1
if (-not $xmlFile) {
    throw "Viewer.xml was not found under $binDir. Build the project first (or run without -SkipBuild)."
}
Write-Host "Reading $($xmlFile.FullName)"

[xml]$doc = [IO.File]::ReadAllText($xmlFile.FullName, [Text.Encoding]::UTF8)

# --- Helpers ---

# Short name of a documentation ID part: "Viewer.Models.ImageFileEntry" -> "ImageFileEntry"
function Get-ShortName([string]$fullName) {
    $index = $fullName.LastIndexOf('.')
    if ($index -lt 0) { return $fullName }
    return $fullName.Substring($index + 1)
}

# Removes namespaces from parameter types:
# "System.Collections.Generic.List{Viewer.Models.ImageFileEntry}" -> "List<ImageFileEntry>"
function Get-ShortTypeList([string]$parameters) {
    $text = $parameters -replace '([A-Za-z_][A-Za-z0-9_]*\.)+', ''
    $text = $text.Replace('{', '<').Replace('}', '>').Replace(',', ', ')
    return $text
}

# Converts a comment node to one line of Markdown text (keeps <see cref> / <paramref> names)
function Get-Text($node) {
    if ($null -eq $node) { return '' }
    $builder = New-Object Text.StringBuilder
    foreach ($child in $node.ChildNodes) {
        if ($child.NodeType -eq [Xml.XmlNodeType]::Text) {
            [void]$builder.Append($child.Value)
        }
        elseif ($child.LocalName -eq 'see' -or $child.LocalName -eq 'seealso') {
            $cref = $child.GetAttribute('cref')
            $word = $child.GetAttribute('langword')
            if ($cref) {
                [void]$builder.Append('`' + (Get-ShortName (($cref -replace '^[A-Z]:', '') -replace '\(.*$', '')) + '`')
            }
            elseif ($word) {
                [void]$builder.Append('`' + $word + '`')
            }
        }
        elseif ($child.LocalName -eq 'paramref' -or $child.LocalName -eq 'typeparamref') {
            [void]$builder.Append('`' + $child.GetAttribute('name') + '`')
        }
        elseif ($child.LocalName -eq 'c') {
            [void]$builder.Append('`' + $child.InnerText + '`')
        }
        else {
            [void]$builder.Append((Get-Text $child))
        }
    }

    # Comment lines become one line. Escape "|" so that Markdown tables do not break.
    $text = ($builder.ToString() -replace '\s+', ' ').Trim()
    return $text.Replace('|', '\|')
}

# --- 2. Collect types and members ---
$members = @($doc.SelectNodes('/doc/members/member'))

# Generated code (XAML compiler, CommunityToolkit, Windows App SDK) is not part of our code.
# Only members of the Viewer namespace are listed. Viewer.Program is the generated entry point.
function Test-Generated([string]$name) {
    $body = $name.Substring(2)
    if (-not $body.StartsWith('Viewer.')) { return $true }
    if ($body -eq 'Viewer.Program' -or $body.StartsWith('Viewer.Program.')) { return $true }
    return $name -match 'XamlTypeInfo|XamlMetaDataProvider'
}

$types = [ordered]@{}
foreach ($member in $members) {
    $id = $member.GetAttribute('name')
    if ($id.StartsWith('T:') -and -not (Test-Generated $id)) {
        $fullName = $id.Substring(2)
        $types[$fullName] = [pscustomobject]@{
            FullName  = $fullName
            Summary   = Get-Text $member.SelectSingleNode('summary')
            Variables = New-Object Collections.ArrayList
            Functions = New-Object Collections.ArrayList
        }
    }
}

foreach ($member in $members) {
    $id = $member.GetAttribute('name')
    if ($id.StartsWith('T:') -or (Test-Generated $id)) { continue }

    $kind = $id.Substring(0, 1)
    $body = $id.Substring(2)
    $parameterText = ''
    $parenIndex = $body.IndexOf('(')
    if ($parenIndex -ge 0) {
        $parameterText = $body.Substring($parenIndex + 1).TrimEnd(')')
        $body = $body.Substring(0, $parenIndex)
    }

    $dotIndex = $body.LastIndexOf('.')
    if ($dotIndex -lt 0) { continue }
    $typeName = $body.Substring(0, $dotIndex)
    $memberName = $body.Substring($dotIndex + 1)

    # Members of types without their own comment (generated code) get a page as well
    if (-not $types.Contains($typeName)) {
        $types[$typeName] = [pscustomobject]@{
            FullName  = $typeName
            Summary   = ''
            Variables = New-Object Collections.ArrayList
            Functions = New-Object Collections.ArrayList
        }
    }
    $type = $types[$typeName]

    if ($kind -eq 'M') {
        $isConstructor = $memberName -eq '#ctor'
        $displayName = if ($isConstructor) { Get-ShortName $typeName } else { $memberName }
        $displayName = $displayName -replace '``\d+', ''
        $parameterList = @()
        foreach ($param in $member.SelectNodes('param')) {
            $parameterList += ('`' + $param.GetAttribute('name') + '`: ' + (Get-Text $param))
        }
        [void]$type.Functions.Add([pscustomobject]@{
            Kind       = if ($isConstructor) { $L.Constructor } else { $L.Method }
            Signature  = '`' + $displayName + '(' + (Get-ShortTypeList $parameterText) + ')`'
            Summary    = Get-Text $member.SelectSingleNode('summary')
            Parameters = $parameterList -join '<br>'
            Returns    = Get-Text $member.SelectSingleNode('returns')
        })
    }
    else {
        $kindLabel = switch ($kind) {
            'F' { $L.Field }
            'P' { $L.Property }
            'E' { $L.Event }
            default { $kind }
        }
        [void]$type.Variables.Add([pscustomobject]@{
            Kind    = $kindLabel
            Name    = '`' + $memberName + '`'
            Summary = Get-Text $member.SelectSingleNode('summary')
        })
    }
}

# Namespace of a type (nested types belong to the namespace of their outer type)
function Get-Namespace([string]$fullName) {
    $current = $fullName
    while ($true) {
        $index = $current.LastIndexOf('.')
        if ($index -lt 0) { return '' }
        $parent = $current.Substring(0, $index)
        if (-not $types.Contains($parent)) { return $parent }
        $current = $parent
    }
}

# --- 3. Write Markdown ---
New-Item -ItemType Directory -Force $outDir | Out-Null

# Remove only the pages this script generated before (keeps other files, if any)
Get-ChildItem $outDir -Filter '*.md' | Remove-Item

$utf8 = New-Object Text.UTF8Encoding($false)
$note = '<!-- Generated by tools/generate-api-docs.ps1 from the /// comments. Do not edit by hand. -->'

$sortedTypes = $types.Values | Sort-Object FullName
foreach ($type in $sortedTypes) {
    $lines = New-Object Collections.Generic.List[string]
    $lines.Add($note)
    $lines.Add('')
    $lines.Add('# ' + $type.FullName)
    $lines.Add('')
    if ($type.Summary) {
        $lines.Add($type.Summary)
        $lines.Add('')
    }
    $lines.Add('[' + $L.Title + '](README.md)')
    $lines.Add('')

    $lines.Add('## ' + $L.Variables)
    $lines.Add('')
    if ($type.Variables.Count -eq 0) {
        $lines.Add('-')
    }
    else {
        $lines.Add('| ' + $L.Kind + ' | ' + $L.Name + ' | ' + $L.Description + ' |')
        $lines.Add('| --- | --- | --- |')
        foreach ($variable in $type.Variables) {
            $lines.Add('| ' + $variable.Kind + ' | ' + $variable.Name + ' | ' + $variable.Summary + ' |')
        }
    }
    $lines.Add('')

    $lines.Add('## ' + $L.Functions)
    $lines.Add('')
    if ($type.Functions.Count -eq 0) {
        $lines.Add('-')
    }
    else {
        $header = '| ' + $L.Kind + ' | ' + $L.Name + ' | ' + $L.Description + ' | ' + $L.Parameters + ' | ' + $L.Returns + ' |'
        $lines.Add($header)
        $lines.Add('| --- | --- | --- | --- | --- |')
        foreach ($function in $type.Functions) {
            $row = '| ' + $function.Kind + ' | ' + $function.Signature + ' | ' + $function.Summary +
                ' | ' + $function.Parameters + ' | ' + $function.Returns + ' |'
            $lines.Add($row)
        }
    }
    $lines.Add('')

    [IO.File]::WriteAllText((Join-Path $outDir ($type.FullName + '.md')), ($lines -join "`r`n"), $utf8)
}

# Index: namespace -> types
$index = New-Object Collections.Generic.List[string]
$index.Add($note)
$index.Add('')
$index.Add('# ' + $L.Title)
$index.Add('')
$groups = $sortedTypes | Group-Object { Get-Namespace $_.FullName } | Sort-Object Name
foreach ($group in $groups) {
    $index.Add('## ' + $group.Name)
    $index.Add('')
    $index.Add('| ' + $L.Type + ' | ' + $L.Description + ' | ' + $L.Variables + ' | ' + $L.Functions + ' |')
    $index.Add('| --- | --- | --- | --- |')
    foreach ($type in $group.Group) {
        $shortName = $type.FullName.Substring($group.Name.Length).TrimStart('.')
        $link = '[' + $shortName + '](' + $type.FullName + '.md)'
        $index.Add('| ' + $link + ' | ' + $type.Summary + ' | ' + $type.Variables.Count + ' | ' + $type.Functions.Count + ' |')
    }
    $index.Add('')
}
[IO.File]::WriteAllText((Join-Path $outDir 'README.md'), ($index -join "`r`n"), $utf8)

Write-Host ''
Write-Host "Done: $($types.Count) types were written to $outDir"
Write-Host "Open $outDir\README.md to see the list."
