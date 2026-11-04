# Documentation and README Standards

## Tone and Perspective
- Write documentation from the perspective of an engaged developer and product user, not an academic instructor or coursework reviewer.
- Do not describe systems in the third person (avoid phrases like "the author designed", "the student implemented").
- Keep personal context or competitive benchmarks concise with a direct link (e.g. Monkeytype profile). Avoid verbose personal background sections.

## Formatting and Emojis
- STRICTLY DO NOT use emojis in README files or documentation headings/bullet points. Emojis create an artificial, AI-generated impression. Keep headings clean and professional.

## Content Scope
- Focus strictly on:
  1. What the project is and its core value proposition.
  2. Concrete, user-facing and technical feature list.
  3. Key interaction guides, hotkeys, or UX features.
  4. Quickstart instructions: prerequisites, environment setup, database deployment, and run commands.
  5. Default credentials or test access.
- Avoid bloating the README with theoretical architectural diagrams or verbose academic rationales.

## Bilingual Requirement (Separate Files)
- DO NOT duplicate two languages inside a single README.
- Separate translations into dedicated standalone files with a clean top switch link:
  - `README.md` (default language, e.g. Russian) with `[English](README.en.md) | **Русский**` at the top.
  - `README.en.md` (English) with `**English** | [Русский](README.md)` at the top.

# Batch Scripts and Command Files Standards

## Language and Encoding
- ALWAYS write Windows batch scripts (`.bat`, `.cmd`) in pure ASCII / English only.
- STRICTLY DO NOT use Cyrillic or non-ASCII characters in `.bat` or `.cmd` files (including comments, `echo` messages, and window titles).
- Windows `cmd.exe` executes batch files using legacy OEM code pages (e.g. CP866, CP1251, CP437). Multi-byte UTF-8 sequences for Cyrillic characters cause byte misalignment, syntax parsing failures, mangled tokens, and errors like `'is not recognized as an internal or external command'`.

## Syntax and Character Escaping
- Never use unescaped shell redirection or grouping characters (`<`, `>`, `|`, `&`, `^`, `(`, `)`) inside `echo` statements or unquoted blocks.
- Wrap file paths and URLs in quotes (e.g., `start "" "http://localhost:5000"`).
- Always use strict, concise names for launcher scripts (e.g., `run.bat`, `start.bat`) rather than Cyrillic or verbose names.
