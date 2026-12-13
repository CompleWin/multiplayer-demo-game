# Синхронизация состояния в многопользовательском клиент-серверном приложении на базе WebSocket с учетом объёма трафика и задержки обновления

## Структура

- `src/Client` — клиент на Unity `6000.3.29f1` (URP), основная сцена: `Assets/_Project/Scenes/Game.unity`.
- В `src/Client/Assets/_Project/Scripts/Client` находятся скрипты Unity
- В `src/Client/Assets/_Project/Scripts/Shared` находятся общие правила игры и JSON-сообщения
- Сервер ASP.NET Core (.NET 10) компилирует те же файлы из `Shared` через `src/Server/Server.csproj`.

## Запуск сетевой партии на одном ПК

1. Запустить сервер из корня репозитория:

   ```powershell
   dotnet run --project src/Server
   ```

   Сервер слушает `http://127.0.0.1:5000` (проверка: `http://127.0.0.1:5000/health`, WebSocket: `ws://127.0.0.1:5000/ws`).

2. Собрать и запустить два `.exe`. (или `.exe` + режим **Play** в Unity Editor на сцене `Assets/_Project/Scenes/Game.unity`).

3. В обоих окнах нажать **Играть по сети**. Для замера серии из 20 проб RTT нажать кнопку **Замер RTT (F9)** или клавишу `F9`.
