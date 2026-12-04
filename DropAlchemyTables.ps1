<#
.SYNOPSIS
    Удаляет все таблицы, sequence и функции из базы alchemy.
.DESCRIPTION
    1. Получает список всех таблиц в schema public
    2. Удаляет все таблицы (CASCADE)
    3. Удаляет все sequence (CASCADE)
    4. Удаляет все функции (CASCADE)
.NOTES
    Требуются PostgreSQL client tools (psql.exe).
#>

param(
    [switch]$Confirm = $false
)

$ErrorActionPreference = "Stop"

if ($Confirm) {
    $answer = Read-Host "Удалить все данные из alchemy? [y/N]"
    if ($answer -notin @("y", "Y", "yes", "Yes")) {
        Write-Host "Отменено."
        exit 0
    }
}

# ── PostgreSQL ─────────────────────────────────────────────────────────────
$pgServer   = "localhost"
$pgPort     = "5434"
$pgDatabase = "alchemy"
$pgUser     = "pguser"
$pgPassword = "p@ssw0rd"

Write-Host "[1/1] Очищаем PostgreSQL ($pgDatabase) ..." -ForegroundColor Cyan

$psqlCliPath = Get-Command psql -ErrorAction SilentlyContinue | Select-Object -ExpandProperty Source

if (-not $psqlCliPath) {
    # Автоопределение psql из установки PostgreSQL
    $psqlCandidates = @(
        "C:\Program Files\PostgreSQL\*\bin\psql.exe",
        "C:\Program Files (x86)\PostgreSQL\*\bin\psql.exe"
    )
    foreach ($pattern in $psqlCandidates) {
        $found = Get-ChildItem -Path (Split-Path $pattern -Parent) -Filter "psql.exe" -Recurse -ErrorAction SilentlyContinue | Select-Object -First 1 -ExpandProperty FullName
        if ($found) { $psqlCliPath = $found; break }
    }
}

if (-not $psqlCliPath) {
    Write-Warning "psql не найден в PATH и не определён автоматически."
    Write-Host "  Подсказка: добавьте C:\Program Files\PostgreSQL\17\bin в PATH" -ForegroundColor Yellow
    exit 1
}

# Базовые аргументы подключения
$baseArgs = @("-h", $pgServer, "-p", $pgPort, "-U", $pgUser, "-d", $pgDatabase, "--no-password")
$previousPgPassword = [Environment]::GetEnvironmentVariable("PGPASSWORD")

try {
    $env:PGPASSWORD = $pgPassword

    # 1. Получаем все таблицы в public schema
    Write-Host "  Получаем список таблиц ..." -NoNewline
    $tempTables = [System.IO.Path]::GetTempFileName()
    $args1 = $baseArgs + @("-tA", "-c", "SELECT tablename FROM pg_tables WHERE schemaname = 'public' ORDER BY tablename;", "-o", $tempTables)
    & $psqlCliPath @args1 | Out-Null
    if ($LASTEXITCODE -ne 0) { throw "psql query failed with exit code $LASTEXITCODE" }
    $tables = @([System.IO.File]::ReadAllLines($tempTables) | Where-Object { $_.Trim().Length -gt 0 })
    Remove-Item $tempTables -Force
    Write-Host " найдено $($tables.Count)" -ForegroundColor Green

    if ($tables.Count -gt 0) {
        # 2. Удаляем все таблицы
        Write-Host "  Удаляем $($tables.Count) таблиц(у/ы) ..." -NoNewline
        $dropStatements = @()
        foreach ($table in $tables) {
            $dropStatements += "DROP TABLE IF EXISTS ""$table"" CASCADE;"
        }
        $dropTables = $dropStatements -join "`n"
        $tempDrop = [System.IO.Path]::GetTempFileName()
        [System.IO.File]::WriteAllText($tempDrop, $dropTables)
        $args2 = $baseArgs + @("-f", $tempDrop)
        & $psqlCliPath @args2 | Out-Null
        if ($LASTEXITCODE -ne 0) { throw "psql query failed with exit code $LASTEXITCODE" }
        Remove-Item $tempDrop -Force
        Write-Host " OK" -ForegroundColor Green
    } else {
        Write-Host "  Таблиц не найдено." -ForegroundColor Yellow
    }

    # 3. Удаляем все sequence
    Write-Host "  Удаляем sequence ..." -NoNewline
    $tempSeq = [System.IO.Path]::GetTempFileName()
    $args3 = $baseArgs + @("-tA", "-c", "SELECT sequencename FROM pg_sequences WHERE schemaname = 'public';", "-o", $tempSeq)
    & $psqlCliPath @args3 | Out-Null
    if ($LASTEXITCODE -ne 0) { throw "psql query failed with exit code $LASTEXITCODE" }
    $seqResult = @([System.IO.File]::ReadAllLines($tempSeq) | Where-Object { $_.Trim().Length -gt 0 })
    Remove-Item $tempSeq -Force
    if ($seqResult.Count -gt 0) {
        $dropStatements = @()
        foreach ($seq in $seqResult) {
            $dropStatements += "DROP SEQUENCE IF EXISTS ""$seq"" CASCADE;"
        }
        $dropSeq = $dropStatements -join "`n"
        $tempDropSeq = [System.IO.Path]::GetTempFileName()
        [System.IO.File]::WriteAllText($tempDropSeq, $dropSeq)
        $args3b = $baseArgs + @("-f", $tempDropSeq)
        & $psqlCliPath @args3b | Out-Null
        if ($LASTEXITCODE -ne 0) { throw "psql query failed with exit code $LASTEXITCODE" }
        Remove-Item $tempDropSeq -Force
    }
    Write-Host " OK" -ForegroundColor Green

    # 4. Удаляем все функции
    Write-Host "  Удаляем функции ..." -NoNewline
    $dropFunctions = @'
DO $$
DECLARE
    r RECORD;
BEGIN
    FOR r IN (SELECT routine_schema, routine_name FROM information_schema.routines WHERE routine_schema = 'public')
    LOOP
        EXECUTE 'DROP FUNCTION IF EXISTS "' || r.routine_schema || '"."' || r.routine_name || '"() CASCADE';
    END LOOP;
END
$$;
'@
    $tempFunc = [System.IO.Path]::GetTempFileName()
    [System.IO.File]::WriteAllText($tempFunc, $dropFunctions)
    $args4 = $baseArgs + @("-f", $tempFunc)
    & $psqlCliPath @args4 | Out-Null
    if ($LASTEXITCODE -ne 0) { throw "psql query failed with exit code $LASTEXITCODE" }
    Remove-Item $tempFunc -Force
    Write-Host " OK" -ForegroundColor Green

    # 5. Проверяем что пусто
    $tempCount = [System.IO.Path]::GetTempFileName()
    $args5 = $baseArgs + @("-tA", "-c", "SELECT COUNT(*) FROM pg_tables WHERE schemaname = 'public';", "-o", $tempCount)
    & $psqlCliPath @args5 | Out-Null
    if ($LASTEXITCODE -ne 0) { throw "psql query failed with exit code $LASTEXITCODE" }
    $remaining = @([System.IO.File]::ReadAllLines($tempCount) | Where-Object { $_.Trim().Length -gt 0 }) | Select-Object -First 1 | ForEach-Object { $_.Trim() }
    Remove-Item $tempCount -Force
    Write-Host "  Осталось таблиц: $remaining" -ForegroundColor Cyan

    Write-Host "  База '$pgDatabase' очищена." -ForegroundColor Green
} catch {
    Write-Error "  Ошибка при очистке PostgreSQL: $_"
    exit 1
} finally {
    if ($null -eq $previousPgPassword) {
        [Environment]::SetEnvironmentVariable("PGPASSWORD", $null)
    } else {
        [Environment]::SetEnvironmentVariable("PGPASSWORD", $previousPgPassword)
    }
}

Write-Host ""
Write-Host "Готово! Все данные очищены." -ForegroundColor Green
