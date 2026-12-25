FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY BrsApiMcp.csproj ./
RUN dotnet restore
COPY . .
RUN dotnet publish BrsApiMcp.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
ENV PORT=5099
EXPOSE 5099
ENTRYPOINT ["dotnet", "BrsApiMcp.dll", "--http"]
