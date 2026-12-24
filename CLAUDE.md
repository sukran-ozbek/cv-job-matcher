# CV Job Matcher

## Goal
A small, production-quality portfolio project built in one day: paste a CV and a job ad, get a
match score (0-100), matched and missing skills, and concrete CV suggestions. Live mode uses the
Claude API; mock mode runs without a key. Scope is fixed; anything in "Out of scope" must not be built.

## Stack
- Backend (`/server`): .NET 10, ASP.NET Core Minimal APIs, official Anthropic C# SDK
  (structured outputs), in-memory daily quota, built-in rate limiter
- Frontend (`/client`): Angular 22 standalone components, Signals, zoneless, Reactive Forms, SCSS
- Tests: xUnit + FluentAssertions (parser, prompt, retry logic, keyword matcher, quota),
  WebApplicationFactory (API), Vitest via `ng test` (store and components with a fake API)
- GitHub Actions (server, client, Docker smoke test in mock mode), one Docker image for everything

## Conventions
- Code, comments, commit messages and README in English.
- Small, focused commits using Conventional Commits (feat:, fix:, test:, docs:, ci:, chore:).
- No secrets in the repo. The API key comes from `ANTHROPIC_API_KEY` (env or user-secrets) and is
  never logged, returned or written to a file in the repo.
- Never log CV or job ad text, or the model's answer. Log reasons and token counts only.
- Every model answer goes through `MatchResultParser`; nothing reaches the client unvalidated.
- The CV and the job ad only go into the user message inside `<cv>` / `<job_ad>` tags (see
  `MatchPrompt.Fence`). The system prompt and schema never contain user text.
- Tests and CI never call the real API: use `IMatchModel` / `IMatchAnalyzer` fakes or mock mode.
- Sample data is fictional. Never add a real person's CV.

## Workflow rules
- Before writing code for a step, state the plan in 3-5 bullets.
- After each step: build, run tests, fix failures, then summarise what changed.
- Never disable or skip a failing test to make the build green.
- Ask before adding a new package.

## Commands
- Server: `cd server && dotnet run --project src/CvJobMatcher.Api` → http://localhost:5090
- Client: `cd client && npm start` → http://localhost:4200 (proxies /api to :5090)
- Test: `cd server && dotnet test`, `cd client && npm run test:ci`
- Format client: `cd client && npm run format`
- Everything in one container: `docker compose up --build` → http://localhost:8080

## Out of scope
- PDF or Word upload, user accounts, saved history, a database
