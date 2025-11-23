# Étape 1 : image build
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY CartService.csproj ./
RUN dotnet restore
COPY . .
RUN dotnet publish -c Release -o /app

# Étape 2 : image finale (runtime)
FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=build /app .

#  Configurer le port 8080
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

ENTRYPOINT ["dotnet", "CartService.dll"]