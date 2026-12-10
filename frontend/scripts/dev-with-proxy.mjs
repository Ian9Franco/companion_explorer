import { spawn } from "node:child_process";
import fs from "node:fs";
import http from "node:http";
import os from "node:os";
import path from "node:path";
import { fileURLToPath } from "node:url";

const frontendRoot = path.resolve(path.dirname(fileURLToPath(import.meta.url)), "..");
const listenPort = 5081;

function tokenFile() {
  const base = process.env.LOCALAPPDATA
    || (process.platform === "darwin"
      ? path.join(os.homedir(), "Library", "Application Support")
      : path.join(os.homedir(), ".local", "share"));
  return path.join(base, "CompanionExplorer", "api.token");
}

function readToken() {
  const fromEnv = process.env.COMPANION_API_TOKEN?.trim();
  if (fromEnv) return fromEnv;
  return fs.readFileSync(tokenFile(), "utf8").trim();
}

const token = readToken();
const proxy = http.createServer((request, response) => {
  const headers = { ...request.headers, host: "127.0.0.1:5080" };
  if (!headers.authorization) headers.authorization = `Bearer ${token}`;
  const upstream = http.request(
    {
      hostname: "127.0.0.1",
      port: 5080,
      method: request.method,
      path: request.url,
      headers
    },
    (upstreamResponse) => {
      response.writeHead(upstreamResponse.statusCode ?? 502, upstreamResponse.headers);
      upstreamResponse.pipe(response);
    }
  );
  upstream.on("error", () => {
    if (!response.headersSent) response.writeHead(502);
    response.end();
  });
  request.pipe(upstream);
});

proxy.listen(listenPort, "127.0.0.1");

const nextBin = path.join(frontendRoot, "node_modules", "next", "dist", "bin", "next");
const child = spawn(process.execPath, [nextBin, "dev", ...process.argv.slice(2)], {
  cwd: frontendRoot,
  stdio: "inherit",
  env: {
    ...process.env,
    NEXT_PUBLIC_API_URL: `http://127.0.0.1:${listenPort}`
  }
});

function shutdown() {
  proxy.close();
  child.kill("SIGTERM");
}

child.on("exit", (code) => {
  proxy.close();
  process.exit(code ?? 0);
});
process.on("SIGINT", shutdown);
process.on("SIGTERM", shutdown);
