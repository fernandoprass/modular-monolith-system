# Documentation Index

This folder contains project documentation.

Use this file as the starting point.

The files are grouped by prefix:
- `00` for general system documentation.
- `01` for Shared module documentation.
- `02` for Sentinel module documentation.
- `03` for IAM module documentation.
- `04` for Courier module documentation.

---

## General Docs

See the [Core API overview](../back/src/00.Core/00.core.md) for host registration and controller ownership.

| File | Description |
| :--- | :--- |
| [00.core.e2e-tests.md](00.core.e2e-tests.md) | Explains Core API end-to-end tests, reusable test infrastructure, and current scenarios in Gherkin format. |
| [00.security-remediation-plan.md](00.security-remediation-plan.md) | Tracks security findings, proposed fixes, regression tests and release checks for the backend and frontend. |
| [deployment-modes.md](deployment-modes.md) | Explains Core API modular monolith mode and standalone module API mode. |
| [folder-structure.md](folder-structure.md) | Explains the repository layout, Clean Architecture layers, module shape, dependency direction, and where new code should go. |
| [github-workflows.md](github-workflows.md) | Explains CI, dependency updates, image scans and downloadable software inventories. |
| [docker.md](docker.md) | Explains Docker concepts, compose files, networks, volumes, ports, health checks, and how to run infrastructure and app containers. |
| [migrations.md](migrations.md) | Explains database migrations and how schema changes should be managed. |
| [redis.messaging-system.md](redis.messaging-system.md) | Explains Redis messaging, streams, event publishing, Sentinel consumers, and troubleshooting. |
| [redis.cache.md](redis.cache.md) | Explains Redis parameter caching and why permission checks use PostgreSQL, including cache structures and invalidation rules. |
| [99.database.seeder.md](99.database.seeder.md) | Explains the dedicated seeder project, what default data it creates, seed order, and how to run it. |

---

## Shared Docs

| File | Description |
| :--- | :--- |
| [01.Shared.lookups.md](01.Shared.lookups.md) | Lookup decisions, type settings, translations, metadata, API contracts, frontend guidance, and seed definitions. |
| [01.Shared.entities.md](01.Shared.entities.md) | Explains Shared base entities, audited entities, parameters, parameter overrides, and parameter relationships. |
| [01.shared.enums.md](01.shared.enums.md) | Explains Shared enums such as parameter types, override types and lookup settings. |
| [01.shared.exception-handling.md](01.shared.exception-handling.md) | Explains shared API exception responses, system log publishing, request metadata, and retention policies. |
| [01.shared.messages.md](01.shared.messages.md) | Explains translated business messages, CRUD success helpers, module ownership, and frontend notifications. |
| [01.shared.repositories.md](01.shared.repositories.md) | Explains the shared repository pattern, base repository, query repositories, ownership checks, and testing guidance. |
| [01.shared.uow.md](01.shared.uow.md) | Explains Unit of Work, automatic audit field population, transaction boundaries, and module-specific UoW implementations. |

Module overview:

- [back/src/01.Shared/readme.md](../back/src/01.Shared/readme.md)

Read it when you need the big picture for Shared services, contracts, repositories, parameters, Redis cache, Redis messaging, authorization, and exception handling.

---

## Sentinel Docs

| File | Description |
| :--- | :--- |
| [02.sentinel.entities.md](02.sentinel.entities.md) | Explains Sentinel entities, audit logs, system logs, event mapping, append-only behavior, and query DTOs. |

Module overview:

- [back/src/02.Sentinel/readme.md](../back/src/02.Sentinel/readme.md)

---

## IAM Docs

| File | Description |
| :--- | :--- |
| [03.iam.entities.md](03.iam.entities.md) | Explains IAM entities such as organizations, users, roles, permissions, user roles, and role permissions. |

Module overview:
- [back/src/03.IAM/readme.md](../back/src/03.IAM/readme.md)

---

## Courier Docs

| File | Description |
| :--- | :--- |
| [04.courier.entities.md](04.courier.entities.md) | Explains Courier entities such as emails, notifications, templates, translations, and delivery/read statuses. |

Module overview:

- [back/src/04.Courier/readme.md](../back/src/04.Courier/readme.md)

## Contacts Docs

[Module overview](../back/src/10.Contacts/readme.md)
