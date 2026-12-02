# BilligCola

BilligCola finds the cheapest Pepsi Max and Coca-Cola on offer in Denmark and sends you a
[Pushover](https://pushover.net) notification every day at 12:00 (configurable).

Offers come from [eTilbudsavisen](https://etilbudsavis.dk), through the public Tjek API that powers the site.
Offers are compared by **price per litre**, so a 24 × 33 cl crate and a 1.5 l bottle are compared fairly.

Example notification:

```
Billigste cola i dag
Pepsi Max: Løvbjerg – 64,99 kr for 7,92 l (8,21 kr/L), gælder til 3/12
  Pepsi Max el. Faxe Kondi sodavand
Coca-Cola: Netto – 9,00 kr for 1,5 l (6,00 kr/L), gælder til 4/12
  Coca-Cola, Fanta eller Squash sodavand
```

## Run it with Docker

1. Create a Pushover account and an application at <https://pushover.net/apps/build>.
   You need the application's **API token** and your **user key**.
2. Create a `.env` file (see [`.env.example`](.env.example) for every option):

   ```
   Pushover__AppToken=your-app-token
   Pushover__UserKey=your-user-key
   BilligCola__NotifyTime=12:00
   ```

3. Start it:

   ```sh
   docker run -d --name billigcola --restart unless-stopped --env-file .env ghcr.io/viking11/billigcola:latest
   ```

   or, with the [`docker-compose.yml`](docker-compose.yml) in this repo, `docker compose up -d`.

To test your setup, add `BilligCola__RunOnStartup=true`: it sends one notification right away.
`docker logs billigcola` shows the next scheduled run.

## Configuration

All settings are environment variables. Note the double underscore.

| Variable | Default | Description |
| --- | --- | --- |
| `Pushover__AppToken` | *(required)* | Pushover application API token. |
| `Pushover__UserKey` | *(required)* | Pushover user or group key. |
| `Pushover__Device` | all devices | Only send to this device. |
| `BilligCola__NotifyTime` | `12:00` | Time of day to send the notification. |
| `BilligCola__TimeZone` | `Europe/Copenhagen` | Time zone for `NotifyTime`. |
| `BilligCola__Products` | `Pepsi Max,Coca-Cola` | Products to compare, comma-separated. |
| `BilligCola__Latitude` / `BilligCola__Longitude` | unset | Search around this point. Unset = all of Denmark. |
| `BilligCola__RadiusKm` | `20` with a location | Search radius around the location. |
| `BilligCola__ExcludedDealers` | German border shops | Dealer names to ignore, comma-separated. Set empty to include them. |
| `BilligCola__IncludeVariants` | `false` | Also count variants such as Coca-Cola Zero or Pepsi Max Lime. |
| `BilligCola__RunOnStartup` | `false` | Send a notification immediately at start-up. |
| `BilligCola__DryRun` | `false` | Log the message instead of sending it. Pushover keys are not needed. |

Only offers that are valid right now, priced in DKK, from Danish stores are considered.

## Development

Requires the .NET 10 SDK.

```sh
dotnet test
BilligCola__DryRun=true BilligCola__RunOnStartup=true dotnet run --project src/BilligCola
```

Build the image locally with `docker build -t billigcola .`. The tests run as part of the build.
Pushing to `main` builds a multi-arch (amd64/arm64) image and publishes it to `ghcr.io/viking11/billigcola`.
