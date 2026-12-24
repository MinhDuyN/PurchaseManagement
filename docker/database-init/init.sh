
#!/usr/bin/env bash
set -Eeuo pipefail

SQLCMD="/opt/mssql-tools18/bin/sqlcmd"
DB_SERVER="${DB_SERVER:-sqlserver}"
DB_NAME="PurchaseManagement"
SA_PASSWORD="${MSSQL_SA_PASSWORD:?MSSQL_SA_PASSWORD is required}"
INIT_SQL="/init/PurchaseManagement_Docker_Init.sql"
UPGRADE_SQL="/init/upgrade/1.1.0.sql"

# Idempotent: brings a volume created by an older version up to date.
run_upgrade() {
    echo "Applying database upgrade (no-op when already up to date)..."
    "$SQLCMD" -S "$DB_SERVER" -U sa -P "$SA_PASSWORD" -C -b -f 65001 -i "$UPGRADE_SQL"
}

echo "=== PurchaseManagement Database Init ==="

# 1. Wait for SQL Server
echo "Waiting for SQL Server..."

MAX_ATTEMPTS=120
ATTEMPT=0

until "$SQLCMD" \
    -S "$DB_SERVER" \
    -U sa \
    -P "$SA_PASSWORD" \
    -C \
    -l 5 \
    -Q "SELECT 1" >/dev/null 2>&1
do
    ATTEMPT=$((ATTEMPT + 1))

    if [ "$ATTEMPT" -ge "$MAX_ATTEMPTS" ]; then
        echo "ERROR: SQL Server did not become ready."
        exit 1
    fi

    sleep 2
done

echo "SQL Server is ready."

# 2. Check whether database exists
DB_EXISTS=$("$SQLCMD" \
    -S "$DB_SERVER" \
    -U sa \
    -P "$SA_PASSWORD" \
    -C \
    -h -1 \
    -W \
    -Q "SET NOCOUNT ON; SELECT CASE WHEN DB_ID(N'$DB_NAME') IS NULL THEN 0 ELSE 1 END;" \
    | tr -d '[:space:]')

# 3. Database does not exist: initialize it
if [ "$DB_EXISTS" = "0" ]; then
    echo "Database does not exist. Starting initialization..."

    "$SQLCMD" \
        -S "$DB_SERVER" \
        -U sa \
        -P "$SA_PASSWORD" \
        -C \
        -b \
        -f 65001 \
        -i "$INIT_SQL"

    echo "SQL initialization script finished."

# 4. Database exists: check completion marker
elif [ "$DB_EXISTS" = "1" ]; then
echo "Database already exists. Checking initialization marker..."

MARKER=""
MARKER_CHECK_OK=false

# SQL Server may accept connections before the user database
# is fully ready after container startup. Retry safely.
for ((attempt = 1; attempt <= MAX_ATTEMPTS; attempt++)); do

    if MARKER=$("$SQLCMD" \
        -S "$DB_SERVER" \
        -U sa \
        -P "$SA_PASSWORD" \
        -C \
        -h -1 \
        -W \
        -d "$DB_NAME" \
        -Q "SET NOCOUNT ON;
            IF OBJECT_ID(N'dbo.DockerInitHistory', N'U') IS NULL
                SELECT 0;
            ELSE IF EXISTS (
                SELECT 1
                FROM dbo.DockerInitHistory
                WHERE InitializationKey = N'InitialSchemaSeed'
            )
                SELECT 1;
            ELSE
                SELECT 0;" \
        2>/dev/null | tr -d '[:space:]'); then

        MARKER_CHECK_OK=true
        break
    fi

    if (( attempt % 10 == 0 )); then
        echo "Database is not ready yet. Retry $attempt/$MAX_ATTEMPTS..."
    fi

    sleep 2
done

if [ "$MARKER_CHECK_OK" != "true" ]; then
    echo "ERROR: Could not connect to database or read initialization marker."
    echo "No database changes were made."
    exit 1
fi

if [ "$MARKER" = "1" ]; then
    echo "Initialization already completed. Skipping seed."
    run_upgrade
    exit 0
else
    echo "ERROR: Database exists but initialization marker is missing."
    echo "Manual recovery is required. No database will be deleted."
    exit 1
fi
else
    echo "ERROR: Could not determine database state."
    exit 1
fi

# 5. Verify completion marker after initialization
MARKER=$("$SQLCMD" \
    -S "$DB_SERVER" \
    -U sa \
    -P "$SA_PASSWORD" \
    -C \
    -h -1 \
    -W \
    -d "$DB_NAME" \
    -Q "SET NOCOUNT ON;
        IF OBJECT_ID(N'dbo.DockerInitHistory', N'U') IS NULL
            SELECT 0;
        ELSE IF EXISTS (
            SELECT 1
            FROM dbo.DockerInitHistory
            WHERE InitializationKey = N'InitialSchemaSeed'
        )
            SELECT 1;
        ELSE
            SELECT 0;" \
    | tr -d '[:space:]')

if [ "$MARKER" != "1" ]; then
    echo "ERROR: Initialization marker verification failed."
    exit 1
fi

echo "=== DATABASE INITIALIZATION SUCCESSFUL ==="
