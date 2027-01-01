# Nodbill

Get the nod. Then send the bill. Nodbill helps a small agency agree the price of extra work before it starts, and see which finished work still needs an invoice.

- `backend/`: .NET 10 API. Structure: `docs/backend-architecture.md`
- `frontend/`: React app, pnpm. Structure: `docs/frontend-architecture.md`
- `docs/features/`: one record per feature, with its test evidence

## See it with test people

Works without a Microsoft account. The sample data is made fresh each time.

```powershell
powershell -ExecutionPolicy Bypass -File scripts\setup.ps1      # Once. Downloads .NET and PostgreSQL into .tools
powershell -ExecutionPolicy Bypass -File scripts\test-host.ps1  # Terminal 1
cd frontend; pnpm install; pnpm dev:test                        # Terminal 2
```

Open http://localhost:5174. The test sign-in lives in `backend/tests` and `frontend/e2e`. It is not part of the product.

## Run the real app

1. Set up Microsoft Entra with `docs/entra-setup.md`.
2. Set up PostgreSQL. See `backend/README.md`. The API creates the database and tables when it starts in development.
3. Run `dotnet run --project backend/src/Nodbill.Api` and, in `frontend`, `pnpm dev`. Open http://localhost:5173.

## Checks

```powershell
dotnet test backend/Nodbill.slnx     # Needs PostgreSQL: scripts\db.ps1 start
cd frontend; pnpm lint; pnpm test; pnpm build; pnpm e2e
```
