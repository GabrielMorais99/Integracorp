FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY IntegraCorp.sln ./
COPY src/IntegraCorp.Domain/IntegraCorp.Domain.csproj src/IntegraCorp.Domain/
COPY src/IntegraCorp.Application/IntegraCorp.Application.csproj src/IntegraCorp.Application/
COPY src/IntegraCorp.Infrastructure/IntegraCorp.Infrastructure.csproj src/IntegraCorp.Infrastructure/
COPY src/IntegraCorp.Api/IntegraCorp.Api.csproj src/IntegraCorp.Api/

RUN dotnet restore src/IntegraCorp.Api/IntegraCorp.Api.csproj

COPY src/ src/
RUN dotnet publish src/IntegraCorp.Api/IntegraCorp.Api.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "IntegraCorp.Api.dll"]
