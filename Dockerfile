# 🔹 Runtime
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 8080

# 🔹 Build
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src

COPY . .

# 🔥 Detectar proyecto correcto (API)
RUN PROJECT_PATH=$( \
    find . -type f -name "*.csproj" \
    ! -name "*Test*" \
    ! -name "*Tests*" \
    ! -path "*/obj/*" \
    ! -path "*/bin/*" \
    | while read csproj; do \
        DIR=$(dirname "$csproj"); \
        if [ -f "$DIR/Program.cs" ]; then \
            echo "$csproj"; \
            break; \
        fi; \
    done \
) && \
# fallback si no encontró Program.cs
if [ -z "$PROJECT_PATH" ]; then \
    PROJECT_PATH=$(find . -type f -name "*.csproj" \
        ! -name "*Test*" \
        ! -name "*Tests*" \
        ! -path "*/obj/*" \
        ! -path "*/bin/*" | head -n 1); \
fi && \
if [ -z "$PROJECT_PATH" ]; then \
    echo "❌ ERROR: No se encontró ningún proyecto válido"; \
    exit 1; \
fi && \
PROJECT_NAME=$(basename "$PROJECT_PATH" .csproj) && \
echo "✅ Proyecto seleccionado: $PROJECT_PATH" && \
echo "$PROJECT_NAME" > /tmp/project_name && \
dotnet restore "$PROJECT_PATH"

# 🔹 Build
RUN PROJECT_PATH=$(cat /tmp/project_name) && \
    PROJECT_PATH=$(find . -name "$PROJECT_PATH.csproj" | head -n 1) && \
    dotnet build "$PROJECT_PATH" -c $BUILD_CONFIGURATION -o /app/build

# 🔹 Publish
FROM build AS publish
ARG BUILD_CONFIGURATION=Release

RUN PROJECT_PATH=$(cat /tmp/project_name) && \
    PROJECT_PATH=$(find . -name "$PROJECT_PATH.csproj" | head -n 1) && \
    dotnet publish "$PROJECT_PATH" \
        -c $BUILD_CONFIGURATION \
        -o /app/publish \
        /p:UseAppHost=false

# 🔹 Final
FROM base AS final
WORKDIR /app

COPY --from=publish /app/publish .
COPY --from=build /tmp/project_name /app/project_name

ENTRYPOINT ["sh", "-c", "dotnet $(cat /app/project_name).dll"]