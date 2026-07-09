
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["ChatServer.csproj", "./"]
RUN dotnet restore

COPY . .
RUN dotnet publish -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app

COPY --from=build /app/publish .

RUN mkdir -p /app/data && chmod -R 777 /app/data
RUN mkdir -p /app/wwwroot/uploads && chmod -R 777 /app/wwwroot/uploads

ENTRYPOINT ["dotnet", "ChatServer.dll"]