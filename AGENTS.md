# AGENTS.md — TotsToTops

Instructions for AI coding agents working in the **TotsToTops** repository: an **ICSE & CBSE Class 1–2 Problem-Solving & Learning Assessment Portal**.

## 1. Project Overview & Goals
- **Purpose:** Admin-configurable learning portal where Class 1–2 students (ages 6–7) practice ICSE and CBSE problem sets, receive adaptive remediation via visual workflows, and give parents/teachers clear skill-mastery diagnostics.
- **No Throwaway / Test Apps:** Always build production-ready, maintainable code backed by real API endpoints and EF Core database persistence. Never hardcode curriculum arrays in the frontend as a substitute for the API.

## 2. Repository Layout
```text
totstotops/
├── backend/                      # TotsToTops.sln (.NET 8+ Clean/Onion Architecture)
│   ├── TotsToTops.Domain/        # Entities, enums, domain rules (zero external deps)
│   ├── TotsToTops.Application/   # DTOs, interfaces, FluentValidation, LearningJudgmentService
│   ├── TotsToTops.Infrastructure/# EF Core DbContext, migrations, seeders, repositories
│   └── TotsToTops.WebApi/        # Controllers, Swagger, ProblemDetails middleware, Program.cs
└── frontend/                     # totstotops-web (Angular)
    └── src/app/
        ├── core/                 # Functional interceptors, guards, typed API services
        ├── shared/               # Reusable UI components, GsapFeedbackService, models
        └── features/
            ├── admin/            # Curriculum CRUD, Bulk Import, Live SurveyJS Preview, ngx-vflow builder
            ├── student/          # Selector cards, SurveyJS runner, Read-Aloud, GSAP feedback, Result screen
            └── parent-dashboard/ # Skill-tag mastery matrix, behavior flags, printable worksheet