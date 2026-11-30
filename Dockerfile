# syntax=docker/dockerfile:1

# 1) Tailwind: Styles/app.css → wwwroot/css/site.css (memindai kelas di Pages/ dan TagHelpers/)
FROM node:22-alpine AS css
WORKDIR /src
COPY package.json package-lock.json ./
RUN npm ci --no-audit --no-fund
COPY Styles ./Styles
COPY Pages ./Pages
COPY TagHelpers ./TagHelpers
RUN npm run css:build

# 2) Publish ASP.NET Core (target TailwindBuild di csproj dilewati: tidak ada node_modules di sini)
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY Portofolio.csproj ./
RUN dotnet restore
COPY . .
COPY --from=css /src/wwwroot/css/site.css wwwroot/css/site.css
RUN dotnet publish -c Release -o /app --no-restore

# 3) Runtime
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
# Render memutus TLS di proxy-nya; percayai X-Forwarded-Proto/For supaya skema request = https.
ENV ASPNETCORE_FORWARDEDHEADERS_ENABLED=true
# Render memberi port lewat variabel PORT; tanpa PORT (mis. docker run lokal) pakai 8080.
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["sh", "-c", "ASPNETCORE_HTTP_PORTS=${PORT:-8080} exec dotnet Portofolio.dll"]
