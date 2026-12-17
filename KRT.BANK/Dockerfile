FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY Directory.Build.props ./
COPY KRT.BANK/KRT.BANK.csproj KRT.BANK/
RUN dotnet restore KRT.BANK/KRT.BANK.csproj

COPY . .
RUN dotnet publish KRT.BANK/KRT.BANK.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app

RUN adduser --disabled-password --gecos "" appuser
USER appuser

COPY --from=build /app/publish .

EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080

ENTRYPOINT ["dotnet", "KRT.BANK.dll"]
