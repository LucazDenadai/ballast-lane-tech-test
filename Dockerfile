# One image recipe for the three .NET hosts (ADR-0003): PROJECT picks the Migrator, the Users API or the Tasks API.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG PROJECT
WORKDIR /repo
# .editorconfig carries the analyzer settings the build enforces (warnings are errors).
COPY .editorconfig global.json Directory.Build.props Directory.Packages.props ./
COPY src/ src/
# Fail clearly when PROJECT is missing, instead of an obscure "dotnet publish src/" error.
RUN if [ -z "$PROJECT" ]; then echo "Set --build-arg PROJECT, e.g. TaskBoard.Users.Api" >&2; exit 1; fi
RUN dotnet publish "src/${PROJECT}" --configuration Release --output /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0
ARG PROJECT
ENV APP_DLL="${PROJECT}.dll"
WORKDIR /app
COPY --from=build /app .
# The base image's non-root user; the APIs listen on 8080 (ASPNETCORE_HTTP_PORTS default).
USER $APP_UID
ENTRYPOINT ["sh", "-c", "exec dotnet \"$APP_DLL\""]
