import http from "node:http";

const biller = process.env.BILLER_NAME || "MockBiller";
const port = Number(process.env.PORT || 8080);

const server = http.createServer(async (req, res) => {
  if (req.method === "GET" && req.url === "/health") {
    res.writeHead(200, { "content-type": "application/json" });
    res.end(JSON.stringify({ status: "ok", biller }));
    return;
  }

  if (req.method === "POST" && req.url === "/pay") {
    let body = "";
    for await (const chunk of req) body += chunk;
    let payload = {};
    try { payload = JSON.parse(body || "{}"); } catch { /* ignore */ }

    const account = String(payload.accountIdentifier ?? "");
    const amount = Number(payload.amount ?? 0);

    // Simple deterministic behaviors for demo/testing:
    // - account ending with "FAIL" => rejected
    // - account ending with "TIMEOUT" => simulate timeout
    if (account.toUpperCase().endsWith("FAIL")) {
      res.writeHead(400, { "content-type": "application/json" });
      res.end(JSON.stringify({ status: "failed", message: "Account rejected by biller", biller }));
      return;
    }
    if (account.toUpperCase().endsWith("TIMEOUT")) {
      setTimeout(() => {
        res.writeHead(200, { "content-type": "application/json" });
        res.end(JSON.stringify({ status: "ok", transactionReference: `${biller}-LATE-${Date.now()}`, biller }));
      }, 15000);
      return;
    }

    const tx = `${biller.toUpperCase()}-${Date.now()}-${Math.floor(Math.random() * 100000)}`;
    res.writeHead(200, { "content-type": "application/json" });
    res.end(JSON.stringify({
      status: "ok",
      transactionReference: tx,
      biller,
      received: { accountIdentifier: account, amount }
    }));
    return;
  }

  res.writeHead(404, { "content-type": "application/json" });
  res.end(JSON.stringify({ error: "not found", biller }));
});

server.listen(port, "0.0.0.0", () => {
  console.log(`${biller} mock listening on ${port}`);
});
