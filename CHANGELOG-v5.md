# v5.0.0 – Stability Hotfix

- Fix WinForms WFO1000 serialization diagnostics without disabling the analyzer.
- Materialize SQLite rows without inferred schema, reset grid and combo bindings safely, remove stale animated row state during reload.
- Guard duplicate submissions, missing selections, stale product records, invalid quantities and missing update/delete targets.
- Distinguish committed writes from refresh errors. Keep a local error log without input values or passwords.
- Replace vulnerable legacy SQLite native bundle, require package audit and runtime SQLite >= 3.50.2.
- Add real Windows form regression tests using an isolated disposable database. CI must pass before main/release promotion.
- Preserve SQLite schema, location, existing accounts, MagicBento style and developer signature.
- Grid hover is immediate rather than timer-animated; card and login animations remain.
- No claim of exhaustive bug-free operation; real user data and all display/DPI combinations still need acceptance testing.
