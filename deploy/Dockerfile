FROM node:24-alpine AS frontend
WORKDIR /src
COPY frontend/package.json frontend/package-lock.json ./
RUN npm ci
COPY frontend/ .
RUN npm run build

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS backend
WORKDIR /src
COPY backend/Pubquiz.Api/ .
RUN dotnet publish -c Release -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=backend /app .
COPY --from=frontend /src/dist ./wwwroot
COPY content/ /content
RUN mkdir /data && chown app /data
USER app
ENV ContentPath=/content DataPath=/data
EXPOSE 8080
ENTRYPOINT ["dotnet", "Pubquiz.Api.dll"]
