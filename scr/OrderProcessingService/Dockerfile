FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY OrderProcessingService/OrderProcessingService.csproj OrderProcessingService/
COPY OrderProcessingService.Domain/OrderProcessingService.Domain.csproj OrderProcessingService.Domain/
COPY OrderProcessingService.Business/OrderProcessingService.Business.csproj OrderProcessingService.Business/
COPY OrderProcessingService.Contracts/OrderProcessingService.Contracts.csproj OrderProcessingService.Contracts/
COPY OrderProcessingService.MessageBus/OrderProcessingService.MessageBus.csproj OrderProcessingService.MessageBus/

RUN dotnet restore OrderProcessingService/OrderProcessingService.csproj

COPY . .
WORKDIR /src/OrderProcessingService
RUN dotnet publish -c Release -o /app/published

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
COPY --from=build /app/published .
EXPOSE 80
ENTRYPOINT ["dotnet", "OrderProcessingService.dll"]