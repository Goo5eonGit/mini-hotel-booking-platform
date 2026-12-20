# Stage 1: build
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY HotelApi/HotelApi.csproj HotelApi/
RUN dotnet restore HotelApi/HotelApi.csproj
COPY HotelApi/ HotelApi/
RUN dotnet publish HotelApi/HotelApi.csproj -c Release -o /app/publish --no-restore

# Stage 2: run
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 8080
ENTRYPOINT ["dotnet", "HotelApi.dll"]