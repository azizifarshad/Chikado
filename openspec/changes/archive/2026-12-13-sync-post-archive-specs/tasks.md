# Tasks

## 1. Sync Specifications and Verify Coverage

- [x] 1.1 Sync delta specs from `sync-post-archive-specs/specs/` into `openspec/specs/` and verify `openspec validate --specs` passes with 0 failures
- [x] 1.2 Validate the `sync-post-archive-specs` change with `openspec validate sync-post-archive-specs` and verify all artifacts pass

## 2. Update Architecture Documentation

- [x] 2.1 Rewrite `ARCHITECTURE.md` to reflect the current Nuxt 4 (`web` + `admin`), Nitro BFF proxy, .NET 10 Modular Monolith (`Domain`/`Application`/`Infrastructure`/`Api`), PostgreSQL + Redis + Hangfire, Caddy production stack, and OpenSpec workflow; verify all referenced directories and endpoints exist in the codebase

## Workflow follow-up

- Archive `sync-post-archive-specs` using the OpenSpec archive workflow and verify `openspec list --specs` and `openspec validate --specs`.
