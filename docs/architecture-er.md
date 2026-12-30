# StudyPulse Mimari ve Veritabanı (ER) Şeması

## 1. Katmanlı Mimari Akışı (Clean Architecture)

```mermaid
flowchart LR
    UI["Next.js + Bootstrap 5 Frontend"] -->|HTTPS + JWT / SignalR| API["StudyPulse.Api (Controllers, Swagger, GlobalExceptionHandler)"]
    API --> APP["StudyPulse.Application (Services, DTOs, Data Annotations, IGenericRepository)"]
    APP --> DOM["StudyPulse.Domain (Entities, Enums, BaseEntity)"]
    INFRA["StudyPulse.Infrastructure (AppDbContext, EfGenericRepository, Migrations, Seeder, JWT)"] --> APP
    INFRA --> DOM
    INFRA -->|EF Core| DB[("PostgreSQL / SQL Server")]
```

## 2. Temel Veritabanı ER Diyagramı

```mermaid
erDiagram
    USERS ||--o| EXAM_PROFILES : "has"
    USERS ||--o| USER_STATS : "tracks"
    USERS ||--o{ REFRESH_TOKENS : "owns"
    USERS ||--o{ USER_SUBSCRIPTIONS : "subscribes"
    SUBSCRIPTION_PLANS ||--o{ USER_SUBSCRIPTIONS : "defines"

    USERS ||--o{ SUBJECTS : "creates custom"
    SUBJECTS ||--o{ TOPICS : "contains"
    USERS ||--o{ USER_TOPIC_PROGRESSES : "updates"
    TOPICS ||--o{ USER_TOPIC_PROGRESSES : "measured by"

    USERS ||--o{ STUDY_PLAN_ITEMS : "schedules"
    USERS ||--o{ STUDY_SESSIONS : "logs"
    USERS ||--o{ DAILY_PRACTICE_LOGS : "solves"
    USERS ||--o{ MOCK_EXAMS : "takes"
    MOCK_EXAMS ||--o{ MOCK_EXAM_SUBJECT_RESULTS : "breaks down"

    USERS ||--o{ MISTAKE_ENTRIES : "records"
    USERS ||--o{ FLASHCARD_DECKS : "owns"
    FLASHCARD_DECKS ||--o{ FLASHCARDS : "contains"
    USERS ||--o{ STUDY_NOTES : "writes"
    USERS ||--o{ NOTIFICATIONS : "receives"
```
