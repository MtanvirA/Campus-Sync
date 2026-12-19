# Campus Sync — Known Limitations & Future Enhancements

This document documents genuine known limitations, prototype constraints, and planned future enhancements for Campus Sync.

---

## 1. Prototype & Development Constraints

1. **Development Web Server CORS**:
   - The backend includes a development CORS policy allowing `localhost:5500`, `localhost:3000`, and `localhost:8080` for frontends served via VS Code Live Server or separate dev servers. In production single-host hosting, CORS can be disabled entirely since the frontend is served from the same origin.
2. **Pre-Seeded Test Credentials**:
   - The login page provides a demo dropdown that pre-fills seeded credentials (`dr.ayesha@pstu.ac.bd`, `nafis.ahmed@pstu.ac.bd`, etc.) to facilitate interactive defense demonstrations and acceptance testing.
3. **Local File Attachment Storage**:
   - Course resources and assignment submissions currently store file URLs or local relative file paths. Integration with university S3/Azure Blob Storage can be added as a future cloud enhancement.

---

## 2. Intentional Architectural Scoping (Not Defects)

1. **Controlled API Refreshing vs Real-Time Sockets**:
   - In accordance with the system requirements and architectural constraints, real-time WebSockets / SignalR were omitted. Client views use controlled API queries and state-change event triggers, which provide high reliability and avoid excessive server socket overhead.
2. **Framework Freedom**:
   - The frontend intentionally uses vanilla HTML5, CSS3, and JavaScript (ES2022) with zero third-party framework runtime overhead (no React, Angular, Vue, or Node.js), ensuring rapid page load times and complete codebase portability.

---

## 3. Future Enhancements

- **SMS / Push Gateway**: Integrating a local university SMS gateway for urgent cancellation alerts.
- **Biometric Attendance Integration**: Linking class schedule confirmations to campus biometric attendance hardware.
- **Automated Routine Generator**: Algorithmic routine optimization based on faculty preferences and classroom capacities.
