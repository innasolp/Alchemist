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
    [switch]$Force,
    [string]$PgHost = "localhost",
    [string]$PgPort = "5434",
    [string]$PgDatabase = "alchemy",
    [string]$PgUser = "pguser",
    [string]$PasswordFile,
    [string]$Password = "p@ssw0rd"
)

$ErrorActionPreference = "Stop"
$temporaryFiles = [System.Collections.Generic.HashSet[string]]::new()

if (-not $Force) {
    $answer = Read-Host "Удалить таблицы, sequence и функции из базы '${PgDatabase}', schema 'public' на '${PgHost}:${PgPort}'? [y/N]"
    if ($answer -notin @("y", "Y", "yes", "Yes")) {
        Write-Host "Отменено."
        exit 0
    }
}

if ([string]::IsNullOrWhiteSpace($PasswordFile)) {
    $PasswordFile = [Environment]::GetEnvironmentVariable("PGPASSFILE")
}

if (-not [string]::IsNullOrWhiteSpace($Password)) {
    $PgpassLine = "${PgHost}:${PgPort}:${PgDatabase}:${PgUser}:${Password}"
    $PasswordFile = [System.IO.Path]::GetTempFileName()
    $temporaryFiles.Add($PasswordFile) | Out-Null
    [System.IO.File]::WriteAllText($PasswordFile, $PgpassLine)
    Write-Host "  Сгенерирован временный .pgpass файл." -ForegroundColor Yellow
}

if ([string]::IsNullOrWhiteSpace($PasswordFile)) {
    Write-Error "Укажите PasswordFile или задайте переменную PGPASSFILE для внешнего .pgpass файла."
    exit 1
}

if (-not (Test-Path -LiteralPath $PasswordFile -PathType Leaf)) {
    Write-Error "Файл паролей PostgreSQL не найден: $PasswordFile"
    exit 1
}

Write-Host "[1/1] Очищаем PostgreSQL ($PgDatabase) ..." -ForegroundColor Cyan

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
$baseArgs = @("-X", "-h", $PgHost, "-p", $PgPort, "-U", $PgUser, "-d", $PgDatabase, "--no-password", "-v", "ON_ERROR_STOP=1")
$previousPgPassFile = [Environment]::GetEnvironmentVariable("PGPASSFILE")
$exitCode = 0

try {
    [Environment]::SetEnvironmentVariable("PGPASSFILE", $PasswordFile)

    Write-Host "  Удаляем таблицы, sequence и функции из schema public ..." -NoNewline
    $cleanupSql = @'
DO $$
DECLARE
    r record;
BEGIN
    FOR r IN (
        SELECT n.nspname AS schema_name, c.relname AS object_name
        FROM pg_class c
        JOIN pg_namespace n ON n.oid = c.relnamespace
        WHERE n.nspname = 'public' AND c.relkind IN ('r', 'p')
    )
    LOOP
        EXECUTE format('DROP TABLE IF EXISTS %I.%I CASCADE', r.schema_name, r.object_name);
    END LOOP;

    FOR r IN (
        SELECT n.nspname AS schema_name, c.relname AS object_name
        FROM pg_class c
        JOIN pg_namespace n ON n.oid = c.relnamespace
        WHERE n.nspname = 'public' AND c.relkind = 'S'
    )
    LOOP
        EXECUTE format('DROP SEQUENCE IF EXISTS %I.%I CASCADE', r.schema_name, r.object_name);
    END LOOP;

    FOR r IN (
        SELECT n.nspname AS schema_name, p.proname AS object_name, p.oid AS object_oid
        FROM pg_proc p
        JOIN pg_namespace n ON n.oid = p.pronamespace
        WHERE n.nspname = 'public' AND p.prokind = 'f'
    )
    LOOP
        EXECUTE format(
            'DROP FUNCTION IF EXISTS %I.%I(%s) CASCADE',
            r.schema_name,
            r.object_name,
            pg_get_function_identity_arguments(r.object_oid)
        );
    END LOOP;
END
$$;
'@
    $tempCleanup = [System.IO.Path]::GetTempFileName()
    $temporaryFiles.Add($tempCleanup) | Out-Null
    [System.IO.File]::WriteAllText($tempCleanup, $cleanupSql)
    $cleanupArgs = $baseArgs + @("-f", $tempCleanup)
    & $psqlCliPath @cleanupArgs | Out-Null
    if ($LASTEXITCODE -ne 0) { throw "psql query failed with exit code $LASTEXITCODE" }
    Write-Host " OK" -ForegroundColor Green

    Write-Host "  Проверяем оставшиеся таблицы ..." -NoNewline
    $tempCount = [System.IO.Path]::GetTempFileName()
    $temporaryFiles.Add($tempCount) | Out-Null
    $countArgs = $baseArgs + @("-tA", "-c", "SELECT COUNT(*) FROM pg_tables WHERE schemaname = 'public';", "-o", $tempCount)
    & $psqlCliPath @countArgs | Out-Null
    if ($LASTEXITCODE -ne 0) { throw "psql query failed with exit code $LASTEXITCODE" }
    $remaining = @([System.IO.File]::ReadAllLines($tempCount) | Where-Object { $_.Trim().Length -gt 0 }) | Select-Object -First 1 | ForEach-Object { $_.Trim() }
    Write-Host "  Осталось таблиц: $remaining" -ForegroundColor Cyan

    $remainingCount = 0
    if (-not [long]::TryParse($remaining, [ref]$remainingCount) -or $remainingCount -ne 0) {
        throw "Проверка очистки не прошла: недопустимое или ненулевое количество таблиц '$remaining'."
    }

    Write-Host "  База '$PgDatabase' очищена." -ForegroundColor Green
} catch {
    Write-Error "  Ошибка при очистке PostgreSQL: $_"
    $exitCode = 1
} finally {
    foreach ($temporaryFile in $temporaryFiles) {
        if (Test-Path -LiteralPath $temporaryFile) {
            try {
                Remove-Item -LiteralPath $temporaryFile -Force -ErrorAction Stop
            } catch {
                Write-Warning "Не удалось удалить временный файл '$temporaryFile': $_"
            }
        }
    }

    if ($null -eq $previousPgPassFile) {
        [Environment]::SetEnvironmentVariable("PGPASSFILE", $null)
    } else {
        [Environment]::SetEnvironmentVariable("PGPASSFILE", $previousPgPassFile)
    }
}

if ($exitCode -ne 0) {
    exit $exitCode
}

Write-Host ""
Write-Host "Готово! Все данные очищены." -ForegroundColor Green
