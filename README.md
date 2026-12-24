# PMIMS

PMIMS manages musical instrument inventory, warehouse movements, repairs and quality inspections.

## Repository

Product specifications live in `specs/`, the .NET API and its tests in `backend/`, and the web client in `frontend/pianobeauty-web/`.

Configure the API through environment variables including `ConnectionStrings__DefaultConnection` and `Jwt__Secret`. For email delivery set `Smtp__Username`, `Smtp__Password` and `Smtp__FromEmail`.

## Development workflow

Branch from `develop` for feature work. Merge completed features back into `develop`. Prepare releases on `release/*`, merge them into `main`, tag the release and merge the release back into `develop`. Start urgent fixes from `main` and integrate them into both branches.

The initial history groups an existing implementation into component imports.
