# i18n Specification

## Purpose
TBD - created by archiving change garage-management-saas-mvp. Update Purpose after archive.
## Requirements
### Requirement: Multi-language support infrastructure
The system SHALL support Vietnamese (default) and English languages. All user-facing text SHALL be externalized into translation files.

#### Scenario: Default language is Vietnamese
- **WHEN** a user accesses the application without language preference
- **THEN** the UI displays in Vietnamese

#### Scenario: Switch to English
- **WHEN** a user selects English from the language switcher
- **THEN** the UI immediately re-renders in English and the preference is persisted

#### Scenario: Language preference persisted
- **WHEN** a user returns to the application after selecting English previously
- **THEN** the UI loads in English (preference stored in localStorage)

### Requirement: Translation coverage
The system SHALL have complete translations for all UI text in both Vietnamese and English.

#### Scenario: No untranslated keys in production
- **WHEN** the application renders any page
- **THEN** no translation key placeholders (e.g., "common.save") are visible to the user

### Requirement: API error messages localized
The system SHALL return error messages in the user's preferred language (via Accept-Language header).

#### Scenario: Vietnamese error message
- **WHEN** a request with Accept-Language: vi fails validation
- **THEN** the error response contains Vietnamese error messages

#### Scenario: English error message
- **WHEN** a request with Accept-Language: en fails validation
- **THEN** the error response contains English error messages

