# Testing conventions

- Place domain behavior tests in `Backend/Tests/Domain.UnitTests` and application use-case tests in `Backend/Tests/Application.UnitTests`, organized by feature and operation.
- Follow the existing xUnit style: sealed test classes, descriptive `Method_ExpectedBehavior_WhenCondition` names, clear Arrange/Act/Assert sections, and focused scenarios. Use NSubstitute for application ports where appropriate and pass `TestContext.Current.CancellationToken` to asynchronous operations.
- Format tests like production code: place multi-argument domain construction and operation calls on multiple lines with one argument per line, and separate logical setup and assertion groups with blank lines. Keep simple assertions consistent with surrounding tests rather than compressing complex calls for brevity.
- Mark test sections explicitly with `// Arrange`, `// Act`, and `// Assert`, following nearby tests. For result-returning operations, assert success or failure before inspecting the value or specific error; use `Assert.IsType<T>` when extracting an entity for detailed assertions.
- Test domain factories, validation errors, audit behavior, and relevant edge cases. Verify failures do not perform unintended writes or external calls where applicable.
- Run targeted tests for changes and the full backend suite when appropriate. Report failures, skipped verification, and relevant warnings rather than implying they passed.
