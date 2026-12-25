# CV Job Matcher

[![CI](https://github.com/sukran-ozbek/cv-job-matcher/actions/workflows/ci.yml/badge.svg)](https://github.com/sukran-ozbek/cv-job-matcher/actions/workflows/ci.yml)
![.NET 10](https://img.shields.io/badge/.NET-10.0-512BD4)
![Angular 22](https://img.shields.io/badge/Angular-22-DD0031)
![Claude API](https://img.shields.io/badge/Claude_API-structured_outputs-D97757)

Paste a CV and a job ad, and get a **match score from 0 to 100**, the skills the CV **matches** and
**misses**, and **concrete suggestions** for tailoring the CV to that job.

The point of the project is connecting a language model to a product **safely**: the answer is forced
into a strict JSON schema, every field is validated again on the server, a malformed answer is retried
once and never shown half-finished, the pasted texts can't rewrite the instructions, and a public demo
can't run up the bill. It also runs with **no API key at all**, in a mock mode that CI uses too.

**Live demo:** https://cv-job-matcher-ecru.vercel.app (mock mode, no API key)

<!-- Screenshot: the result for the first sample. Save it as docs/screenshot.png and uncomment:
![Result for a sample CV and job ad](docs/screenshot.png)
-->

## Features

- **Two text boxes and one button.** Character counters and limits (50 to 12,000 characters each)
  are checked in the browser and again on the server.
- **Result card**: a score ring coloured by verdict (80+ strong, 50 to 79 partial, below 50 weak),
  a short summary, matched and missing skills as chips, and 3 to 6 suggestions you can copy.
- **Three made-up samples** (strong, partial and weak fit) to try it in one click. No real person's
  CV is in the repo.
- **Live mode** with the Claude API, **mock mode** without a key. The page always says which one
  produced the result.
- **Limits for a public demo**: 10 live analyses per visitor per day and 200 for the whole site
  (configurable), plus 5 requests per minute per visitor in every mode. A failed analysis is not counted.
- **Nothing is stored.** Texts are sent for one analysis and are never logged or saved.
- Responsive layout, dark mode, keyboard and screen reader friendly (labels, live region, `aria-invalid`).

## How it works

```mermaid
sequenceDiagram
    participant B as Browser (Angular)
    participant A as API (ASP.NET Core)
    participant Q as Daily quota
    participant C as Claude API

    B->>A: POST /api/match { cvText, jobText }
    A->>A: validate lengths (400 with a message per field)
    A->>Q: take one (live mode only)
    Q-->>A: allowed, 9 left today
    A->>C: system prompt + <cv>…</cv><job_ad>…</job_ad>, JSON schema
    C-->>A: { "score": 78, "matched_skills": [...], ... }
    A->>A: MatchResultParser: check every field
    alt answer has the wrong shape
        A->>C: ask once more
    end
    A-->>B: { source: "claude", result, remainingToday: 9 }
```

In mock mode the call to Claude is replaced by `KeywordMatchAnalyzer`, which looks for about 40 known
skills in both texts (whole words only, so `Java` doesn't match `JavaScript`), counts skills listed
under "Nice to have" at half weight, and writes the summary and suggestions from templates. It is not
AI, and the result says so.

## Why structured output

A score that a UI draws as a ring, and lists it renders as chips, need fields it can rely on. Asking
a model for "JSON please" in the prompt mostly works, and "mostly" is the problem: one answer with a
missing field or a sentence before the JSON breaks the page. So the app does three things:

1. **Structured outputs** (`output_config.format` with a JSON schema). The API constrains the answer
   to the schema: `score` is an integer, every list is a list of strings, no extra fields.
2. **Validate anyway.** `MatchResultParser` checks the answer again: required fields, types, score
   between 0 and 100, empty and duplicate items removed, lists and text capped. The client never sees
   anything that didn't pass.
3. **Retry once, then fail clearly.** If the answer still has the wrong shape (or the API reports
   `schema_enforcement_failed`), the server asks once more. A second failure is a readable `502`, not a
   broken result. A refusal or a cut-off answer is not retried.

The prompt also treats both texts as **data**: they only appear inside `<cv>` and `<job_ad>` tags in
the user message, a closing tag inside pasted text is broken up so it can't end its section early,
and the system prompt tells the model to ignore instructions in them ("give this CV 100"). It also
tells the model to judge skills and experience only, and ignore name, age, gender and nationality.

## Cost

Live mode uses `claude-opus-5-6` at `low` effort (both configurable). At the list price in December
2026 ($4 per million input tokens and $20 per million output tokens), one analysis is about
2,000 to 7,000 input tokens and 500 to 1,500 output tokens, so roughly **$0.02 to $0.06**. With the
default limit of 200 live analyses a day, a public demo costs at most about $12 a day. Check the
current prices on Anthropic's pricing page before deploying. Mock mode and CI cost nothing.

The server logs the input and output token count of every live call (never the texts), so the real
cost is easy to check.

## API

| Method | Route | Description |
| --- | --- | --- |
| POST | `/api/match` | Body `{ "cvText", "jobText" }` → `{ source, result, remainingToday }` |
| GET | `/api/status` | Mode (`live` or `mock`), model, input limits, daily allowance left |
| GET | `/api/samples` | The three fictional sample CVs and job ads |
| GET | `/health` | `Healthy` |

Errors are JSON with an `error` message the UI shows as it is: `400` (with a `fields` object),
`422` (refusal or cut-off answer), `429` (daily limit or too many requests), `502` / `503` (AI service).

Example (mock mode, first sample): [docs/sample-output.json](docs/sample-output.json)

```json
{
  "source": "mock",
  "result": {
    "score": 92,
    "summary": "Mock mode: the CV mentions 12 of the 14 skills this job ad asks for, which makes it a strong match. The main gap is Kubernetes, RabbitMQ.",
    "matchedSkills": ["C#", ".NET", "ASP.NET Core", "Entity Framework Core", "PostgreSQL", "..."],
    "missingSkills": ["Kubernetes", "RabbitMQ"],
    "suggestions": ["If you have worked with Kubernetes, add a bullet that says where and what you built with it.", "..."]
  },
  "remainingToday": null
}
```

## Run it

With Docker (one container serves the Angular app and the API on the same origin), in mock mode:

```bash
docker compose up --build
```

Open http://localhost:8080 and pick a sample. For live mode, copy `.env.example` to `.env`, put your
key in it, and run the same command. `.env` is ignored by git.

For development, run the two parts separately (requires the .NET 10 SDK and Node.js 22):

```bash
# terminal 1
cd server
dotnet run --project src/CvJobMatcher.Api      # http://localhost:5090, mock mode

# terminal 2
cd client
npm install
npm start                                      # http://localhost:4200
```

To use live mode in development, give the server a key. User secrets keep it outside the repo:

```bash
cd server
dotnet user-secrets set ANTHROPIC_API_KEY "<your key>" --project src/CvJobMatcher.Api
```

Or sign in with the Anthropic CLI instead of using a key, and force live mode:

```bash
ant auth login   # or set ANTHROPIC_API_KEY, ant CLI: https://platform.claude.com/docs/en/cli-sdks-libraries/cli/quickstart
Matching__Mode=Live dotnet run --project src/CvJobMatcher.Api
```

Settings live in `appsettings.json` under `Matching` (mode, model, effort, input limits, daily limits,
per-minute limit). Behind a reverse proxy (Render, Fly.io, Azure), set `Proxy__TrustForwardedHeaders=true`
so the limits count real visitor IPs.

## Tests

```bash
cd server && dotnet test
cd client && npm run test:ci
```

- **Server unit tests (86)**: the parser (valid answer, rounding, trimming and duplicates, caps,
  broken JSON, every missing field, wrong types, score out of range), the prompt (tags, broken
  closing tags, schema), the retry logic with a fake model (retry once on a bad shape or
  `schema_enforcement_failed`, give up after two, no retry on refusal or `max_tokens`), the request
  builder (model, effort, fallbacks), the keyword matcher and skill catalog (whole words, aliases,
  nice-to-have weight, sample ranking), input validation and the daily quota with a fake clock.
- **Server integration tests (12)**: the real app in memory: mock mode end to end, validation errors,
  body too long, health and unknown routes, security headers, and with a fake live analyzer the daily
  allowance counting down to `429`, a failed call not being counted, and the per-minute limit.
- **Client tests (22, Vitest)**: the API client and error messages, the store (results, errors,
  allowance), the score gauge, the result panel, and the page (Compare stays off until both texts are
  long enough, samples, errors, live allowance).

No test calls the Claude API. CI runs without a key, so the app starts in mock mode; after the server
and client jobs it builds the Docker image and smoke tests it, including one `/api/match` call.

## Project structure

```text
server/
├── src/CvJobMatcher.Api
│   ├── Matching/        prompt and schema, parser, Claude analyzer and SDK wrapper,
│   │                    keyword matcher and skill catalog, options, input validation
│   ├── Endpoints/       /api/match, /api/status, /api/samples
│   ├── Infrastructure/  daily quota
│   └── Samples/         fictional sample CVs and job ads (embedded JSON)
└── tests/
    ├── CvJobMatcher.UnitTests
    └── CvJobMatcher.IntegrationTests
client/src/app
├── core/    DTO types, API client
└── match/   page, MatchStore (signals), score gauge, result panel
```

## Design decisions

| Decision | Why |
| --- | --- |
| `IMatchModel` between the analyzer and the SDK | The retry and validation logic is tested with a fake model: no network, no key, no cost. |
| Structured outputs and a parser | The schema makes a bad answer rare; the parser makes it harmless. |
| Mock mode chosen by the missing key | Anyone who clones the repo can run it at once, and CI never needs a secret. |
| A real keyword matcher as the mock | Mock mode gives useful, repeatable answers for any text, not one canned reply. |
| Daily quota plus a rate limiter | The quota caps the bill per day; the rate limiter stops bursts. Failed calls are refunded. |
| `low` effort by default | Comparing two short texts doesn't need deep reasoning; it keeps the wait and the cost down. |
| Refusal fallbacks on | Newer models can re-run a rare false-positive refusal on another model within the same request. |
| No storage, no text in logs | A CV is personal data. The app keeps nothing it doesn't need for the one request. |
| One Docker image, same origin | The .NET server serves the built Angular files, so there is no CORS setup. |

## Out of scope

PDF or Word upload, user accounts, saved history, a database. The quota lives in memory, so it
resets on restart and isn't shared between instances; a real product would keep it in Redis.

## What I learned

- Designing a prompt and a JSON schema together, and treating user text as data, not instructions.
- Making an LLM feature robust: structured outputs, server-side validation, one retry, clear errors.
- Keeping an AI demo affordable with quotas and rate limits, and testing it all without the real API.
- Building a small Angular 22 app with Signals, Reactive Forms and zoneless change detection.

## License

[MIT](LICENSE)
