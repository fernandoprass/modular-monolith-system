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

| File | Description |
| :--- | :--- |
| `00.core.e2e-tests.md` | Explains Core API end-to-end tests, reusable test infrastructure, and current scenarios in Gherkin format. |
| `deployment-modes.md` | Explains Core API modular monolith mode and standalone module API mode. |
| `folder-structure.md` | Explains the repository layout, Clean Architecture layers, module shape, dependency direction, and where new code should go. |
| `docker.md` | Explains Docker concepts, compose files, networks, volumes, ports, health checks, and how to run infrastructure and app containers. |
| `migrations.md` | Explains database migrations and how schema changes should be managed. |
| `redis.messaging-system.md` | Explains Redis messaging, streams, Pub/Sub, event publishing, Sentinel consumers, and troubleshooting. |
| `redis.cache.md` | Explains Redis cache usage for role permissions and parameters, including cache structures and invalidation rules. |
| `99.database.seeder.md` | Explains the dedicated seeder project, what default data it creates, seed order, and how to run it. |

---

## Shared Docs

| File | Description |
| :--- | :--- |
| [01.Shared.lookups.md](01.Shared.lookups.md) | Lookup decisions, type settings, translations, metadata, API contracts, frontend guidance, and seed definitions. |
| `01.shared.entities.md` | Explains Shared base entities, audited entities, parameters, parameter overrides, and parameter relationships. |
| `01.shared.enums.md` | Explains Shared enums such as parameter type, override type, audit privacy level, and system log status/level. |
| `01.shared.exception-handling.md` | Explains shared API exception responses, system log publishing, request metadata, and retention policies. |
| [01.shared.messages.md](01.shared.messages.md) | Explains translated business messages, CRUD success helpers, module ownership, and frontend notifications. |
| `01.shared.repositories.md` | Explains the shared repository pattern, base repository, query repositories, ownership checks, and testing guidance. |
| `01.shared.uow.md` | Explains Unit of Work, automatic audit field population, transaction boundaries, and module-specific UoW implementations. |

Module overview:

- `back/src/01.Shared/readme.md`

Read it when you need the big picture for Shared services, contracts, repositories, parameters, Redis cache, Redis messaging, authorization, and exception handling.

---

## Sentinel Docs

| File | Description |
| :--- | :--- |
| `02.sentinel.entities.md` | Explains Sentinel entities, audit logs, system logs, event mapping, append-only behavior, and query DTOs. |

Module overview:

- `back/src/02.Sentinel/readme.md`

---

## IAM Docs

| File | Description |
| :--- | :--- |
| `03.iam.entities.md` | Explains IAM entities such as organizations, users, roles, permissions, user roles, and role permissions. |

Module overview:
- `back/src/03.IAM/readme.md`

---

## Courier Docs

| File | Description |
| :--- | :--- |
| `04.courier.entities.md` | Explains Courier entities such as emails, notifications, templates, translations, and delivery/read statuses. |

Module overview:

- `back/src/04.Courier/readme.md`
