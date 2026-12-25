# PMIMS

PMIMS manages musical instrument inventory, warehouse movements, repairs and quality inspections.

## Repository

Product specifications live in `specs/`, the .NET API and its tests in `backend/`, and the web client in `frontend/pianobeauty-web/`.

Configure the API through environment variables including `ConnectionStrings__DefaultConnection` and `Jwt__Secret`. For email delivery set `Smtp__Username`, `Smtp__Password` and `Smtp__FromEmail`.

## Development workflow

Branch from `develop` for feature work. Merge completed features back into `develop`. Prepare releases on `release/*`, merge them into `main`, tag the release and merge the release back into `develop`. Start urgent fixes from `main` and integrate them into both branches.

The initial history groups an existing implementation into component imports.

## Local Docker

Create a root `.env` from `.env.example` and set its values before the first run.

Run `docker compose up -d --build` from the repository root. The [web application](http://localhost:8080), [API](http://localhost:5080/health), and [notifications service](http://localhost:5001/health) run on their local Docker ports.

MySQL and uploaded files use named Docker volumes. A fresh database starts empty. The API applies migrations at startup. SMTP credentials can be configured separately for email delivery.

Use `docker compose stop` to stop the application and `docker compose up -d` to start it again.

## Delivery map

The delivery-address dialog loads Leaflet JavaScript and styles when opened. It uses raster tiles and supports map clicks, draggable pins, address search and saved coordinates.

OpenStreetMap is the default background. The map displays its attribution and leaves HTTP caching to the browser, following the [OSM tile usage policy](https://operations.osmfoundation.org/policies/tiles/). The public tile service has no availability guarantee; the dialog also accepts manually entered addresses and saved coordinates when tiles cannot load.

To use another raster tile provider, set VITE_MAP_TILE_URL and VITE_MAP_ATTRIBUTION in the root .env before rebuilding the Docker web service. The URL must be a raster tile template with {z}, {x} and {y}; attribution must match the provider. These are frontend build settings. Local Vite development uses the same variable names in frontend/pianobeauty-web/.env.local.

    docker compose up -d --no-deps --build web
