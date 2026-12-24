# Una sola imagen: la API de .NET entrega también el Angular compilado.
FROM node:24-alpine AS frontend
WORKDIR /src
COPY frontend/package.json frontend/package-lock.json ./
RUN npm ci
COPY frontend/ ./
RUN npm run build

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS backend
WORKDIR /src
COPY backend/Directory.Build.props ./
COPY backend/src/OrderManagement.Domain/*.csproj src/OrderManagement.Domain/
COPY backend/src/OrderManagement.Application/*.csproj src/OrderManagement.Application/
COPY backend/src/OrderManagement.Infrastructure/*.csproj src/OrderManagement.Infrastructure/
COPY backend/src/OrderManagement.Api/*.csproj src/OrderManagement.Api/
RUN dotnet restore src/OrderManagement.Api
COPY backend/src/ src/
RUN dotnet publish src/OrderManagement.Api -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=backend /app ./
COPY --from=frontend /src/dist/orders-web/browser ./wwwroot
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "OrderManagement.Api.dll"]
