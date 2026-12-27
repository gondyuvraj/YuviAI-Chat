FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY YuviAI.sln ./
COPY YuviAI.Domain/YuviAI.Domain.csproj YuviAI.Domain/
COPY YuviAI.Application/YuviAI.Application.csproj YuviAI.Application/
COPY YuviAI.Infrastructure/YuviAI.Infrastructure.csproj YuviAI.Infrastructure/
COPY YuviAI.Api/YuviAI.Api.csproj YuviAI.Api/
COPY YuviAI.Tests/YuviAI.Tests.csproj YuviAI.Tests/

RUN dotnet restore YuviAI.Api/YuviAI.Api.csproj

COPY . .
RUN dotnet publish YuviAI.Api/YuviAI.Api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

RUN mkdir -p /app/uploads /app/logs && chown -R app:app /app/uploads /app/logs
COPY --from=build /app/publish .

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

USER app
ENTRYPOINT ["dotnet", "YuviAI.Api.dll"]
