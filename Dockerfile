# ЭТАП 1: Сборка
FROM https://microsoft.com AS build
WORKDIR /src

# Копируем файл проекта и восстанавливаем пакеты
COPY club-booking-service/club-booking-service.csproj club-booking-service/
RUN dotnet restore club-booking-service/club-booking-service.csproj

# Копируем весь код и публикуем
COPY . .
RUN dotnet publish club-booking-service/club-booking-service.csproj -c Release -o /app/publish --no-restore

# ЭТАП 2: Запуск
FROM https://microsoft.com AS runtime
WORKDIR /app
COPY --from=build /app/publish .

ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Production

EXPOSE 8080

ENTRYPOINT ["dotnet", "club-booking-service.dll"]
