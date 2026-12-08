# AWS functions

The real backend remains C#/.NET 10, not a JavaScript bridge.

- `backend/CloudProject.Api`: existing ASP.NET API with Amazon.Lambda.AspNetCoreServer.Hosting HTTP API v2 integration.
- `backend/ToothFairy.ImageProcessor`: genuine S3 ObjectCreated JSON handler, private content validation and thumbnail processing.
- `scripts/package-lambda.py`: local Linux x64 ZIP packaging through project-local Amazon.Lambda.Tools 7.0.0, deterministic ZIP normalization and runtime/native-file checks.

The former fail-closed JavaScript scaffolds were retired before deployment; private baseline evidence is preserved. No Lambda was provisioned or invoked in AWS. [Architecture](../../docs/ARCHITECTURE.md).
