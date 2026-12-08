# Fahrenheit WireMock.NET mock

Deze WireMock.NET-server bootst `GET /convert` van de service op poort 3000 na. Hij ondersteunt Kelvin, Celsius en Fahrenheit, voert de conversie dynamisch uit en retourneert dezelfde `400`-fouten voor ontbrekende, dubbele, ongeldige, te lage en te hoge waarden.

## Starten

```powershell
dotnet run --project mock
```

De mock luistert standaard op `http://localhost:3001`, zodat hij naast de bestaande service op poort 3000 kan draaien. Kies desgewenst een andere poort:

```powershell
$env:PORT = "3002"
dotnet run --project mock
```

## Voorbeelden

```text
GET /convert?kelvin=100
GET /convert?celsius=20
GET /convert?fahrenheit=300
```
