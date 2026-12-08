# Builds the Angular SPA and serves it with nginx (ADR-0005). public/config.json points the browser at the APIs.
FROM node:24-alpine AS build
WORKDIR /app
COPY package.json package-lock.json ./
# No lifecycle scripts at install; the local Angular CLI builds, so npx never downloads one (Sonar S6505).
RUN npm ci --ignore-scripts
COPY . .
RUN npm run build

# The stable branch: 1.29.x had known high-severity CVEs (ZAP baseline, #46).
# The unprivileged image runs nginx as a non-root user, so it listens on 8080 (Sonar S6471).
FROM nginxinc/nginx-unprivileged:1.30-alpine
COPY nginx.conf /etc/nginx/conf.d/default.conf
COPY security-headers.conf /etc/nginx/security-headers.conf
COPY --from=build /app/dist/frontend/browser /usr/share/nginx/html
