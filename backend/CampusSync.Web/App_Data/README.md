# Campus Sync — Application Data Storage (`App_Data`)

This directory stores runtime user-uploaded files outside `wwwroot` so they are never directly served as static web assets:

- `Resources/` — Course materials uploaded by teachers/administrators.
- `Submissions/` — Student assignment submission attachments (validated for extension, size, and magic bytes).

Contents of `Resources/` and `Submissions/` are environment-specific runtime data and are excluded from Git via `.gitignore`.
