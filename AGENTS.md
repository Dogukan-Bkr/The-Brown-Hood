

\# The Brown Hood 2.0 - Engineering Guidelines



\## Project Overview

\- Engine: Unity 6.4 (6000.4.0f1)

\- Language: C#

\- Genre: 2D Action Platformer

\- Existing platform: Android

\- Target platform: WebGL

\- Web distribution: Playgama

\- Development branch: feature/the-brown-hood-2.0



\## Project Objectives

\- Preserve existing Android functionality.

\- Introduce WebGL compatibility.

\- Integrate Playgama services.

\- Improve monetization and player retention.

\- Introduce new game modes and leaderboards.

\- Improve maintainability and performance.



\## Engineering Principles

\- Follow SOLID, DRY, KISS and YAGNI.

\- Prefer composition over inheritance.

\- Maintain separation of concerns.

\- Avoid unnecessary architectural complexity.

\- Use design patterns only when justified.

\- Preserve existing gameplay behavior unless explicitly requested.



\## Architecture

\- Separate gameplay logic from platform-specific services.

\- Use interfaces for advertisements, storage,

&#x20; analytics and leaderboard services when needed.

\- Prefer dependency injection where appropriate.

\- Use Adapter and Strategy patterns for platform integrations.

\- Use events for decoupled communication when appropriate.

\- Avoid introducing unnecessary Singleton instances.



\## Unity Rules

\- Do not change the Unity version without approval.

\- Do not upgrade packages without approval.

\- Preserve existing serialized references and GUIDs.

\- Preserve Unity .meta files.

\- Do not modify scenes or prefabs unnecessarily.

\- Never edit generated Unity directories.

\- Keep Android and WebGL compilation compatible.

\- Avoid unnecessary work and allocations in Update().

\- Profile performance before major optimization.



\## Monetization Rules

\- Preserve the existing Android AdMob implementation.

\- Isolate platform-specific advertising SDKs.

\- Use test advertisements during development.

\- Never grant rewarded-ad benefits before confirmation.

\- Prevent duplicate reward claims.

\- Handle unavailable advertisements gracefully.

\- Never interrupt active combat with forced advertisements.



\## Security

\- Never commit passwords, signing keys or secrets.

\- Never expose private configuration files.

\- Do not modify Android signing credentials.

\- Do not trust client-submitted leaderboard scores.

\- Document security limitations explicitly.



\## Git Workflow

\- Work only on feature/the-brown-hood-2.0.

\- Never modify or merge into main without approval.

\- Do not automatically commit or push changes.

\- Never discard existing user changes.

\- Keep changes small, focused and reversible.

\- Follow Conventional Commits.



\## Testing

\- Preserve existing gameplay functionality.

\- Add Edit Mode and Play Mode tests where appropriate.

\- Validate Android and WebGL builds when possible.

\- Report tests that could not be executed.

\- Never claim a successful build without verification.



\## Development Workflow

1\. Inspect relevant existing code.

2\. Identify dependencies and potential risks.

3\. Propose a focused implementation plan.

4\. Implement only the approved scope.

5\. Review changes and run available tests.

6\. Report modified files and remaining risks.



\## Communication

\- Explain findings and implementation summaries in Turkish.

\- Use English for code identifiers and technical documentation.

\- Provide evidence for architectural recommendations.

\- Clearly distinguish verified facts from assumptions.



