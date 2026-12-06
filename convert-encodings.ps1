
param(
    [string]$ProjectPath = (Get-Location).Path
)

$ErrorActionPreference = "Stop"

# UTF-8 без BOM, со строгой проверкой корректности
$Utf8Strict = New-Object System.Text.UTF8Encoding($false, $true)

# UTF-8 без BOM для записи
$Utf8NoBom = New-Object System.Text.UTF8Encoding($false)

# Windows-1251
$Encoding1251 = [System.Text.Encoding]::GetEncoding(1251)

# Расширения текстовых файлов проекта
$TextExtensions = @(
    ".cs",
    ".xaml",
    ".csproj",
    ".sln",
    ".slnx",
    ".props",
    ".targets",
    ".json",
    ".xml",
    ".config",
    ".resx",
    ".md",
    ".txt",
    ".ps1",
    ".psm1",
    ".psd1",
    ".yml",
    ".yaml",
    ".html",
    ".htm",
    ".css",
    ".js",
    ".ts",
    ".sql",
    ".gitignore",
    ".editorconfig"
)

# Имена текстовых файлов без расширения
$TextFileNames = @(
    ".gitignore",
    ".gitattributes",
    ".editorconfig",
    "Dockerfile",
    "LICENSE"
)

# Папки, которые нужно пропустить
$ExcludedDirectories = @(
    ".git",
    ".vs",
    "bin",
    "obj"
)

if (-not (Test-Path -LiteralPath $ProjectPath -PathType Container)) {
    Write-Error "Project directory does not exist: $ProjectPath"
    exit 1
}

$ProjectPath = (Resolve-Path -LiteralPath $ProjectPath).Path

$Files = Get-ChildItem -LiteralPath $ProjectPath -Recurse -File |
    Where-Object {
        $file = $_

        $relativePath = $file.FullName.Substring(
            $ProjectPath.Length
        ).TrimStart('\', '/')

        $parts = $relativePath -split '[\\/]'

        $excluded = $false

        foreach ($part in $parts) {
            if ($ExcludedDirectories -contains $part) {
                $excluded = $true
                break
            }
        }

        if ($excluded) {
            return $false
        }

        return (
            $TextExtensions -contains $file.Extension.ToLowerInvariant() -or
            $TextFileNames -contains $file.Name
        )
    }

$Converted = 0
$AlreadyUtf8 = 0
$Failed = 0

Write-Host ""
Write-Host "Project: $ProjectPath" -ForegroundColor Cyan
Write-Host "Files found: $($Files.Count)"
Write-Host ""

foreach ($File in $Files) {
    try {
        $Bytes = [System.IO.File]::ReadAllBytes($File.FullName)

        # UTF-8 BOM
        $HasUtf8Bom = (
            $Bytes.Length -ge 3 -and
            $Bytes[0] -eq 0xEF -and
            $Bytes[1] -eq 0xBB -and
            $Bytes[2] -eq 0xBF
        )

        if ($HasUtf8Bom) {
            $Content = [System.Text.Encoding]::UTF8.GetString(
                $Bytes, 3, $Bytes.Length - 3
            )
        }
        else {
            try {
                # Сначала пробуем строгий UTF-8
                $Content = $Utf8Strict.GetString($Bytes)
            }
            catch {
                # Если UTF-8 некорректен, считаем файл Windows-1251
                $Content = $Encoding1251.GetString($Bytes)
            }
        }

        # Перезаписываем только если файл не соответствует
        # UTF-8 без BOM
        $NeedsConversion = $HasUtf8Bom

        if (-not $NeedsConversion) {
            try {
                $OriginalContent = $Utf8Strict.GetString($Bytes)
                $NeedsConversion = $false
            }
            catch {
                $NeedsConversion = $true
            }
        }

        if ($NeedsConversion) {
            [System.IO.File]::WriteAllText(
                $File.FullName,
                $Content,
                $Utf8NoBom
            )

            Write-Host "[CONVERTED] $($File.FullName)" -ForegroundColor Yellow
            $Converted++
        }
        else {
            $AlreadyUtf8++
        }
    }
    catch {
        Write-Host "[ERROR] $($File.FullName): $_" -ForegroundColor Red
        $Failed++
    }
}

Write-Host ""
Write-Host "========== RESULT ==========" -ForegroundColor Cyan
Write-Host "Converted:     $Converted" -ForegroundColor Yellow
Write-Host "Already UTF-8: $AlreadyUtf8" -ForegroundColor Green
Write-Host "Errors:        $Failed" -ForegroundColor Red
Write-Host ""
