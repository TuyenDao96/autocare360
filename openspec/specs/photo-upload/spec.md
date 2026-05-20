# photo-upload Specification

## Purpose
TBD - created by archiving change garage-management-saas-mvp. Update Purpose after archive.
## Requirements
### Requirement: Presigned URL generation for upload
The system SHALL generate presigned PUT URLs for direct browser-to-MinIO uploads.

#### Scenario: Request upload URL
- **WHEN** an authenticated user requests a presigned upload URL with filename and content_type for a specific repair_order_id
- **THEN** the system returns a presigned PUT URL (5 min expiry) and the object key where the file will be stored

#### Scenario: Unauthorized upload request
- **WHEN** an unauthenticated user requests a presigned URL
- **THEN** the system returns 401 Unauthorized

### Requirement: Photo upload confirmation
The system SHALL confirm and register uploaded photos after the client completes the direct upload.

#### Scenario: Confirm upload
- **WHEN** a user confirms an upload by sending the object_key, repair_order_id, original_filename, and photo type (before/after/inspection)
- **THEN** the system verifies the object exists in MinIO, creates a photo record, and returns the photo metadata

#### Scenario: Confirm non-existent object
- **WHEN** a user confirms an upload but the object does not exist in MinIO
- **THEN** the system returns 404 with message "Object not found in storage"

### Requirement: Photo retrieval
The system SHALL provide presigned GET URLs for viewing photos.

#### Scenario: Get photo URL
- **WHEN** a user requests to view a photo
- **THEN** the system returns a presigned GET URL (1 hour expiry) for the photo

#### Scenario: List photos for repair order
- **WHEN** a user requests photos for a repair order
- **THEN** the system returns all photo records with presigned view URLs, grouped by type

### Requirement: Photo constraints
The system SHALL enforce file size and type constraints on uploads.

#### Scenario: File too large
- **WHEN** a user requests an upload URL for a file exceeding 10MB
- **THEN** the system returns 422 with message "File size exceeds 10MB limit"

#### Scenario: Invalid file type
- **WHEN** a user requests an upload URL for a non-image file type (not JPEG, PNG, or WebP)
- **THEN** the system returns 422 with message "Only JPEG, PNG, and WebP files are allowed"

