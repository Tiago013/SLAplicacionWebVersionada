# syntax=docker/dockerfile:1

# ---------- Compilación ----------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Primero solo lo necesario para restaurar: esta capa se reutiliza mientras no cambien las dependencias.
COPY global.json Directory.Build.props .editorconfig ./
COPY AplicacionWebVersionada/AplicacionWebVersionada.csproj AplicacionWebVersionada/packages.lock.json AplicacionWebVersionada/
RUN dotnet restore AplicacionWebVersionada/AplicacionWebVersionada.csproj --locked-mode

COPY AplicacionWebVersionada/ AplicacionWebVersionada/
RUN dotnet publish AplicacionWebVersionada/AplicacionWebVersionada.csproj \
    --configuration Release --no-restore --output /app/publish -p:UseAppHost=false

# ---------- Ejecución ----------
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

# - Escucha en el puerto 8080 (sin privilegios).
# - Respeta las cabeceras X-Forwarded-* del proxy de la plataforma (HTTPS, IP del cliente).
# - La base SQLite y las claves de Data Protection viven en /app/data (montar un volumen para conservarlas).
ENV ASPNETCORE_HTTP_PORTS=8080 \
    ASPNETCORE_FORWARDEDHEADERS_ENABLED=true \
    ConnectionStrings__DefaultConnection="Data Source=/app/data/app.db" \
    DataProtection__RutaClaves=/app/data/claves

RUN mkdir -p /app/data/claves && chown -R $APP_UID /app/data

COPY --from=build /app/publish .

# Usuario sin privilegios que trae la imagen oficial.
USER $APP_UID

VOLUME ["/app/data"]
EXPOSE 8080
ENTRYPOINT ["dotnet", "AplicacionWebVersionada.dll"]
