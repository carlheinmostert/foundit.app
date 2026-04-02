# OpenAPI Documentation

**GitHub Issue**: #40 — Feature: OpenAPI documentation
**Phase**: Phase 2+
**Status**: Planned

## What It's Meant to Do

Provide interactive API documentation via Swagger UI, making the API discoverable and testable by developers, including future mobile app developers and MCP integration.

## Acceptance Criteria (from issue)

- Swagger UI with full endpoint documentation
- Schema examples for all DTOs
- Auth token helper in Swagger (authorize button for JWT)

## How It Relates to Existing Features

- [[Authentication]] — Swagger needs a way to enter/use JWT bearer tokens
- All API endpoints across all controllers need accurate documentation
- The API already has OpenAPI middleware registered in the startup pipeline

## Open Questions

- Should the Swagger UI be publicly accessible or only available in development/staging?
- Should API versioning be documented (currently all endpoints are under /v1/)?
- Are there any endpoints that should be hidden from documentation (e.g., admin endpoints)?
- Should example request/response bodies be auto-generated or manually crafted?
