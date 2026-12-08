# Builds the Angular SPA and serves it with nginx (ADR-0005). public/config.json points the browser at the APIs.
FROM node:24-alpine AS build
WORKDIR /app
COPY package.json package-lock.json ./
RUN npm ci
COPY . .
RUN npx ng build

# The stable branch: 1.29.x had known high-severity CVEs (ZAP baseline, #46).
FROM nginx:1.30-alpine
COPY nginx.conf /etc/nginx/conf.d/default.conf
COPY security-headers.conf /etc/nginx/security-headers.conf
COPY --from=build /app/dist/frontend/browser /usr/share/nginx/html
