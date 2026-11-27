# HubLink — Performance Task 5

HubLink is an Avalonia desktop client that retrieves branch shipment data from the instructor-provided REST API, filters and summarizes the results, and exports the visible records to CSV.

This submission continues the supplied Mancawan-Solon CareFlow repository: the Activity 4 source remains in the project, while the desktop entry screen is now the Activity 5 HubLink client. HubLink does not require the Activity 4 database.

## Members

- MANCAWAN, CLAIRE JASPER
- SOLON, SHEKINAH MYRRH

## Requirements

- Windows x64 and .NET 8 SDK
- The instructor-provided HubLink local service, or another reachable compatible API

## Configure and run

Edit `CareFlow/appsettings.json`:

```json
{
  "HubLink": {
    "BaseUrl": "http://127.0.0.1:5080",
    "BranchCode": "BR-001",
    "EndpointPath": "/api/shipments",
    "TimeoutSeconds": 8
  }
}
```

Set `BaseUrl` to the API host and port, `BranchCode` to a branch identifier, and `EndpointPath` to `/api/shipments`. If port 5080 is busy, the supplied local server can use port 5081; update `BaseUrl` accordingly. The app reads this file beside the application when it starts.

From the repository root, restore packages and run:

```powershell
dotnet restore CareFlow.sln
dotnet run --project CareFlow\CareFlow.csproj
```

The instructor's service ZIP is provided separately. Extract it, start `Start-HubLink.cmd`, keep the server window open, and then launch HubLink. The default branch `BR-001` has five fictional shipments.

## Features

- Real asynchronous HTTP GET requests using the configured base URL, endpoint, and branch.
- JSON shape, branch, required shipment fields, status, and UTC timestamp validation.
- All-status and per-status filters; summary totals always count the complete successful branch response.
- Loading indication, disabled overlapping refresh/export actions, timeout and HTTP/JSON error feedback, retry via Refresh, and clear labeling of retained prior results after a failed refresh.
- RFC-style CSV quoting for commas, quotes, and line breaks; the export follows the active filter and includes the required columns.

## Verification checklist

The detailed verification record is in [`docs/verification-checklist.md`](docs/verification-checklist.md). Scenarios requiring the desktop application should be confirmed on the student's Windows machine before submission.

To exercise the API's `empty`, `bad-request`, `server-error`, `invalid-json`, and `delay` modes, temporarily set `EndpointPath` to `/api/test/shipments` and add (for example) `"TestQuery": "mode=server-error"` under `HubLink`. Restore `/api/shipments` and remove `TestQuery` afterwards. For timeout verification, set `TimeoutSeconds` below 10.

## CSV sample

`docs/sample-shipments.csv` contains the five BR-001 records returned by a successful live HTTP request to the supplied local API, serialized with the required CSV columns and escaping.

## Acknowledgment

The Activity 4 CareFlow project source and its prior documentation were supplied in the linked repository. AI-assisted development was used to implement and document the Activity 5 HubLink functionality; the pair should review the result and complete the pending local verification checks before submission.
