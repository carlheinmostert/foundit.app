# Native Mobile App

**GitHub Issue**: #42 — Feature: Native mobile app
**Phase**: Future
**Status**: Planned (parked)

## What It's Meant to Do

A mobile application that consumes the existing API, providing push notifications and offline QR scanning capabilities.

## Acceptance Criteria (from issue)

- API-consumer mobile app
- Push notifications
- Offline QR scanning

## How It Relates to Existing Features

- [[Authentication]] — JWT tokens already support stateless API access from any client
- [[Items]], [[Tags and QR Codes]], [[Family Members]], [[Categories]] — all API endpoints are REST and ready for mobile consumption
- [[Notifications]] — push notifications would be a new channel alongside web (SignalR) and email
- The entire API was designed with mobile-first in mind (JWT over sessions, REST endpoints, stateless)

## Open Questions

- Technology: React Native, Flutter, Swift/Kotlin native, or .NET MAUI?
- Does the mobile app replace the Blazor dashboard or complement it?
- Offline QR scanning: what data needs to be cached locally?
- Push notification service: Firebase Cloud Messaging, Apple Push Notification Service, or both?
- App store distribution: is this a far-future goal or on the near-term roadmap?
