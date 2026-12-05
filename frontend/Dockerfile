FROM node:24-alpine AS build
WORKDIR /app

# The lock file first, so packages are installed again only when a dependency changes.
COPY package.json package-lock.json ./
RUN npm ci

COPY . .
RUN npm run build

FROM nginx:stable-alpine
# openssl creates the self-signed certificate the first time the container starts.
RUN apk add --no-cache openssl && mkdir -p /etc/nginx/certs
COPY nginx/default.conf /etc/nginx/conf.d/default.conf
COPY --chmod=755 nginx/generate-certificate.sh /docker-entrypoint.d/40-generate-certificate.sh
COPY --from=build /app/dist/frontend/browser /usr/share/nginx/html
EXPOSE 8443
