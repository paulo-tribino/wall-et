# Project guidance

- Follow the existing architecture and conventions in the area being changed.
- Across all layers, match the established formatting and naming patterns in surrounding code, including spacing, line breaks, and fluent chains. Follow the applicable `.editorconfig` rules, including `Backend/.editorconfig` for backend code.
- Do not use magic strings. Give meaningful string values named constants in an appropriate location and reuse them where applicable.
- Use appropriate built-in string methods for null, empty, and whitespace validation, preserving the intended distinction between them.
- Check `Backend/SharedKernel/Extensions` for reusable helpers before adding new ones. Extract frequently repeated, general-purpose code into extensions when useful; keep domain logic out of SharedKernel.
- Preserve unrelated user changes. Keep changes focused and verify them with relevant tests.
- Read `.agents/architecture.md` for layer responsibilities and dependency direction.
- Read the relevant layer guidance before making changes: `.agents/domain.md`, `.agents/application.md`, `.agents/persistence.md`, `.agents/infrastructure.md`, `.agents/presentation.md`, and `.agents/testing.md`.
