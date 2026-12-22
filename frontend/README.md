# Tindafy frontend

Next.js App Router shell for the Tindafy retail workspace.

```bash
npm run dev
npm run lint
npm test
npm run build
```

In development, `/api/*` rewrites to `http://localhost:5080`. In production, set `TINDAFY_API_ORIGIN` (e.g. your Render URL, no trailing slash) so `next.config.ts` rewrites `/api/*` to that origin for first-party cookies. See [`docs/DEPLOY.md`](../docs/DEPLOY.md).
