#!/bin/sh
# Runs before Nginx starts. Creates a self-signed certificate for localhost unless one is already in
# place; it is kept in a volume, so the browser is asked to accept it only once.
set -eu

certs=/etc/nginx/certs

if [ ! -s "$certs/tls.crt" ] || [ ! -s "$certs/tls.key" ]; then
    openssl req -x509 -newkey rsa:2048 -nodes -days 365 \
        -subj "/CN=localhost" \
        -addext "subjectAltName=DNS:localhost,IP:127.0.0.1" \
        -keyout "$certs/tls.key" -out "$certs/tls.crt" 2>/dev/null
    echo "generate-certificate.sh: created a self-signed certificate for localhost"
fi
