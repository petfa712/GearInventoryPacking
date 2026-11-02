# GearInventoryPacking

A .NET MAUI app (Android first) that tracks gear in storage and builds packing lists.
A Windows desktop app for bulk inventory management will be added later and must be able to reuse
everything below the UI.

## Architecture

- `Core`: domain entities, enums, domain rules (placement, materialized paths). No framework dependencies.
- `Application`: use-case services, repository interfaces, read models (DTOs). No EF Core references.
- `Infrastructure`: EF Core + SQLite, entity configurations, repositories, migrations, backup/restore.
- `Presentation`: view models and UI abstractions (navigation, dialogs, notifications, dispatcher).
  Plain .NET, no MAUI references, fully unit-testable.
- `UI`: MAUI views, platform implementations of the Presentation abstractions, styles and converters.
- Tests run against SQLite (real provider), never the EF in-memory provider.

Target framework: .NET 10.

## Coding standards

- Modern best practices: decoupled layers, dependency injection, small focused classes.
- Every method does one thing, and its name says what that thing is.
- No copy-pasted logic. Generalise shared behaviour into one place.
- Things the owner may want to change live in exactly one easy-to-find place: colours and theme
  values, tag palette and tag colour rules, user-facing texts, debounce timings.
- Readability is paramount:
  - descriptive names for classes, methods and variables
  - clear sequential steps instead of packing logic into one line
  - few comments; the code should explain itself
- Never start a field, variable or parameter name with an underscore. Use `this.` when a constructor
  parameter shadows a field.
- No `async void` except framework event handlers. No fire-and-forget tasks.

## Placement rules (must never change)

- A container's path is its parent's path plus its own id: `/3/7/`. A container without a parent has `/7/`.
- An item's path is its container's path and never contains the item's own id. An item without a
  container has an empty path.
- Anything inside a container has that container's location, for both current and default placement.
- Moving a container rewrites the current path and current location of everything beneath it.
- Changing a container's home (parent or location) rewrites the default path and default location of
  everything that lives beneath it by default.
- A container can't be moved into itself or into one of its descendants.
- Return to home = move to the default container, or to the default location when there is no default container.
- Misplaced = current container differs from default container; or, with no containers involved,
  current location differs from default location.

## Database

- The owner's existing SQLite database must always migrate cleanly. Never rename existing tables or columns.
- Every migration is tested against a copy of the owner's real database: run all migrations, then check
  that every path and location is unchanged.
- Never commit a database file.
- Backups made by older app versions must still import (upgrade on import). Backups from a newer version are refused.

## Git

- Work on `refactor/architecture-and-packing-list`. Never commit to `master`.
