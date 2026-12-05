#!/usr/bin/env bash
#
# Sets up and starts the whole application with Docker Compose:
#
#   1. creates .env from .env.example if there is none;
#   2. generates the JWT signing key, if it is not set yet;
#   3. builds and starts the containers, and waits until they are healthy.
#
# Safe to run again: values already in .env are never replaced, and the data stays in its volume.
# The signing key is written to .env only; it is never printed.

set -euo pipefail

# Anything this script creates is readable by its owner alone.
umask 077

cd "$(dirname "$0")"

ENV_FILE=.env
EXAMPLE_FILE=.env.example
DEFAULT_DATABASE_PASSWORD=labnote

info() { printf '%s\n' "$*"; }

fail() {
    printf 'init.sh: %s\n' "$*" >&2
    exit 1
}

# Prints the value KEY has in FILE (its last KEY= line), without quotes or a Windows line ending.
value_of() {
    local key=$1 file=$2 line value=""

    while IFS= read -r line || [ -n "$line" ]; do
        if [[ $line == "$key="* ]]; then
            value=${line#*=}
        fi
    done < "$file"

    value=${value%$'\r'}
    value=${value#\"}; value=${value%\"}
    value=${value#\'}; value=${value%\'}

    printf '%s' "$value"
}

# True when KEY is missing from .env or has no value.
is_unset() {
    [ ! -f "$ENV_FILE" ] || [ -z "$(value_of "$1" "$ENV_FILE")" ]
}

# Sets KEY=VALUE in .env, replacing its line or adding one. Written with shell built-ins only, so the
# value never appears in another process's arguments.
set_value() {
    local key=$1 value=$2 line found=false temporary

    temporary=$(mktemp "$ENV_FILE.XXXXXX")

    while IFS= read -r line || [ -n "$line" ]; do
        if [[ $line == "$key="* ]]; then
            if [ "$found" = false ]; then
                printf '%s=%s\n' "$key" "$value"
                found=true
            fi
        else
            printf '%s\n' "${line%$'\r'}"
        fi
    done < "$ENV_FILE" > "$temporary"

    if [ "$found" = false ]; then
        printf '%s=%s\n' "$key" "$value" >> "$temporary"
    fi

    mv "$temporary" "$ENV_FILE"
}

# Prints BYTES random bytes as hexadecimal.
random_hex() {
    local bytes=$1 value

    if command -v openssl > /dev/null 2>&1; then
        value=$(openssl rand -hex "$bytes")
    else
        value=$(od -An -N "$bytes" -tx1 /dev/urandom | tr -d ' \n')
    fi

    # Twice as many characters as bytes, or the generator did not do its job.
    [ "${#value}" -eq $((bytes * 2)) ] || fail "Could not generate a random value."

    printf '%s' "$value"
}

# --- What the script needs -------------------------------------------------------------------------

command -v docker > /dev/null 2>&1 \
    || fail "Docker is not installed. Install Docker Desktop or Docker Engine, then run this script again."

docker compose version > /dev/null 2>&1 \
    || fail "Docker Compose v2 is not available (the 'docker compose' command). Update Docker, then run this script again."

docker info > /dev/null 2>&1 \
    || fail "Docker is installed but not running. Start it, then run this script again."

for required in mktemp mv cp; do
    command -v "$required" > /dev/null 2>&1 || fail "The '$required' command is required but was not found."
done

if ! command -v openssl > /dev/null 2>&1; then
    { command -v od > /dev/null 2>&1 && command -v tr > /dev/null 2>&1 && [ -r /dev/urandom ]; } \
        || fail "Neither 'openssl' nor 'od' with /dev/urandom is available to generate the signing key."
fi

[ -f compose.yaml ] || fail "compose.yaml was not found next to this script."
[ -f "$EXAMPLE_FILE" ] || fail "$EXAMPLE_FILE was not found next to this script."

# --- .env ------------------------------------------------------------------------------------------

if [ ! -f "$ENV_FILE" ]; then
    cp "$EXAMPLE_FILE" "$ENV_FILE"
    info "Created $ENV_FILE from $EXAMPLE_FILE."
fi

# The database password has a plain default; it is only added here if .env has lost it.
if is_unset POSTGRES_PASSWORD; then
    set_value POSTGRES_PASSWORD "$DEFAULT_DATABASE_PASSWORD"
    info "Set POSTGRES_PASSWORD to its default in $ENV_FILE."
fi

if is_unset JWT_SIGNING_KEY; then
    set_value JWT_SIGNING_KEY "$(random_hex 32)"
    info "Generated JWT_SIGNING_KEY in $ENV_FILE."
fi

# Demo data is on unless .env already says otherwise.
if is_unset DEMO_DATA_ENABLED; then
    set_value DEMO_DATA_ENABLED true
    info "Enabled demo data in $ENV_FILE."
fi

# --- Start -----------------------------------------------------------------------------------------

info "Building and starting Labnote. The first run takes a few minutes."

docker compose up --build --detach --wait \
    || fail "The application did not start. See what happened with 'docker compose logs'."

https_port=$(value_of HTTPS_PORT "$ENV_FILE")
db_ui_port=$(value_of DB_UI_PORT "$ENV_FILE")

# The default password is public, so it can be shown; one the user chose is not.
database_password=$(value_of POSTGRES_PASSWORD "$ENV_FILE")
if [ "$database_password" != "$DEFAULT_DATABASE_PASSWORD" ]; then
    database_password="see $ENV_FILE"
fi
application="https://localhost:${https_port:-8443}"

# Colours only when the output is a terminal that wants them.
if [ -t 1 ] && [ -z "${NO_COLOR:-}" ]; then
    green=$'\033[32m' dim=$'\033[2m' plain=$'\033[0m'
else
    green="" dim="" plain=""
fi

rule() { info "${dim}------------------------------------------------------------${plain}"; }
heading() { info "${dim}$1${plain}"; }

info ""
info "${green}✓ Labnote is ready!${plain}"
rule
heading "AVAILABLE SERVICES"
info "  Application:    $application"
info "  Auth Swagger:   $application/swagger/auth/"
info "  Tasks Swagger:  $application/swagger/tasks/"
# The link opens the sign-in form with PostgreSQL, the server and the database already filled in.
info "  Database UI:    http://127.0.0.1:${db_ui_port:-8081}/?pgsql=db&username=labnote&db=labnote"
rule
heading "DATABASE CONNECTION"
info "  System:    PostgreSQL"
info "  Server:    db"
info "  Username:  labnote"
info "  Database:  labnote"
info "  Password:  $database_password"
rule
# The demo users the Auth API creates (DemoUserSeeder) when demo data is on. Their passwords are public.
if [ "$(value_of DEMO_DATA_ENABLED "$ENV_FILE")" = true ]; then
    heading "DEMO USERS"
    info "  admin.demo@example.com   Admin123!   15 tasks"
    info "  user.demo@example.com    User123!     5 tasks"
    rule
fi
info "${dim}View logs: docker compose logs -f${plain}"
info "${dim}Stop application: docker compose down${plain}"
