# syntax=docker/dockerfile:1

# Build stage: restore with only the project files first so the package layer is cached.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY .editorconfig Directory.Build.props Directory.Packages.props ./
COPY src/GigLog.Domain/GigLog.Domain.csproj src/GigLog.Domain/
COPY src/GigLog.Application/GigLog.Application.csproj src/GigLog.Application/
COPY src/GigLog.Infrastructure/GigLog.Infrastructure.csproj src/GigLog.Infrastructure/
COPY src/GigLog.Api/GigLog.Api.csproj src/GigLog.Api/
RUN dotnet restore src/GigLog.Api/GigLog.Api.csproj
COPY src/ src/
RUN dotnet publish src/GigLog.Api/GigLog.Api.csproj --configuration Release --no-restore --output /app /p:UseAppHost=false

# Runtime stage: the smaller ASP.NET image, running as the image's non-root user.
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app .
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
USER $APP_UID
# The runtime image has no curl, so the health check speaks HTTP over bash's /dev/tcp.
HEALTHCHECK --interval=10s --timeout=5s --start-period=20s --retries=5 \
  CMD bash -c 'exec 3<>/dev/tcp/127.0.0.1/8080 && printf "GET /health HTTP/1.0\r\nHost: localhost\r\n\r\n" >&3 && grep -q "200 OK" <&3'
ENTRYPOINT ["dotnet", "GigLog.Api.dll"]
