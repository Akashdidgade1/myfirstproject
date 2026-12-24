# CafeFlow Product Vision

**Version**: 1.0.0  
**Status**: Draft  
**Created**: 2026-12-24  
**Last Updated**: 2026-12-24

---

## Executive Summary

CafeFlow is a comprehensive Cafe & Restaurant Management System that enables **dual-channel ordering** — allowing customers to order directly via table QR codes while simultaneously supporting traditional waiter-assisted ordering. Both channels feed into a **single unified order-management engine** that handles menu validation, pricing, kitchen routing, billing, and real-time notifications.

---

## Core Value Proposition

> **"One Restaurant, Two Ordering Channels, One Unified Engine"**

CafeFlow eliminates the operational complexity of managing separate ordering systems by providing:
- **Customer Self-Service**: QR code scanning → menu browsing → order submission → status tracking
- **Waiter-Assisted Service**: Table selection → session management → order taking → kitchen coordination
- **Unified Backend**: Single order engine, shared menu/pricing, consolidated kitchen tickets, unified billing

---

## Target Users

| User Type | Primary Goals | Key Interactions |
|-----------|---------------|------------------|
| **Restaurant Owner/Manager** | Revenue optimization, operational visibility, multi-branch management | Dashboard, reporting, configuration |
| **Waiter/Server** | Efficient order taking, table management, kitchen coordination | Table view, order entry, status tracking |
| **Kitchen Staff** | Order preparation, station routing, timing management | Kitchen display, ticket management |
| **Customer (QR)** | Convenient ordering, menu browsing, order tracking | Mobile web app, QR scan, cart, tracking |
| **Cashier** | Payment processing, bill splitting, refunds | POS interface, payment methods |

---

## Key Differentiators

1. **True Dual-Channel Unification** — Not two systems bolted together; one order engine serving both channels
2. **Session-Centric Architecture** — Dining sessions as the central unit connecting tables, orders, kitchen, billing
3. **Secure QR Sessions** — Revocable, scoped credentials; no admin API exposure to anonymous users
4. **Real-Time by Default** — SignalR-powered live updates for kitchen, waiters, and customers
5. **Multi-Station Kitchen Routing** — Orders automatically split to Hot Kitchen, Beverage, Bakery, Cold Kitchen
6. **Flexible Billing** — Consolidated session bills, split payments, multiple payment methods (Cash, UPI, Card)

---

## High-Level Requirements

### Must Have (MVP)
- [ ] Customer QR ordering flow (scan → menu → cart → submit → track)
- [ ] Waiter ordering flow (login → tables → session → order → track)
- [ ] Unified order engine with OrderSource enum (CustomerQR, Waiter, Cashier, Manager)
- [ ] Dining session management (create, join, multi-order, close)
- [ ] Kitchen display with multi-station routing
- [ ] Real-time notifications (SignalR) for order lifecycle events
- [ ] Billing with consolidated session bills and split payments
- [ ] Secure QR code validation and session tokens
- [ ] Role-based access control (Owner, Manager, Waiter, Kitchen, Cashier)

### Should Have
- [ ] Multi-branch support with branch-scoped data
- [ ] Inventory integration (stock validation, auto-decrement)
- [ ] Customer loyalty/identification (optional)
- [ ] Advanced reporting (channel comparison, prep times, table occupancy)
- [ ] Kitchen preparation timers and delay indicators
- [ ] Order priority management

### Could Have
- [ ] Kitchen display hardware integration
- [ ] Customer-facing kiosk mode
- [ ] Multi-language menu support
- [ ] Offline-first QR ordering with sync
- [ ] AI-powered prep time predictions

### Won't Have (v1)
- [ ] Full POS hardware integration (cash drawers, receipt printers)
- [ ] Third-party delivery platform integration
- [ ] Advanced CRM/marketing automation
- [ ] Franchise-level multi-tenant management

---

## Success Metrics

| Metric | Target |
|--------|--------|
| QR order adoption rate | >40% of total orders within 6 months |
| Order accuracy (kitchen vs submitted) | >99.5% |
| Average order-to-kitchen latency | <2 seconds |
| Table turnover improvement | >15% vs manual ordering |
| Payment processing success rate | >99.9% |
| System uptime | 99.9% |

---

## Scope Boundaries

### In Scope
- Angular frontend (customer QR + waiter interface)
- ASP.NET Core backend (API + SignalR)
- SQL Server database
- Spec Kit documentation and specifications
- Unit, integration, and contract tests

### Out of Scope
- Hardware procurement/installation
- Payment gateway integration (abstracted via payment provider interface)
- Printed receipt hardware drivers
- Mobile native apps (mobile web only for v1)
- Third-party delivery integrations

---

## Assumptions

1. Restaurant has stable WiFi for QR ordering
2. Tables have printed QR codes with table/branch encoding
3. Waiters have access to tablets/phones for order taking
4. Kitchen has display screens or tablets for ticket viewing
5. Payment processing uses external provider (Stripe, Razorpay, etc.)
6. Single restaurant or small chain (2-10 branches) for v1

---

## Risks & Mitigations

| Risk | Likelihood | Impact | Mitigation |
|------|------------|--------|------------|
| QR code tampering/spoofing | Medium | High | Signed JWT tokens, short expiry, table validation |
| Concurrent orders on same table | High | Medium | Optimistic concurrency, session locking |
| SignalR connection drops | Medium | Low | Automatic reconnect, persisted state as source of truth |
| Menu/price sync issues | Low | High | Server-side price calculation, versioned menus |
| Kitchen display overload | Low | Medium | Station filtering, pagination, priority queues |

---

## Related Documents

- [Business Requirements](./business-requirements.md)
- [System Architecture](../design/system-architecture.md)
- [Database Design](../design/database-design.md)
- [API Contracts](../design/api-contracts.md)
- [Security Strategy](../design/security-strategy.md)
- [UI/UX Design](../design/ui-ux-design.md)
- [Implementation Roadmap](../design/implementation-roadmap.md)

---

*This document serves as the north star for all CafeFlow specifications. All feature specifications must trace back to requirements defined here.*