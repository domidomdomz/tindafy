import { readFileSync } from "node:fs";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";

const __dirname = dirname(fileURLToPath(import.meta.url));
const pkg = JSON.parse(readFileSync(join(__dirname, "..", "package.json"), "utf8"));

export function printHelp() {
  console.log(`tindafy ${pkg.version}

Official Tindafy CLI — health checks and OpenAPI discovery.

Usage:
  tindafy health [--base <url>]
  tindafy openapi [--base <url>] [--out <file>]
  tindafy version

Options:
  --base   Site origin that proxies /api (default https://tindafy.vercel.app)
`);
}

export function versionCommand() {
  console.log(pkg.version);
}

function parseArgs(args) {
  const opts = { base: "https://tindafy.vercel.app", out: null };
  for (let i = 0; i < args.length; i += 1) {
    const arg = args[i];
    if (arg === "--base") {
      opts.base = (args[++i] || "").replace(/\/$/, "");
    } else if (arg === "--out") {
      opts.out = args[++i] || null;
    }
  }
  return opts;
}

export async function healthCommand(args) {
  const { base } = parseArgs(args);
  for (const path of ["/api/health", "/api/health/ready"]) {
    const response = await fetch(`${base}${path}`, {
      headers: { Accept: "application/json" },
    });
    const body = await response.text();
    console.log(`${path} ${response.status}`);
    if (body) console.log(body);
    if (!response.ok) process.exitCode = 1;
  }
}

export async function openapiCommand(args) {
  const { base, out } = parseArgs(args);
  const response = await fetch(`${base}/openapi.json`, {
    headers: { Accept: "application/json" },
  });
  const text = await response.text();
  if (!response.ok) {
    console.error(text || `HTTP ${response.status}`);
    process.exitCode = 1;
    return;
  }
  if (out) {
    const { writeFileSync } = await import("node:fs");
    writeFileSync(out, text);
    console.log(`Wrote ${out}`);
  } else {
    console.log(text);
  }
}
