# Una sola imagen: la API de .NET entrega también el Angular compilado.
FROM node:24-alpine AS frontend
WORKDIR /src
COPY frontend/package.json frontend/package-lock.json ./
RUN npm ci
COPY frontend/ ./
RUN npm run build

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS backend
WORKDIR /src
COPY backend/src/OrdersApi/OrdersApi.csproj ./
RUN dotnet restore
COPY backend/src/OrdersApi/ ./
RUN dotnet publish -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=backend /app ./
COPY --from=frontend /src/dist/orders-web/browser ./wwwroot
# La carpeta de la aplicación es de solo lectura para el usuario sin privilegios.
ENV Demo__DatabasePath=/tmp/orders-demo.db
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "OrdersApi.dll"]
