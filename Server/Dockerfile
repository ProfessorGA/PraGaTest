FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY PraGaTest.csproj .
RUN dotnet restore
COPY . .
RUN dotnet publish -c Release -o /out --no-restore -p:UseAppHost=false && rm -f /out/appsettings.Development.json
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /out .
USER $APP_UID
ENV ASPNETCORE_ENVIRONMENT=Production
ENTRYPOINT ["dotnet","PraGaTest.dll"]
