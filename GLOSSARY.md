# Glossary

Domain vocabulary. Code, docs, API and UI use these terms exactly. Source: [ADR-0001](docs/adr/0001-use-case-and-user-story.md).

| Term | Meaning |
|---|---|
| **User** | A person with an account (email + password) who owns tasks. |
| **Task** | A unit of work owned by one user, with a title, optional description, status and optional due date. The "records" of the exercise. In C# the class is `TaskItem` (and its status `TaskItemStatus`), because `Task` and `TaskStatus` already exist in `System.Threading.Tasks`; the API, UI and database say "task". |
| **Owner** | The user a task belongs to. Only the owner can see or change the task. |
| **Status** | Where a task is in its life cycle: `ToDo`, `InProgress` or `Done`. Any status can change to any other. |
| **Due date** | Optional calendar date (no time) by which the task should be done. Cannot be set to a date before today: the user's local today is always accepted, and the API rejects a date only once it is over in every time zone (ADR-0001). |
| **Overdue** | A task whose due date is before today and whose status is not `Done`. |
| **Board** | The view of a user's tasks grouped into one column per status. |
| **Column** | The part of the board showing the tasks of one status. |
