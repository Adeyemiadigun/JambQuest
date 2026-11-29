# JamQuest — Build Plan

**Product**: Topic-tagged JAMB UTME CBT practice platform  
**Target**: Nigerian science students (science track)  
**Platform**: Web PWA (React + Vite + Tailwind) + ASP.NET Core Web API + Postgres  
**Scope (MVP)**: Physics, Chemistry, Biology, English Language  
**Explicitly out of MVP**: leaderboards, groups/races, payments, teacher dashboard

---

## Scope decisions (locked)
- **Own the question bank** in Postgres (Route B). No ALOC dependency, works offline, vendor-independent.
- **No leaderboard / groups** at MVP — single-player habit loop only.
- **No payments / teacher dashboard** at MVP.
- **Auth**: email/password + custom JWT (not ASP.NET Identity).
- **4 subjects**, all science track (English compulsory).

---

## Architecture

```
JamQuest/
├── backend/                 # ASP.NET Core Web API (C# 13, .NET 9/11)
│   └── JamQuest.Api/
│       ├── Controllers/     # REST endpoints
│       ├── Services/        # business logic (auth, attempts, diagnostics, streak)
│       ├── Data/            # EF Core DbContext + migrations + seeder
│       ├── Models/          # domain entities
│       ├── DTOs/            # request/response contracts
│       ├── Migrations/
│       ├── Program.cs
│       ├── appsettings.Development.json.example
│       └── JamQuest.Api.csproj
├── frontend/                # React 19 + Vite + Tailwind v4 + Framer Motion
│   ├── src/
│   │   ├── components/      # CBT interface, review, dashboard, nav
│   │   ├── pages/           # Home, Syllabus, Test, Review, Dashboard, Login, Register
│   │   ├── services/        # API client (axios/fetch)
│   │   ├── context/         # Auth + user state
│   │   └── App.jsx
│   ├── index.html
│   ├── package.json
│   └── vite.config.js
└── docs/PLAN.md
```

---

## Database schema (Postgres)

| Table | Purpose |
|---|---|
| `subjects` | Physics, Chemistry, Biology, English |
| `topics` | subject_id, name, order_index |
| `subtopics` | topic_id, name, order_index |
| `questions` | subtopic_id, question_text, explanation, difficulty, year, source |
| `question_options` | question_id, option_letter, option_text, is_correct |
| `users` | id, email, password_hash, created_at |
| `user_streaks` | user_id, current_streak, longest_streak, last_activity_date |
| `attempts` | user_id, subject_id, subtopic_id, score, total, started_at, completed_at |
| `attempt_answers` | attempt_id, question_id, selected_option_id, is_correct |
| `subtopic_mastery` | user_id, subtopic_id, best_score, attempts, mastered_at |
| `study_notes` | subtopic_id, key_concepts, key_formulas, worked_example, video_url |
| `question_reports` | question_id, user_id, reason, description, status |

Mastery rule (from spec): subtopic complete at **60% or higher**. Below 60% → study note triggers → retake with missed + new questions.

---

## API endpoints (MVP)

- `POST /api/auth/register` — email/password signup
- `POST /api/auth/login` — JWT issue
- `GET /api/syllabus` — full subject > topic > subtopic tree
- `GET /api/subtopics/{id}/questions` — questions for a subtopic (answers hidden client-side)
- `POST /api/attempts` — start a test attempt
- `POST /api/attempts/{id}/answers` — submit answers; returns score + per-subtopic breakdown + weak topics
- `GET /api/attempts/{id}` — attempt detail (review screen)
- `GET /api/study-notes/{subtopicId}` — diagnostic study note
- `GET /api/streak` — user streak status
- `POST /api/questions/{id}/report` — flag a bad question/answer key

---

## Frontend (MVP)

- **Syllabus browser**: pick subject → topic → subtopic
- **CBT test screen**: question navigator grid, timer, flag-for-review, A–E options
- **Review screen**: per-question correct/wrong, explanation, correct answer
- **Dashboard**: streak, mastery per subtopic, weak topics, attempt history
- **PWA**: installable, offline-ready shell

---

## Phase checklist

- [ ] Backend scaffold + EF Core + Postgres connection
- [ ] Schema + migrations + seeder (sample questions, all 4 subjects)
- [ ] Custom JWT auth (register/login)
- [ ] Syllabus + question endpoints
- [ ] Attempt lifecycle + diagnostic scoring
- [ ] Study notes + streak tracking
- [ ] Frontend scaffold + auth pages
- [ ] Syllabus browser + CBT test UI
- [ ] Review + dashboard
- [ ] PWA manifest + service worker
- [ ] Deploy backend + frontend (Vercel / Azure / Render)
