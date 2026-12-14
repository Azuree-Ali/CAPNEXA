# Student milestone submissions

For the initial local version, uploaded files are stored on the machine running the API, under `CAPNEXAAPI/App_Data/submissions`. The folder is outside `wwwroot`, so files are not public. SQL Server stores only the storage key and file metadata. The download endpoint checks the authenticated student's project membership and streams the file through the API.

No Cloudflare account, subscription, payment method, or storage credentials are needed for local development. Because the files live on one computer's disk, they are available only while that machine and its API are running. Back up the folder and database together. Do not delete the folder while the database still references its files.

## Endpoints

- `POST /api/Student/Milestones/{milestoneId}/submissions` — multipart form with a `file` field.
- `GET /api/Student/Milestones/{milestoneId}/submissions` — list submission versions and metadata.
- `GET /api/Student/Milestones/{milestoneId}/submissions/{submissionId}/download` — stream the selected file through the authenticated API.

All three require an authenticated student whose team owns the milestone in an approved project. Completed milestones reject additional uploads.

## Limits

Uploads accept PDF, DOCX, PPTX, XLSX, and ZIP files up to 25 MiB by default. The API checks file signatures and hashes each upload with SHA-256. Override the limit with `Submissions__MaximumFileSizeBytes`; allowed extensions can be configured through `Submissions__AllowedExtensions__0`, `Submissions__AllowedExtensions__1`, and so on. Keep the configured request body limit in `MilestonesController` in sync if you raise the file limit.

Each upload creates a new version and a random storage key. If saving submission metadata fails after writing the file, the API attempts to remove that file.

## Database migration

Run the migration from the API project directory after configuring its normal SQL Server connection:

```powershell
dotnet ef database update
```

The migration renames the old `FilePath` column to `StorageKey`, adds storage metadata, renumbers duplicate versions, and enforces unique versions per milestone. Existing file paths are not copied into the new local storage folder automatically.

## Change the local storage folder

By default, files go to `App_Data/submissions` under the API content root. To use another location, set `SubmissionStorage__RootPath` to an absolute folder path in the API's environment. Keep this folder private and outside `wwwroot`.

The storage interface is isolated behind `ISubmissionFileStorage`; a cloud provider can be added later without changing the submission endpoints or SQL metadata design.
