# Stage 1: Build Angular 22 production bundle
FROM node:22-alpine AS frontend-build
WORKDIR /src
COPY angularapp-freetrial.client/package*.json ./
RUN npm ci
COPY angularapp-freetrial.client/ ./
RUN npm run build

# Stage 2: Build & publish .NET 11 Server with embedded Angular static assets
FROM mcr.microsoft.com/dotnet/sdk:11.0 AS backend-build
WORKDIR /src
COPY NuGet.Config ./
COPY AngularApp-freetrial.Server/AngularApp-freetrial.Server.csproj AngularApp-freetrial.Server/
RUN dotnet restore AngularApp-freetrial.Server/AngularApp-freetrial.Server.csproj

COPY AngularApp-freetrial.Server/ AngularApp-freetrial.Server/
COPY --from=frontend-build /src/dist/angularapp-freetrial.client/browser AngularApp-freetrial.Server/wwwroot

RUN dotnet publish AngularApp-freetrial.Server/AngularApp-freetrial.Server.csproj \
    -c Release \
    -o /app/publish \
    --no-restore \
    /p:BuildProjectReferences=false

# Stage 3: Minimal ASP.NET Core 11 runtime image
FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS final
WORKDIR /app
EXPOSE 8080

ENV ASPNETCORE_URLS=http://+:8080 \
    ASPNETCORE_ENVIRONMENT=Production

COPY --from=backend-build /app/publish ./
ENTRYPOINT ["dotnet", "AngularApp-freetrial.Server.dll"]
